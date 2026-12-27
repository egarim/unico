using Uno.UI.Hosting;
using Unico;
using Unico.Agent;

// Same App, three ways to show it:
//   (default)        the terminal, through Unico
//   --window         a native macOS window through Uno's Skia backend
//   --dump ...       no screen, for checks and recordings (see UnicoHost.RunAsync); add --pixels for the Skia render
// --paint / --places start on the night sky / the El Salvador paintings (same as typing /paint or /places).
App.StartMode = args.Contains("--paint") ? App.Mode.Sky : args.Contains("--places") ? App.Mode.Places : App.Mode.Chat;

if (args.Contains("--check")) { Llm.SelfCheck(); return; }

// --stills dir: render every places scene straight to raw files, no UI. For checking the paintings quickly.
if (args.SkipWhile(a => a != "--stills").Skip(1).FirstOrDefault() is { } stills)
{
	Directory.CreateDirectory(stills);
	foreach (var (w, h) in new[] { (110, 62), (440, 248) })
		for (var scene = 0; scene < Places.Scenes.Length; scene++)
		{
			var px = new byte[w * h * 4];
			Places.Render(px, w, h, scene * Places.SceneSeconds + 5.5);
			File.WriteAllBytes(Path.Combine(stills, $"{scene}_{w}x{h}.bgra"), px);
		}
	return;
}

if (args.Contains("--window") || args.Contains("--pixels")) Theme.Current = Theme.Graphical;
if (args.Contains("--dump")) { await UnicoHost.RunAsync(() => new App(), args); return; }

// The usual Uno entry point. The first supported host wins, so the console goes first with its condition.
var host = UnoPlatformHostBuilder.Create()
	.App(() => new App())
	.UseConsole(console => console.When(() => !args.Contains("--window")))
	.UseMacOS()
	.Build();
host.Run();
