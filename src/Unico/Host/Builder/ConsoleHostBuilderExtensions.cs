#nullable enable

using System;
using Uno.UI.Runtime;

namespace Uno.UI.Hosting;

public static class ConsoleHostBuilderExtensions
{
	/// <summary>
	/// Adds the console host: the app is drawn in the terminal with character cells. Chain it like any other
	/// host. Because the first supported host wins, put it first and give it a condition when the app also
	/// has graphical hosts: <c>.UseConsole(c => c.When(() => args.Contains("--console"))).UseX11().UseMacOS()</c>.
	/// </summary>
	public static IUnoPlatformHostBuilder UseConsole(this IUnoPlatformHostBuilder builder)
		=> builder.UseConsole(_ => { });

	public static IUnoPlatformHostBuilder UseConsole(this IUnoPlatformHostBuilder builder, Action<ConsoleHostBuilder> action)
	{
		ArgumentNullException.ThrowIfNull(action);
		var console = new ConsoleHostBuilder();
		action.Invoke(console);

		// Decided now, not at Build: the drawing backend and font provider are shared by the whole builder,
		// so they may only be registered when the console really is the host.
		if (!console.Condition())
		{
			return builder;
		}

		var (columns, rows) = console.Size ?? (Console.WindowWidth, Console.WindowHeight);
		if (columns <= 0 || rows <= 0)
		{
			(columns, rows) = (80, 24);   // a pty that reports no size
		}

		Unico.CellGrid.Resize(columns, rows);
		Unico.Terminal.Active = true;

		Unico.Terminal.Pixels = console.AsPixels;
		if (!console.AsPixels)
		{
			builder.GraphicsBackend(new Unico.ConsoleBackend());
			builder.FontProvider(new Unico.ConsoleFontProvider());
		}
		builder.AddHostBuilder(() =>
		{
			var headlessBuilder = new HeadlessHostBuilder();
			headlessBuilder.WithSize(columns * Unico.CellGrid.CellW, rows * Unico.CellGrid.CellH);
			// A cell is 8 by 16 layout units and shows 1 by 2 pixels, so the mouse and resizing work as in cell mode.
			if (console.AsPixels) headlessBuilder.WithScale(1f / Unico.CellGrid.CellW);
			return headlessBuilder;
		});
		return builder;
	}
}
