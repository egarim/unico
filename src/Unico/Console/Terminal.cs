namespace Unico;

/// <summary>Owns the real terminal: alternate screen on start, restore on exit, frame output.</summary>
public static class Terminal
{
	public static bool Dump;   // --dump: no escape codes; frames stay in the grid for a text snapshot.
	public static int Frames;
	public static bool Pixels;         // UseConsole(c => c.Pixels()): Skia draws, the picture is shown with half blocks
	public static string? PixelsPath;  // --pixels: save the last Skia frame as raw BGRA ("width height" header line, then bytes)
	public static (nint ptr, int w, int h) LastPixels;

	public static void SavePixels()
	{
		if (PixelsPath is null || LastPixels.ptr == 0) return;
		var bytes = new byte[LastPixels.w * LastPixels.h * 4];
		System.Runtime.InteropServices.Marshal.Copy(LastPixels.ptr, bytes, 0, bytes.Length);
		using var f = File.Create(PixelsPath);
		f.Write(System.Text.Encoding.ASCII.GetBytes($"{LastPixels.w} {LastPixels.h}\n"));
		f.Write(bytes);
	}

	public static string? RecordDir;   // --record: keep each presented frame (at most ~15 per second)
	private static readonly List<(long ms, Cell[] cells)> Recorded = new();
	private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

	private static readonly List<string> Marks = new();
	/// <summary>While recording, notes where the mouse went: "ms col row press|release|wheel". A film draws the pointer from these.</summary>
	internal static void Mark(int col, int row, string what) { if (RecordDir is not null) lock (Marks) Marks.Add($"{Clock.ElapsedMilliseconds} {col} {row} {what}"); }

