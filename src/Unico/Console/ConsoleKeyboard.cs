using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace Unico;

/// <summary>Feeds terminal key presses into Uno as KeyDown/KeyUp, the same seam the framebuffer host uses.</summary>
// ponytail: Console.ReadKey only. No mouse, no paste, no Alt/Ctrl chords beyond what ReadKey reports;
// switch to raw-mode escape parsing (SGR mouse, bracketed paste) when the app needs them.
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
		while (true) Send(Console.ReadKey(intercept: true));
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
