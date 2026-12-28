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
	private static readonly TextWriter Out = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false), 1 << 16);

	private static void Enter()
	{
		// Alternate screen, no cursor, and mouse reports: clicks (1000), drags (1002), in the "SGR" format (1006).
		Out.Write("\e[?1049h\e[?25l" + (OperatingSystem.IsWindows() ? "" : "\e[?1000h\e[?1002h\e[?1006h")); Out.Flush();
		AppDomain.CurrentDomain.ProcessExit += (_, _) => Leave();
		Console.CancelKeyPress += (_, _) => Leave();
	}

	public static void Leave() { if (Active && !Dump) { Out.Write("\e[?1006l\e[?1002l\e[?1000l\e[0m\e[?25h\e[?1049l"); Out.Flush(); } }

	internal static bool Active;   // set by UseConsole: the console really is the host
	internal static Microsoft.UI.Xaml.Window? Window;
	private static Timer? _resize;

	/// <summary>Called by the host on its dispatcher thread: take over the screen, start reading keys, follow resizes.</summary>
	internal static void Start()
	{
		if (!Active || Dump) return;
		Enter();
		new Thread(ConsoleKeyboard.Instance.ReadLoop) { IsBackground = true }.Start();
		// ponytail: polls the size four times a second; SIGWINCH would be exact but is not portable to Windows.
		_resize = new Timer(_ =>
		{
			if (Console.WindowWidth <= 0 || (Console.WindowWidth == CellGrid.Cols && Console.WindowHeight == CellGrid.Rows)) return;
			ConsoleKeyboard.Post(() =>
			{
				CellGrid.Resize(Console.WindowWidth, Console.WindowHeight);
				Window?.AppWindow.Resize(new Windows.Graphics.SizeInt32(CellGrid.Cols * CellGrid.CellW, CellGrid.Rows * CellGrid.CellH));
			});
		}, null, 250, 250);
	}

	public static void Present()
	{
		Frames++;
		if (RecordDir is not null && (Recorded.Count == 0 || Clock.ElapsedMilliseconds - Recorded[^1].ms >= 66))
			Recorded.Add((Clock.ElapsedMilliseconds, (Cell[])CellGrid.Cells.Clone()));
		if (Active && !Dump) CellGrid.Flush(Out);
	}
}
