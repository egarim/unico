using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace Unico;

/// <summary>Feeds terminal key presses into Uno as KeyDown/KeyUp, the same seam the framebuffer host uses.</summary>
// ponytail: Console.ReadKey only, so only the chords ReadKey reports. Pasted text arrives as fast typing.
internal sealed class ConsoleKeyboard : IUnoKeyboardInputSource
{
	public static readonly ConsoleKeyboard Instance = new();
	public static Action<Action> Post = a => a();

	public event TypedEventHandler<object, KeyEventArgs>? KeyDown;
	public event TypedEventHandler<object, KeyEventArgs>? KeyUp;
	public event TypedEventHandler<object, CharacterReceivedEventArgs>? CharacterReceived;

	public void Send(ConsoleKeyInfo k)
	{
		// ConsoleKey values are Win32 virtual-key codes, and so are VirtualKey values.
		var vk = (VirtualKey)(int)k.Key;
		var mods = (k.Modifiers.HasFlag(ConsoleModifiers.Shift) ? VirtualKeyModifiers.Shift : 0)
			// On a Mac, Uno's text boxes take Command for copy, paste and the like. A terminal never sends Command, so
			// Ctrl stands for both there.
			| (k.Modifiers.HasFlag(ConsoleModifiers.Control) ? VirtualKeyModifiers.Control | (OperatingSystem.IsMacOS() ? VirtualKeyModifiers.Windows : 0) : 0)
			| (k.Modifiers.HasFlag(ConsoleModifiers.Alt) ? VirtualKeyModifiers.Menu : 0);
		char? ch = k.KeyChar >= ' ' && k.KeyChar != 127 ? k.KeyChar : null;
		KeyEventArgs Args() => new("keyboard", vk, mods, new CorePhysicalKeyStatus { ScanCode = (uint)k.Key, RepeatCount = 1 }, ch);
		// Uno raises CharacterReceived itself for a key that carries a printable character. As on Windows, control
		// characters arrive that way too (Ctrl+S is 0x13); those are raised here.
		Post(() =>
		{
			KeyDown?.Invoke(this, Args());
			if (ch is null && k.KeyChar != 0) CharacterReceived?.Invoke(this, new CharacterReceivedEventArgs(k.KeyChar, new CorePhysicalKeyStatus { ScanCode = (uint)k.Key, RepeatCount = 1 }));
			KeyUp?.Invoke(this, Args());
		});
	}

	private long _lastC;
	private void CtrlC(ConsoleKeyInfo k)
	{
		if (k.Key != ConsoleKey.C || k.Modifiers != ConsoleModifiers.Control) return;
		if (Environment.TickCount64 - _lastC < 1000) Environment.Exit(130);
		_lastC = Environment.TickCount64;
	}

	/// <summary>A key from a reader that parses the terminal's codes itself (Windows).</summary>
	public void Key(ConsoleKeyInfo k) { CtrlC(k); Send(k); }

	/// <summary>Pasted text becomes the clipboard's content and one Ctrl+V: a line break in it is text, and it goes in as one edit.</summary>
	public void Pasted(string text)
	{
		Post(() => ConsoleClipboard.Instance.SetText(text));
		Send(new ConsoleKeyInfo((char)22, ConsoleKey.V, false, false, true));
	}

	public void ReadLoop()
	{
		// Ctrl+C is "copy" in an app with text boxes, so it goes to the app. Twice within a second ends the app, as
		// a terminal user expects; SIGINT from outside (kill -INT) still ends it at once.
		try { Console.TreatControlCAsInput = true; } catch (IOException) { }
		while (true)
		{
			var k = Console.ReadKey(intercept: true);
			CtrlC(k);
			// A mouse report is ESC [ < button ; column ; row M (or m). ReadKey hands it over as ordinary keys:
			// Escape then '[', or the two together as Alt+'['.
			var alt = k.KeyChar == '[' && k.Modifiers.HasFlag(ConsoleModifiers.Alt);
			if (!alt && !(k.Key == ConsoleKey.Escape && Pending())) { Send(k); continue; }
			var seen = new List<ConsoleKeyInfo> { k };
			var text = "";
			while (Pending() && seen.Count < 20)
			{
				seen.Add(k = Console.ReadKey(intercept: true));
				text += k.KeyChar;
				if (text.TrimStart('[') == "200~") { Paste(); seen.Clear(); break; }
				if (text.Length <= 5 && "[200~".Contains(text)) continue;
				if (!(alt ? "<" : "[<").StartsWith(text[..Math.Min(text.Length, alt ? 1 : 2)]) || k.KeyChar is 'M' or 'm') break;
			}
			if (seen.Count == 0) continue;
			var parts = text.TrimStart('[').TrimStart('<').TrimEnd('M', 'm').Split(';');
			if (text.Contains('<') && text[^1] is 'M' or 'm' && parts.Length == 3 && int.TryParse(parts[0], out var code) && int.TryParse(parts[1], out var x) && int.TryParse(parts[2], out var y))
				ConsoleMouse.Instance.Send(code, x - 1, y - 1, release: text[^1] == 'm');
			else foreach (var key in seen) Send(key);
		}
	}

