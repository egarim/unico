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
// ponytail: left and right buttons, moves (so controls know the pointer is over them), the wheel, and Shift, Alt
// and Ctrl held meanwhile. No middle button. Not on the classic Windows console, which needs its own input mode.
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

	private bool _left, _right;
	private uint _frame;

	/// <param name="code">The report's button number: 0 left, 2 right, +4 Shift, +8 Alt, +16 Ctrl, +32 while moving, 64/65 wheel up/down.</param>
	/// <param name="col">Zero-based cell.</param>
	public void Send(int code, int col, int row, bool release)
	{
		var mods = ((code & 4) != 0 ? VirtualKeyModifiers.Shift : 0) | ((code & 8) != 0 ? VirtualKeyModifiers.Menu : 0) | ((code & 16) != 0 ? VirtualKeyModifiers.Control : 0);
		bool wheel = (code & 64) != 0, move = (code & 32) != 0;
		var button = code & 3;
		if (!move || _left || wheel) Terminal.Mark(col, row, wheel ? "wheel" : move ? "move" : release ? "release" : "press");
		var props = new PointerPointProperties();
		TypedEventHandler<object, PointerEventArgs>? raise;
		if (wheel)
		{
			props.MouseWheelDelta = button == 0 ? 120 : -120;
			props.IsHorizontalMouseWheel = (code & 4) != 0;   // Shift and the wheel scroll sideways, as on the desktop
			raise = PointerWheelChanged;
		}
		else if (move) raise = PointerMoved;
		else if (button == 0 && release) { _left = false; props.PointerUpdateKind = PointerUpdateKind.LeftButtonReleased; raise = PointerReleased; }
		else if (button == 0) { _left = true; props.PointerUpdateKind = PointerUpdateKind.LeftButtonPressed; raise = PointerPressed; }
		else if (button == 2 && release) { _right = false; props.PointerUpdateKind = PointerUpdateKind.RightButtonReleased; raise = PointerReleased; }
		else if (button == 2) { _right = true; props.PointerUpdateKind = PointerUpdateKind.RightButtonPressed; raise = PointerPressed; }
		else return;   // the middle button: not mapped
		props.IsLeftButtonPressed = _left; props.IsRightButtonPressed = _right;

		PointerPosition = new Point(col * CellGrid.CellW + CellGrid.CellW / 2, row * CellGrid.CellH + CellGrid.CellH / 2);
		var point = new PointerPoint(++_frame, (ulong)Environment.TickCount64 * 1000, PointerDevice.For(PointerDeviceType.Mouse), 0, PointerPosition, PointerPosition, _left || _right, props);
		var args = new PointerEventArgs(point, mods);
		// A press somewhere new is preceded by a move there, as a real mouse would do: controls track "pointer over".
		ConsoleKeyboard.Post(() => { if (raise != PointerMoved) PointerMoved?.Invoke(this, args); raise?.Invoke(this, args); });
	}
}
