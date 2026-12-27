namespace Unico;

/// <summary>Owns the real terminal: alternate screen on start, restore on exit, frame output.</summary>
public static class Terminal
{
	public static bool Dump;   // --dump: no escape codes; frames stay in the grid for a text snapshot.
	public static int Frames;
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

	/// <summary>One text file per frame: "cols rows ms", then "codepoint fg bg" per cell.</summary>
	public static void SaveRecording()
	{
		if (RecordDir is null) return;
		Directory.CreateDirectory(RecordDir);
		for (var i = 0; i < Recorded.Count; i++)
			File.WriteAllText(Path.Combine(RecordDir, $"frame_{i:0000}.txt"), $"{CellGrid.Cols} {CellGrid.Rows} {Recorded[i].ms}\n"
				+ string.Join("\n", Recorded[i].cells.Select(c => $"{(int)c.Ch} {c.Fg.R << 16 | c.Fg.G << 8 | c.Fg.B} {c.Bg.R << 16 | c.Bg.G << 8 | c.Bg.B}")));
	}
	private static readonly TextWriter Out = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false), 1 << 16);

	public static void Enter()
	{
		if (Dump) return;
		Out.Write("\e[?1049h\e[?25l"); Out.Flush();
		AppDomain.CurrentDomain.ProcessExit += (_, _) => Leave();
		Console.CancelKeyPress += (_, _) => Leave();
	}

	public static void Leave() { if (!Dump) { Out.Write("\e[0m\e[?25h\e[?1049l"); Out.Flush(); } }

	/// <summary>Call from a timer: when the terminal was resized, resizes the window to match.</summary>
	// ponytail: polled by the app. Move into the host (SIGWINCH) when it owns a window handle of its own.
	public static void SyncSize(Microsoft.UI.Xaml.Window window)
	{
		if (Dump || Console.WindowWidth <= 0 || (Console.WindowWidth == CellGrid.Cols && Console.WindowHeight == CellGrid.Rows)) return;
		CellGrid.Resize(Console.WindowWidth, Console.WindowHeight);
		window.AppWindow.Resize(new Windows.Graphics.SizeInt32(CellGrid.Cols * CellGrid.CellW, CellGrid.Rows * CellGrid.CellH));
	}

	public static void Present()
	{
		Frames++;
		if (RecordDir is not null && (Recorded.Count == 0 || Clock.ElapsedMilliseconds - Recorded[^1].ms >= 66))
			Recorded.Add((Clock.ElapsedMilliseconds, (Cell[])CellGrid.Cells.Clone()));
		if (!Dump) CellGrid.Flush(Out);
	}
}
