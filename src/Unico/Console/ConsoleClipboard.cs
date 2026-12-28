using Windows.ApplicationModel.DataTransfer;
using Uno.ApplicationModel.DataTransfer;

namespace Unico;

/// <summary>
/// The clipboard. Copy and paste inside the app work in memory. Copied text is also handed to the terminal
/// ("OSC 52"), which puts it on the clipboard of the computer the terminal runs on, also through SSH. Text pasted
/// into the terminal arrives here first (see <see cref="ConsoleKeyboard"/>) and is then pasted with Ctrl+V.
/// </summary>
// ponytail: text only towards the terminal. Terminals that do not know OSC 52 ignore it (Terminal.app; tmux unless set-clipboard is on).
internal sealed class ConsoleClipboard : IClipboardExtension
{
	public static readonly ConsoleClipboard Instance = new();
	private DataPackage? _content;

	public event EventHandler<object>? ContentChanged;
	public void StartContentChanged() { }
	public void StopContentChanged() { }
	public void Clear() { _content = null; ContentChanged?.Invoke(this, EventArgs.Empty); }
	public void Flush() => ContentChanged?.Invoke(this, EventArgs.Empty);
	public DataPackageView GetContent() => (_content ?? new DataPackage()).GetView();

	public void SetContent(DataPackage content)
	{
		_content = content ?? throw new ArgumentNullException(nameof(content));
		ContentChanged?.Invoke(this, EventArgs.Empty);
		_ = ToTerminal(content.GetView());
	}

	/// <summary>Text that came from the terminal (a paste): kept here, not sent back.</summary>
	public void SetText(string text)
	{
		_content = new DataPackage(); _content.SetText(text);
		ContentChanged?.Invoke(this, EventArgs.Empty);
	}

	private static async Task ToTerminal(DataPackageView view)
	{
		try
		{
			if (!view.Contains(StandardDataFormats.Text)) return;
			var text = await view.GetTextAsync();
			// ponytail: 74 KB of text at most, the limit of the terminals that have one (xterm); longer text stays in the app.
			if (text.Length is > 0 and < 74_000) ConsoleKeyboard.Post(() => Terminal.Send("\e]52;c;" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(text)) + "\a"));
		}
		catch (Exception) { }   // a package without readable text: nothing to hand over
	}
}