	/// <summary>
	/// Text pasted into the terminal comes between ESC [ 200 ~ and ESC [ 201 ~. It becomes the clipboard's content and
	/// one Ctrl+V, so a line break in it is text, and it goes in as one edit.
	/// </summary>
	private void Paste()
	{
		var text = new System.Text.StringBuilder();
		while (!text.ToString().EndsWith("\e[201~") && text.Length < 1 << 20)
		{
			var k = Console.ReadKey(intercept: true);
			text.Append(k.KeyChar != 0 ? k.KeyChar : k.Key == ConsoleKey.Enter ? '\r' : k.Key == ConsoleKey.Tab ? '\t' : ' ');
		}
		Pasted(text.ToString(0, Math.Max(0, text.Length - 6)).Replace("\r\n", "\n").Replace('\r', '\n'));
	}

	// The rest of an escape sequence arrives with its first byte; a lone Escape key does not.
	private static bool Pending()
	{
		for (var i = 0; i < 10 && !Console.KeyAvailable; i++) Thread.Sleep(2);
		return Console.KeyAvailable;
	}

	/// <summary>
	/// Scripted input for the --dump check and for recordings. Plain text is typed; in braces:
	/// {click:col,row} {rclick:col,row} {move:col,row} {wheel:col,row,lines} {wait:ms} and a key by its ConsoleKey name, such as {DownArrow} or {ctrl+S}.
	/// </summary>
	public void Type(string text)
	{
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (c == '{' && text.IndexOf('}', i) is > 0 and var end)
			{
				var word = text[(i + 1)..end]; i = end;
				var n = word[(word.IndexOf(':') + 1)..].Split(',').Select(p => int.TryParse(p, out var v) ? v : 0).ToArray();
				if (word.StartsWith("wait:")) Thread.Sleep(n[0]);
				else if (word.StartsWith("click:")) { ConsoleMouse.Instance.Send(0, n[0], n[1], false); Thread.Sleep(60); ConsoleMouse.Instance.Send(0, n[0], n[1], true); }
				else if (word.StartsWith("rclick:")) { ConsoleMouse.Instance.Send(2, n[0], n[1], false); Thread.Sleep(60); ConsoleMouse.Instance.Send(2, n[0], n[1], true); }
				else if (word.StartsWith("move:")) ConsoleMouse.Instance.Send(35, n[0], n[1], false);
				else if (word.StartsWith("wheel:")) for (var k = 0; k < Math.Abs(n[2]); k++) ConsoleMouse.Instance.Send(n[2] < 0 ? 64 : 65, n[0], n[1], false);
				else if (word.StartsWith("ctrl+") && Enum.TryParse<ConsoleKey>(word[5..], true, out var ck)) Send(new ConsoleKeyInfo((char)(ck - ConsoleKey.A + 1), ck, false, false, true));
				else if (Enum.TryParse<ConsoleKey>(word, true, out var key)) Send(new ConsoleKeyInfo(key switch { ConsoleKey.Enter => '\r', ConsoleKey.Backspace => '\b', ConsoleKey.Tab => '\t', ConsoleKey.Escape => '\e', _ => '\0' }, key, false, false, false));
				Thread.Sleep(30);
				continue;
			}
			var plain = c switch { '\n' => ConsoleKey.Enter, '\t' => ConsoleKey.Tab, ' ' => ConsoleKey.Spacebar, _ when char.IsAsciiLetterOrDigit(c) => (ConsoleKey)char.ToUpperInvariant(c), _ => (ConsoleKey)0 };
			Send(new ConsoleKeyInfo(c == '\n' ? '\r' : c, plain, char.IsUpper(c), false, false));
			Thread.Sleep(30);
		}
	}
}
