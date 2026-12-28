#nullable enable

using System;

namespace Uno.UI.Runtime;

public sealed class ConsoleHostBuilder
{
	internal ConsoleHostBuilder()
	{
	}

	internal Func<bool> Condition { get; private set; } = () => true;

	internal (int Columns, int Rows)? Size { get; private set; }

	internal bool AsPixels { get; private set; }

	/// <summary>
	/// Experimental. Uno draws the app as it does in a window (Skia, real fonts, the Fluent theme) and the picture is
	/// shown with half blocks: one cell is one pixel wide and two pixels tall. Every control looks as designed, and
	/// text is far too small to read unless the terminal is very large. Good for pictures and charts.
	/// </summary>
	public ConsoleHostBuilder Pixels()
	{
		AsPixels = true;
		return this;
	}

	/// <summary>Use the console only when this returns true; otherwise the next host in the chain is tried.</summary>
	public ConsoleHostBuilder When(Func<bool> condition)
	{
		Condition = condition ?? throw new ArgumentNullException(nameof(condition));
		return this;
	}

	/// <summary>A fixed size in character cells. By default the size follows the terminal.</summary>
	public ConsoleHostBuilder WithSize(int columns, int rows)
	{
		if (columns <= 0 || rows <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(columns), "The console dimensions must be strictly positive.");
		}

		Size = (columns, rows);
		return this;
	}
}
