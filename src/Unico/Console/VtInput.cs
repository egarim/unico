using System.Runtime.InteropServices;
using System.Text;

namespace Unico;

/// <summary>
/// Keys, mouse reports and pasted text as a terminal sends them (escape codes), turned into the same calls the
/// ReadKey loop makes. Used on Windows, where the console hands the codes over raw once "virtual terminal input"
/// is on, and ReadKey does not read them.
/// </summary>
// ponytail: a code is expected whole in one read, which is how consoles deliver them. Only pasted text may span reads.
internal sealed class VtInput(Action<ConsoleKeyInfo> key, Action<int, int, int, bool> mouse, Action<string> paste)
{
	private StringBuilder? _paste;

	public void Feed(string s)
	{
		for (var i = 0; i < s.Length;)
		{
			if (_paste is not null)
			{
				var end = s.IndexOf("\e[201~", i, StringComparison.Ordinal);
				_paste.Append(s, i, (end < 0 ? s.Length : end) - i);
				if (end < 0) return;
				paste(_paste.ToString().Replace("\r\n", "\n").Replace('\r', '\n')); _paste = null; i = end + 6;
				continue;
			}
			var c = s[i];
			if (c != '\e' || i + 1 == s.Length) { i++; key(Plain(c, alt: false)); continue; }
			if (s[i + 1] is not ('[' or 'O')) { key(Plain(s[i + 1], alt: true)); i += 2; continue; }
			// ESC [ parameters final, or ESC O final.
			var j = i + 2;
			while (j < s.Length && s[j] is (>= '0' and <= '9') or ';' or '<' or '?') j++;
			if (j >= s.Length) { key(Plain('\e', false)); i++; continue; }
			var final = s[j];
			var args = s[(i + 2)..j];
			i = j + 1;
			if (args.StartsWith('<') && final is 'M' or 'm')
			{
				var p = args[1..].Split(';');
				if (p.Length == 3 && int.TryParse(p[0], out var code) && int.TryParse(p[1], out var x) && int.TryParse(p[2], out var y)) mouse(code, x - 1, y - 1, final == 'm');
				continue;
			}
			var n = args.Split(';').Select(a => int.TryParse(a, out var v) ? v : 0).ToArray();
			if (final == '~' && n[0] == 200) { _paste = new StringBuilder(); continue; }
			var mods = n.Length > 1 ? n[1] - 1 : 0;   // 1 Shift, 2 Alt, 4 Ctrl
			var k = final switch
			{
				'A' => ConsoleKey.UpArrow, 'B' => ConsoleKey.DownArrow, 'C' => ConsoleKey.RightArrow, 'D' => ConsoleKey.LeftArrow,
				'H' => ConsoleKey.Home, 'F' => ConsoleKey.End, 'Z' => ConsoleKey.Tab,
				'P' => ConsoleKey.F1, 'Q' => ConsoleKey.F2, 'R' => ConsoleKey.F3, 'S' => ConsoleKey.F4,
				'~' => n[0] switch
				{
					1 or 7 => ConsoleKey.Home, 2 => ConsoleKey.Insert, 3 => ConsoleKey.Delete, 4 or 8 => ConsoleKey.End, 5 => ConsoleKey.PageUp, 6 => ConsoleKey.PageDown,
					>= 11 and <= 15 => ConsoleKey.F1 + (n[0] - 11), >= 17 and <= 21 => ConsoleKey.F6 + (n[0] - 17), 23 => ConsoleKey.F11, 24 => ConsoleKey.F12, _ => (ConsoleKey)0,
				},
				_ => (ConsoleKey)0,
			};
			if (k != 0) key(new ConsoleKeyInfo(k == ConsoleKey.Tab ? '\t' : '\0', k, final == 'Z' || (mods & 1) != 0, (mods & 2) != 0, (mods & 4) != 0));
		}
	}