	/// <summary>One text file per frame: "cols rows ms", then "codepoint fg bg" per cell. And marks.txt, the mouse.</summary>
	public static void SaveRecording()
	{
		if (RecordDir is null) return;
		Directory.CreateDirectory(RecordDir);
		lock (Marks) File.WriteAllLines(Path.Combine(RecordDir, "marks.txt"), Marks);
		for (var i = 0; i < Recorded.Count; i++)
			File.WriteAllText(Path.Combine(RecordDir, $"frame_{i:0000}.txt"), $"{CellGrid.Cols} {CellGrid.Rows} {Recorded[i].ms}\n"
				+ string.Join("\n", Recorded[i].cells.Select(c => $"{Glyphs.Codepoint(c.Ch)} {c.Fg.R << 16 | c.Fg.G << 8 | c.Fg.B} {c.Bg.R << 16 | c.Bg.G << 8 | c.Bg.B}")));
	}
	private static TextWriter Out = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false), 1 << 16);
	private static FileStream? _log;
	private static int _left;
	private static bool _windows;   // on a real Windows console, with a screen buffer of our own

	private static void Enter()
	{
		if (OperatingSystem.IsWindows() && WindowsConsole.Enter() is { } screen) { Out = new StreamWriter(screen, new System.Text.UTF8Encoding(false), 1 << 16); _windows = true; }
		else KeepScreen();
		// Alternate screen, no cursor; mouse reports: clicks (1000), every move (1003), in the "SGR" format (1006);
		// and pasted text marked as such (2004), so that a line break in it is not taken for the Enter key.
		Out.Write("\e[?1049h\e[?25l" + (OperatingSystem.IsWindows() && !_windows ? "" : "\e[?1000h\e[?1003h\e[?1006h\e[?2004h")); Out.Flush();
		AppDomain.CurrentDomain.ProcessExit += (_, _) => Leave();
		Console.CancelKeyPress += (_, _) => Leave();
		// A crash does not run ProcessExit: give the terminal back first, so the error can be read.
		AppDomain.CurrentDomain.UnhandledException += (_, e) => { Leave(); Out.WriteLine(e.ExceptionObject); Out.Flush(); };
	}

	/// <summary>Gives the terminal back, then shows what the app printed while it ran.</summary>
	public static void Leave()
	{
		if (!Active || Dump || Interlocked.Exchange(ref _left, 1) != 0) return;
		Out.Write("\e[?2004l\e[?1006l\e[?1003l\e[?1000l\e[0m\e[?25h\e[?1049l");
		if (_log is not null && Environment.GetEnvironmentVariable("UNICO_LOG") is null)
		{
			try
			{
				using var read = new FileStream(_log.Name, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				read.Seek(-Math.Min(read.Length, 1 << 16), SeekOrigin.End);   // ponytail: the last 64 KB; set UNICO_LOG=file to keep it all
				Out.Write(new StreamReader(read).ReadToEnd());
				File.Delete(_log.Name);
			}
			catch (IOException) { }
		}
		Out.Flush();
		if (_windows) WindowsConsole.Leave();
	}

	/// <summary>
	/// Anything the app prints (log lines, Console.WriteLine, a library's warning) would land in the middle of the
	/// screen. It goes to a file instead, and <see cref="Leave"/> shows it afterwards; UNICO_LOG names the file to
	/// keep it, for example to follow it from another terminal.
	/// </summary>
	// Not on Windows: there the app draws on a screen buffer of its own instead (see WindowsConsole).
	private static void KeepScreen()
	{
		if (OperatingSystem.IsWindows()) return;
		try
		{
			var mine = dup(1);
			var terminal = Name(1);
			if (mine < 0 || terminal is null) return;   // output is not a terminal: nothing to protect
			_log = new FileStream(Environment.GetEnvironmentVariable("UNICO_LOG") ?? Path.Combine(Path.GetTempPath(), $"unico-{Environment.ProcessId}.log"),
				FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
			var log = (int)_log.SafeFileHandle.DangerousGetHandle();
			Out = new StreamWriter(new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(mine, true), FileAccess.Write), new System.Text.UTF8Encoding(false), 1 << 16);
			// .NET gives every Console.Out its own copy of the terminal's handle, and a logger made at startup holds
			// one already. So: every handle that is open on this terminal, except ours and the keyboard's.
			for (var fd = 1; fd < 256; fd++)
				if (fd != mine && fd != log && (fd <= 2 || Name(fd) == terminal)) dup2(log, fd);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or EntryPointNotFoundException or DllNotFoundException) { }

		static string? Name(int fd) => isatty(fd) == 1 ? System.Runtime.InteropServices.Marshal.PtrToStringAnsi(ttyname(fd)) : null;
	}

	[System.Runtime.InteropServices.DllImport("libc")] private static extern int dup(int fd);
	[System.Runtime.InteropServices.DllImport("libc")] private static extern int dup2(int from, int to);
	[System.Runtime.InteropServices.DllImport("libc")] private static extern int isatty(int fd);
	[System.Runtime.InteropServices.DllImport("libc")] private static extern nint ttyname(int fd);

	internal static bool Active;   // set by UseConsole: the console really is the host
	internal static Microsoft.UI.Xaml.Window? Window;
	private static Timer? _resize;

	/// <summary>Called by the host on its dispatcher thread: take over the screen, start reading keys, follow resizes.</summary>
	/// <summary>
	/// The terminal's size, asked of the keyboard's handle. Console.WindowWidth asks standard output, which KeepScreen
	/// has turned away from the terminal: it then answers 80 x 24 as soon as a child process has run.
	/// </summary>
	internal static (int cols, int rows) Size()
	{
		try { if (!OperatingSystem.IsWindows() && SystemNative_GetWindowSize(0, out var size) == 0 && size.Cols > 0) return (size.Cols, size.Rows); }
		catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
		return (Console.WindowWidth, Console.WindowHeight);
	}

	private struct WinSize { public ushort Rows, Cols, XPixel, YPixel; }
	[System.Runtime.InteropServices.DllImport("libSystem.Native")] private static extern int SystemNative_GetWindowSize(nint fd, out WinSize size);

	internal static void Start()
	{
		if (!Active || Dump) return;
		Enter();
		var keys = ConsoleKeyboard.Instance;
		new Thread(_windows ? () => WindowsConsole.ReadLoop(new VtInput(keys.Key, ConsoleMouse.Instance.Send, keys.Pasted)) : keys.ReadLoop) { IsBackground = true }.Start();
		// ponytail: polls the size four times a second; SIGWINCH would be exact but is not portable to Windows.
		_resize = new Timer(_ =>
		{
			var (cols, rows) = Size();
			if (cols <= 0 || (cols == CellGrid.Cols && rows == CellGrid.Rows)) return;
			ConsoleKeyboard.Post(() =>
			{
				CellGrid.Resize(cols, rows);
				Window?.AppWindow.Resize(new Windows.Graphics.SizeInt32(CellGrid.Cols * CellGrid.CellW, CellGrid.Rows * CellGrid.CellH));
			});
		}, null, 250, 250);
	}

	/// <summary>An escape code for the terminal, outside a frame. On the dispatcher thread only.</summary>
	internal static void Send(string code) { if (Active && !Dump) { Out.Write(code); Out.Flush(); } }

	public static void Present()
	{
		Frames++;
		if (RecordDir is not null && (Recorded.Count == 0 || Clock.ElapsedMilliseconds - Recorded[^1].ms >= 66))
			Recorded.Add((Clock.ElapsedMilliseconds, (Cell[])CellGrid.Cells.Clone()));
		if (Active && !Dump) CellGrid.Flush(Out);
	}
}
