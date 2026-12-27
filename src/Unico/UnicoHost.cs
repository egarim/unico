using Microsoft.UI.Xaml;
using Uno.UI.Hosting;

namespace Unico;

/// <summary>The entry point: <c>await UnicoHost.RunAsync(() => new App(), args);</c></summary>
public static class UnicoHost
{
	/// <summary>
	/// Runs the app in the terminal. For checks and recordings, <c>--dump</c> runs without a screen instead:
	/// <c>--dump [--size 100x30] [--keys "text\n"] [--seconds 8] [--record dir] [--pixels out.bgra]</c>.
	/// It prints the final screen as text; --record saves cell frames; --pixels saves Uno's own pixel render
	/// (needs a pixel backend such as Uno.WinUI.Composition.Skia referenced by the app).
	/// </summary>
	public static async Task RunAsync(Func<Application> app, string[]? args = null)
	{
		args ??= [];
		string? Arg(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();

		// UNICO_TRACE=1 prints every exception as it is thrown: the first thing to try when the screen stays blank.
		if (Environment.GetEnvironmentVariable("UNICO_TRACE") is not null)
			AppDomain.CurrentDomain.FirstChanceException += (_, e) => Console.Error.WriteLine($"[unico] {e.Exception.GetType().Name}: {e.Exception.Message}\n{e.Exception.StackTrace?.Split('\n').FirstOrDefault()}");

		Terminal.Dump = args.Contains("--dump");
		Terminal.PixelsPath = Arg("--pixels");
		var pixels = Terminal.PixelsPath is not null;
		var size = (Arg("--size") ?? "100x30").Split('x').Select(int.Parse).ToArray();
		int cols = Terminal.Dump ? size[0] : Console.WindowWidth, rows = Terminal.Dump ? size[1] : Console.WindowHeight;
		if (cols <= 0 || rows <= 0) (cols, rows) = (80, 24);   // a pty that reports no size
		CellGrid.Resize(cols, rows);
		Terminal.RecordDir = Arg("--record");
		Terminal.Enter();

		var builder = UnoPlatformHostBuilder.Create().App(app);
		// Without these two lines Uno falls back to its default pixel backend and real fonts.
		if (!pixels) builder = builder.GraphicsBackend(new ConsoleBackend()).FontProvider(new ConsoleFontProvider());
		var host = builder.UseHeadless(b => { b.WithSize(pixels ? 2000 : cols * CellGrid.CellW, pixels ? 1280 : rows * CellGrid.CellH); if (pixels) b.WithScale(2); }).Build();

		if (Terminal.Dump)
		{
			new Thread(() => host.RunAsync().GetAwaiter().GetResult()) { IsBackground = true }.Start();
			await Task.Delay(2500);
			if (Arg("--keys") is { } keys) ConsoleKeyboard.Instance.Type(keys.Replace("\\n", "\n"));
			await Task.Delay(int.Parse(Arg("--seconds") ?? "2") * 1000);
			if (!pixels) Console.Write(CellGrid.DumpText());
			Terminal.SaveRecording();
			Terminal.SavePixels();
			Console.Error.WriteLine($"frames={Terminal.Frames} unhandled=[{string.Join(", ", ConsoleSession.Unhandled.Select(kv => $"{kv.Key}x{kv.Value}"))}]");
			Environment.Exit(0);
		}
		new Thread(ConsoleKeyboard.Instance.ReadLoop) { IsBackground = true }.Start();
		await host.RunAsync();
	}
}
