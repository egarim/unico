using Microsoft.UI.Xaml;
using Uno.UI.Hosting;

namespace Unico;

/// <summary>
/// A harness for checks and recordings, on top of <c>UseConsole()</c>. An app normally just chains
/// <c>UnoPlatformHostBuilder.Create().App(() => new App()).UseConsole().Build().Run()</c>.
/// </summary>
public static class UnicoHost
{
	/// <summary>
	/// Runs the app in the terminal, or with <c>--dump</c> without a screen:
	/// <c>[--as-pixels] --dump [--size 100x30] [--keys "text\n"] [--seconds 8] [--record dir] [--pixels out.bgra]</c>.
	/// It prints the final screen as text; --record saves cell frames; --pixels saves Uno's own pixel render instead.
	/// </summary>
	public static async Task RunAsync(Func<Application> app, string[]? args = null)
	{
		args ??= [];
		string? Arg(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();

		// UNICO_TRACE=1 prints every exception as it is thrown: the first thing to try when the screen stays blank.
		if (Environment.GetEnvironmentVariable("UNICO_TRACE") is not null)
			AppDomain.CurrentDomain.FirstChanceException += (_, e) => Console.Error.WriteLine($"[unico] {e.Exception.GetType().Name}: {e.Exception.Message}\n{e.Exception.StackTrace?.Split('\n').FirstOrDefault()}");

		if (args.Contains("--check-glyphs")) { Glyphs.Check(); VtInput.Check(); ConsoleSession.CheckRows(); Console.WriteLine("glyphs ok"); return; }
		Terminal.Dump = args.Contains("--dump");
		Terminal.PixelsPath = Arg("--pixels");
		Terminal.RecordDir = Arg("--record");
		var size = (Arg("--size") ?? "100x30").Split('x').Select(int.Parse).ToArray();

		var builder = UnoPlatformHostBuilder.Create().App(app);
		// The pixel render uses the plain headless host: no console backend, so Uno draws with Skia and real fonts.
		var host = (Terminal.PixelsPath is not null
			? builder.UseHeadless(b => b.WithSize(2000, 1280).WithScale(2))
			: builder.UseConsole(c => { if (Terminal.Dump) c.WithSize(size[0], size[1]); if (args.Contains("--as-pixels")) c.Pixels(); })).Build();

		if (!Terminal.Dump) { await host.RunAsync(); return; }

		new Thread(() => host.RunAsync().GetAwaiter().GetResult()) { IsBackground = true }.Start();
		await Task.Delay(2500);
		if (Arg("--keys") is { } keys) ConsoleKeyboard.Instance.Type(keys.Replace("\\n", "\n").Replace("\\t", "\t"));
		await Task.Delay(int.Parse(Arg("--seconds") ?? "2") * 1000);
		if (Terminal.PixelsPath is null) Console.Write(CellGrid.DumpText());
		Terminal.SaveRecording();
		Terminal.SavePixels();
		Console.Error.WriteLine($"frames={Terminal.Frames} unhandled=[{string.Join(", ", ConsoleSession.Unhandled.Select(kv => $"{kv.Key}x{kv.Value}"))}]");
		Environment.Exit(0);
	}
}
