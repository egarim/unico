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
	event TypedEventHandler<object, CharacterReceivedEventArgs>? IUnoKeyboardInputSource.CharacterReceived { add { } remove { } }

	public void Send(ConsoleKeyInfo k)
	{
		// ConsoleKey values are Win32 virtual-key codes, and so are VirtualKey values.
		var vk = (VirtualKey)(int)k.Key;
		var mods = (k.Modifiers.HasFlag(ConsoleModifiers.Shift) ? VirtualKeyModifiers.Shift : 0)
			| (k.Modifiers.HasFlag(ConsoleModifiers.Control) ? VirtualKeyModifiers.Control : 0)
			| (k.Modifiers.HasFlag(ConsoleModifiers.Alt) ? VirtualKeyModifiers.Menu : 0);
		char? ch = k.KeyChar >= ' ' && k.KeyChar != 127 ? k.KeyChar : null;
		KeyEventArgs Args() => new("keyboard", vk, mods, new CorePhysicalKeyStatus { ScanCode = (uint)k.Key, RepeatCount = 1 }, ch);
		Post(() => { KeyDown?.Invoke(this, Args()); KeyUp?.Invoke(this, Args()); });
	}

	public void ReadLoop()
	{
		while (true)
		{
			var k = Console.ReadKey(intercept: true);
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
				if (!(alt ? "<" : "[<").StartsWith(text[..Math.Min(text.Length, alt ? 1 : 2)]) || k.KeyChar is 'M' or 'm') break;
			}
			var parts = text.TrimStart('[').TrimStart('<').TrimEnd('M', 'm').Split(';');
			if (text.Contains('<') && text[^1] is 'M' or 'm' && parts.Length == 3 && int.TryParse(parts[0], out var code) && int.TryParse(parts[1], out var x) && int.TryParse(parts[2], out var y))
				ConsoleMouse.Instance.Send(code, x - 1, y - 1, release: text[^1] == 'm');
			else foreach (var key in seen) Send(key);
		}
	}

	// The rest of an escape sequence arrives with its first byte; a lone Escape key does not.
	private static bool Pending()
	{
		for (var i = 0; i < 10 && !Console.KeyAvailable; i++) Thread.Sleep(2);
		return Console.KeyAvailable;
	}

	/// <summary>Scripted typing for the --dump check.</summary>
	public void Type(string text)
	{
		foreach (var c in text)
		{
			var key = c switch { '\n' => ConsoleKey.Enter, '\t' => ConsoleKey.Tab, ' ' => ConsoleKey.Spacebar, _ when char.IsLetter(c) => (ConsoleKey)char.ToUpperInvariant(c), _ => (ConsoleKey)0 };
			Send(new ConsoleKeyInfo(c == '\n' ? '\r' : c, key, char.IsUpper(c), false, false));
			Thread.Sleep(30);
		}
	}
}
