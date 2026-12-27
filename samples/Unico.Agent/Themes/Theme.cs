using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Unico.Agent;

/// <summary>
/// Everything that differs between the terminal and a pixel screen. The app (App.cs) holds structure and
/// behaviour only and asks the theme for metrics, fonts and the three controls that cannot be shared:
/// spinner, progress bar and title.
/// </summary>
public sealed class Theme
{
	public bool IsTerminal { get; init; }
	/// <summary>Border thickness of a framed box: one cell in the terminal, a hairline on pixels.</summary>
	public Thickness Frame { get; init; }
	public Thickness BoxPadding { get; init; }
	public CornerRadius Radius { get; init; }
	/// <summary>Vertical gap between blocks; horizontal indent.</summary>
	public double Gap { get; init; }
	public double Indent { get; init; }
	public string? BodyFont { get; init; }
	public double BodySize { get; init; }
	public string TitleFont { get; init; } = "";
	public double TitleSize { get; init; }
	/// <summary>Screen pixels per painting pixel: half a cell in the terminal, fine on a pixel screen.</summary>
	public int PaintScale { get; init; }

	public static Theme Terminal { get; } = new()
	{
		IsTerminal = true, Frame = new(CellGrid.CellW, CellGrid.CellH, CellGrid.CellW, CellGrid.CellH), BoxPadding = new(CellGrid.CellW, 0, CellGrid.CellW, 0),
		Radius = new(4), Gap = CellGrid.CellH, Indent = CellGrid.CellW, BodySize = 14, TitleFont = "Block", TitleSize = 14, PaintScale = CellGrid.CellW,
	};

	public static Theme Graphical { get; } = new()
	{
		Frame = new(1), BoxPadding = new(12, 8, 12, 8), Radius = new(8), Gap = 10, Indent = 12,
		BodyFont = "Menlo", BodySize = 14, TitleFont = "Avenir Next", TitleSize = 44, PaintScale = 4,
	};

	// Declared after the two themes: static initialisers run in order.
	public static Theme Current { get; set; } = Terminal;

	private static SolidColorBrush B(Color c) => new(c);

	public TextBlock Text(string text, Color fg)
	{
		var tb = new TextBlock { Text = text, Foreground = B(fg), TextWrapping = TextWrapping.Wrap, FontSize = BodySize };
		if (BodyFont is not null) tb.FontFamily = new FontFamily(BodyFont);
		return tb;
	}

	/// <summary>The app title, one Run per letter so the app can colour-wave it. Same element on every platform; only the font differs.</summary>
	public TextBlock Title(string text, Color fg, out Run[] letters)
	{
		var tb = new TextBlock { FontFamily = new FontFamily(TitleFont), FontSize = TitleSize, FontWeight = FontWeights.Bold };
		letters = text.Select(ch => new Run { Text = ch.ToString(), Foreground = B(fg) }).ToArray();
		foreach (var run in letters) tb.Inlines.Add(run);
		return tb;
	}

	/// <summary>Terminal: a braille character stepped by the app's timer. Pixels: a stock ProgressRing.</summary>
	public FrameworkElement Spinner(Color color, out Action<int> step)
	{
		if (!IsTerminal)
		{
			step = _ => { };
			return new ProgressRing { IsActive = true, Width = 16, Height = 16, MinWidth = 0, MinHeight = 0, Foreground = B(color), Margin = new(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
		}
		const string frames = "⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏";
		var tb = Text("⠋", color); tb.Margin = new(0, 0, CellGrid.CellW, 0);
		step = tick => tb.Text = frames[tick % frames.Length].ToString();
		return tb;
	}

	/// <summary>Terminal: a bar of ▰▱ characters. Pixels: a stock ProgressBar.</summary>
	public FrameworkElement Progress(int total, Color fill, Color dim, out Action<int> set)
	{
		var label = Text("", dim);
		var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(2 * Indent, 0, 0, 0) };
		if (IsTerminal)
		{
			var bar = new TextBlock();
			set = done =>
			{
				var filled = done * 20 / total;
				bar.Inlines.Clear();
				bar.Inlines.Add(new Run { Text = "⎿ " + new string('▰', filled), Foreground = B(fill) });
				bar.Inlines.Add(new Run { Text = new string('▱', 20 - filled), Foreground = B(dim) });
				label.Text = $"  {done}/{total} tests";
			};
			row.Children.Add(bar);
		}
		else
		{
			var bar = new ProgressBar { Maximum = total, Width = 260, Foreground = B(fill), VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 12, 0) };
			set = done => { bar.Value = done; label.Text = $"{done}/{total} tests"; };
			row.Children.Add(bar);
		}
		row.Children.Add(label);
		return row;
	}
}
