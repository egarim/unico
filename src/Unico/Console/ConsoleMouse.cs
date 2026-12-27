using Windows.Devices.Input;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using PointerPoint = Microsoft.UI.Input.PointerPoint;
using PointerPointProperties = Microsoft.UI.Input.PointerPointProperties;
using PointerUpdateKind = Microsoft.UI.Input.PointerUpdateKind;

namespace Unico;

/// <summary>
/// Feeds terminal mouse reports into Uno as pointer events, the same seam the framebuffer host uses.
/// The terminal reports in cells ("SGR" mode: ESC [ &lt; button ; column ; row M, or m on release);
/// the pointer lands on the centre of that cell.
/// </summary>
// ponytail: clicks, drags and the wheel. No hover (it would stream a report per cell the mouse crosses, which is
// heavy over SSH), and not on the classic Windows console, which needs its own input mode.
internal sealed class ConsoleMouse : IUnoCorePointerInputSource
{
	public static readonly ConsoleMouse Instance = new();

#pragma warning disable CS0067
	public event TypedEventHandler<object, PointerEventArgs>? PointerCaptureLost;
	public event TypedEventHandler<object, PointerEventArgs>? PointerEntered;
	public event TypedEventHandler<object, PointerEventArgs>? PointerExited;
	public event TypedEventHandler<object, PointerEventArgs>? PointerMoved;
	public event TypedEventHandler<object, PointerEventArgs>? PointerPressed;
	public event TypedEventHandler<object, PointerEventArgs>? PointerReleased;
	public event TypedEventHandler<object, PointerEventArgs>? PointerWheelChanged;
	public event TypedEventHandler<object, PointerEventArgs>? PointerCancelled;
#pragma warning restore CS0067

	public bool HasCapture => false;
	public CoreCursor PointerCursor { get; set; } = new(CoreCursorType.Arrow, 0);
	public Point PointerPosition { get; private set; }
	public void SetPointerCapture(PointerIdentifier pointer) { }
	public void SetPointerCapture() { }
	public void ReleasePointerCapture(PointerIdentifier pointer) { }
	public void ReleasePointerCapture() { }

	private bool _left;
	private uint _frame;

	/// <param name="code">The report's button number: 0 left, +32 while moving, 64/65 wheel up/down.</param>
	/// <param name="col">Zero-based cell.</param>
	public void Send(int code, int col, int row, bool release)
	{
		Terminal.Mark(col, row, code is 64 or 65 ? "wheel" : (code & 32) != 0 ? "move" : release ? "release" : "press");
		var props = new PointerPointProperties();
		TypedEventHandler<object, PointerEventArgs>? raise;
		if (code is 64 or 65)
		{
			props.MouseWheelDelta = code == 64 ? 120 : -120;
			raise = PointerWheelChanged;
		}
		else if ((code & 32) != 0) raise = PointerMoved;
		else if ((code & 3) != 0) return;   // middle and right buttons: not mapped
		else if (release) { _left = false; props.PointerUpdateKind = PointerUpdateKind.LeftButtonReleased; raise = PointerReleased; }
		else { _left = true; props.PointerUpdateKind = PointerUpdateKind.LeftButtonPressed; raise = PointerPressed; }
		props.IsLeftButtonPressed = _left;

		PointerPosition = new Point(col * CellGrid.CellW + CellGrid.CellW / 2, row * CellGrid.CellH + CellGrid.CellH / 2);
		var point = new PointerPoint(++_frame, (ulong)Environment.TickCount64 * 1000, PointerDevice.For(PointerDeviceType.Mouse), 0, PointerPosition, PointerPosition, _left, props);
		var args = new PointerEventArgs(point, VirtualKeyModifiers.None);
		// A press somewhere new is preceded by a move there, as a real mouse would do: controls track "pointer over".
		ConsoleKeyboard.Post(() => { if (raise != PointerMoved) PointerMoved?.Invoke(this, args); raise?.Invoke(this, args); });
	}
}