	private static ConsoleKeyInfo Plain(char c, bool alt) => c switch
	{
		'\r' or '\n' => new('\r', ConsoleKey.Enter, false, alt, false),
		'\t' => new('\t', ConsoleKey.Tab, false, alt, false),
		'\e' => new('\e', ConsoleKey.Escape, false, alt, false),
		'\x7f' or '\b' => new('\b', ConsoleKey.Backspace, false, alt, false),
		' ' => new(' ', ConsoleKey.Spacebar, false, alt, false),
		< ' ' => new(c, ConsoleKey.A + (c - 1), false, alt, true),   // Ctrl+A is 1 ... Ctrl+Z is 26
		_ => new(c, char.IsAsciiLetterOrDigit(c) ? (ConsoleKey)char.ToUpperInvariant(c) : 0, char.IsUpper(c), alt, false),
	};

	/// <summary>The self-check: one string with every kind of code, and what must come out.</summary>
	public static void Check()
	{
		var got = new List<string>();
		var vt = new VtInput(k => got.Add($"{k.Key}{(k.Modifiers != 0 ? "+" + k.Modifiers : "")}"), (c, x, y, up) => got.Add($"mouse {c} {x},{y} {(up ? "up" : "down")}"), t => got.Add($"paste {t.Replace("\n", "/")}"));
		vt.Feed("a\t\e[A\e[1;2D\e[3~\e[Z\eOP\x03\e[<0;5;3M\e[<0;5;3m\e[200~one\rtw"); vt.Feed("o\e[201~\ex\e");
		var want = "A Tab UpArrow LeftArrow+Shift Delete Tab+Shift F1 C+Control mouse 0 4,2 down mouse 0 4,2 up paste one/two X+Alt Escape";
		if (string.Join(" ", got) != want) throw new InvalidOperationException("keys: got " + string.Join(" ", got));
	}
}

/// <summary>
/// The Windows console. The app gets a screen buffer of its own, which is Windows' alternate screen: what the app
/// prints meanwhile (log lines) goes to the buffer the shell was using, and is there, readable, after the app ends.
/// Escape codes are switched on for output and for input.
/// </summary>
internal static class WindowsConsole
{
	private static nint _screen, _was, _in;
	private static uint _inMode;

	/// <summary>The stream to draw on, or null when there is no console (output redirected): then nothing changes.</summary>
	public static Stream? Enter()
	{
		_was = GetStdHandle(-11); _in = GetStdHandle(-10);
		_screen = CreateConsoleScreenBuffer(0xC0000000, 3, 0, 1, 0);
		if (_screen is 0 or -1 || !GetConsoleMode(_screen, out var mode)) return null;
		SetConsoleMode(_screen, mode | 0x0001 | 0x0004 | 0x0008);   // processed output, escape codes, no automatic line feed at the right edge
		SetConsoleOutputCP(65001); SetConsoleCP(65001);
		SetConsoleActiveScreenBuffer(_screen);
		// Input: escape codes for keys and the mouse; no line editing, no echo, Ctrl+C as a key, no select-with-the-mouse.
		if (GetConsoleMode(_in, out _inMode)) SetConsoleMode(_in, 0x0200 | 0x0080 | 0x0010);   // escape codes, extended flags without quick edit, the mouse
		return new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(_screen, false), FileAccess.Write, 1);
	}

	public static void Leave()
	{
		if (_screen is 0 or -1) return;
		SetConsoleActiveScreenBuffer(_was);
		if (_inMode != 0) SetConsoleMode(_in, _inMode);
	}

	public static void ReadLoop(VtInput vt)
	{
		using var stdin = new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(_in, false), FileAccess.Read, 1);
		var decoder = Encoding.UTF8.GetDecoder();
		var bytes = new byte[4096]; var chars = new char[4096];
		while (stdin.Read(bytes) is > 0 and var n) vt.Feed(new string(chars, 0, decoder.GetChars(bytes, 0, n, chars, 0)));
	}

	[DllImport("kernel32")] private static extern nint GetStdHandle(int which);
	[DllImport("kernel32")] private static extern bool GetConsoleMode(nint handle, out uint mode);
	[DllImport("kernel32")] private static extern bool SetConsoleMode(nint handle, uint mode);
	[DllImport("kernel32")] private static extern nint CreateConsoleScreenBuffer(uint access, uint share, nint security, uint flags, nint data);
	[DllImport("kernel32")] private static extern bool SetConsoleActiveScreenBuffer(nint handle);
	[DllImport("kernel32")] private static extern bool SetConsoleOutputCP(uint page);
	[DllImport("kernel32")] private static extern bool SetConsoleCP(uint page);
}
