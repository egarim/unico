using System.Text;
using Windows.UI;

namespace Unico;

public struct Cell
{
	public char Ch;   // a character, a glyph id for one outside the 16-bit range (see Glyphs), or '\0' for the right half of a wide one
	public Color Fg, Bg;
	public byte Attr; // Bold | Italic | Underline | Strike
	public const byte Bold = 1, Italic = 2, Underline = 4, Strike = 8;
}

/// <summary>The terminal as a grid of character cells. One cell = CellW x CellH logical pixels of Uno layout.</summary>
// ponytail: one static screen; make it per-window if a console app ever needs more than one window.
public static class CellGrid
{
	public const int CellW = 8, CellH = 16;

	public static int Cols { get; private set; }
	public static int Rows { get; private set; }
	public static Cell[] Cells = [];
	private static Cell[] _shown = [];
	public static readonly Color DefaultBg = Color.FromArgb(255, 12, 12, 16), DefaultFg = Color.FromArgb(255, 220, 220, 220);

	public static void Resize(int cols, int rows)
	{
		Cols = cols; Rows = rows;
		Cells = new Cell[cols * rows];
		_shown = [];
		Clear(DefaultBg);
	}

	public static void Clear(Color bg)
	{
		if (bg.A == 0) bg = DefaultBg;
		Array.Fill(Cells, new Cell { Ch = ' ', Fg = DefaultFg, Bg = bg });
	}

	/// <summary>UNICO_TRACE_CELL=col,row writes, to the app's log, which drawing calls touched that cell: for finding out why it looks wrong.</summary>
	private static readonly int[]? Trace = Environment.GetEnvironmentVariable("UNICO_TRACE_CELL")?.Split(',').Select(p => int.TryParse(p, out var v) ? v : -1).ToArray();

	public static ref Cell At(int col, int row)
	{
		if (Trace is [var tc, var tr] && tc == col && tr == row)
			Console.Error.WriteLine("trace: " + string.Join(" < ", new System.Diagnostics.StackTrace(1).GetFrames().Take(4).Select(f => f.GetMethod()?.Name)) + Environment.NewLine + $"  cell was {(int)Cells[row * Cols + col].Ch:x} fg {Cells[row * Cols + col].Fg} bg {Cells[row * Cols + col].Bg}");
		return ref Cells[row * Cols + col];
	}

	/// <summary>Writes only the rows that changed since the last flush, as 24-bit ANSI.</summary>
	/// <summary>Pixel mode: a BGRA picture becomes half blocks, the upper pixel as the character's colour and the lower as its background.</summary>
	public static unsafe void FromPixels(nint bgra, int width, int height)
	{
		var px = (byte*)bgra;
		Color At(int x, int y) { var p = px + (Math.Min(y, height - 1) * width + Math.Min(x, width - 1)) * 4; return Color.FromArgb(255, p[2], p[1], p[0]); }
		for (var r = 0; r < Rows; r++)
			for (var c = 0; c < Cols; c++)
				Cells[r * Cols + c] = new Cell { Ch = '▀', Fg = At(c, r * 2), Bg = At(c, r * 2 + 1) };
	}

	public static void Flush(TextWriter o)
	{
		var full = _shown.Length != Cells.Length;
		if (Trace is [var tc, var tr] && tc < Cols && tr < Rows) Console.Error.WriteLine($"trace: shown as {(int)At(tc, tr).Ch:x} fg {At(tc, tr).Fg} bg {At(tc, tr).Bg}");
		var sb = new StringBuilder();
		for (var r = 0; r < Rows; r++)
		{
			if (!full && Cells.AsSpan(r * Cols, Cols).SequenceEqual(_shown.AsSpan(r * Cols, Cols), CellComparer.Instance)) continue;
			sb.Append($"\e[{r + 1};1H");
			Color? fg = null, bg = null; byte attr = 0;
			for (var c = 0; c < Cols; c++)
			{
				var cell = Cells[r * Cols + c];
				if (cell.Bg != bg) { bg = cell.Bg; sb.Append(Sgr(cell.Bg, 48)); }
				// With 16 colours, text and its background can land on the same one (dim text on a button): the text
				// then takes black or white, whichever can be read.
				if (Colours == 16 && cell.Ch > ' ' && cell.Ch != '▀' && Index16(cell.Fg) == Index16(cell.Bg))
					cell.Fg = Index16(cell.Bg) is 0 or 1 or 4 or 5 or 8 ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 0, 0, 0);
				if (cell.Fg != fg) { fg = cell.Fg; sb.Append(Sgr(cell.Fg, 38)); }
				if (cell.Attr != attr)
				{
					attr = cell.Attr;
					sb.Append("\e[22;23;24;29").Append((attr & Cell.Bold) != 0 ? ";1" : "").Append((attr & Cell.Italic) != 0 ? ";3" : "")
						.Append((attr & Cell.Underline) != 0 ? ";4" : "").Append((attr & Cell.Strike) != 0 ? ";9" : "").Append('m');
				}
				Glyphs.Append(sb, Cells, r * Cols, c);
				// A terminal that does not know a joined emoji draws its parts, each two cells wide. Saying where the
				// next cell is keeps the rest of the row in place there.
				if (cell.Ch is >= '\uE000' and <= '\uF8FF' && Glyphs.Text(cell.Ch).Length > 2) sb.Append($"\e[{c + 1 + Glyphs.Width(cell.Ch)}G");
			}
		}
		if (sb.Length > 0) { sb.Append("\e[0m"); o.Write(sb); o.Flush(); }
		_shown = (Cell[])Cells.Clone();
	}

	/// <summary>
	/// How many colours the terminal shows: 24 (bits, the default), 256 or 16. UNICO_COLORS sets it. Otherwise it is
	/// 256 in Apple's Terminal and 16 on the Linux text console, the two common ones without 24-bit colour.
	/// </summary>
	// ponytail: guessed from three environment variables; a terminal that guesses wrong needs UNICO_COLORS.
	public static int Colours = Environment.GetEnvironmentVariable("UNICO_COLORS") switch
	{
		"256" => 256, "16" => 16, "24" => 24,
		_ when Environment.GetEnvironmentVariable("COLORTERM") is "truecolor" or "24bit" => 24,
		_ when Environment.GetEnvironmentVariable("TERM_PROGRAM") == "Apple_Terminal" => 256,
		_ when Environment.GetEnvironmentVariable("TERM") is "linux" or "vt100" or "vt220" or "ansi" => 16,
		_ => 24,
	};

	// The 16 colours as xterm shows them; a terminal's own palette may differ a little.
	private static readonly (int r, int g, int b)[] Basic =
	[
		(0, 0, 0), (205, 0, 0), (0, 205, 0), (205, 205, 0), (0, 0, 238), (205, 0, 205), (0, 205, 205), (229, 229, 229),
		(127, 127, 127), (255, 0, 0), (0, 255, 0), (255, 255, 0), (92, 92, 255), (255, 0, 255), (0, 255, 255), (255, 255, 255),
	];

	/// <summary>The escape code for a colour; <paramref name="kind"/> is 38 for text and 48 for the background.</summary>
	internal static string Sgr(Color c, int kind)
	{
		if (Colours == 24) return $"\e[{kind};2;{c.R};{c.G};{c.B}m";
		if (Colours == 256)
		{
			// The 6x6x6 colour cube, or one of the 24 greys when the colour is nearly grey.
			static int Step(int v) => v < 48 ? 0 : v < 115 ? 1 : (v - 35) / 40;
			var grey = Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) < 12;
			var index = grey ? (c.R < 5 ? 16 : c.R > 246 ? 231 : 232 + Math.Min(23, (c.R - 8) / 10)) : 16 + 36 * Step(c.R) + 6 * Step(c.G) + Step(c.B);
			return $"\e[{kind};5;{index}m";
		}
		var best = Index16(c);
		return $"\e[{(kind == 38 ? 30 : 40) + best % 8 + (best >= 8 ? 60 : 0)}m";
	}

	private static int Index16(Color c)
	{
		var best = 0;
		for (var i = 1; i < 16; i++)
			if (Far(Basic[i]) < Far(Basic[best])) best = i;
		// A dark surface (a button, a text box) is nearest to black, and would vanish into the background: it gets dark grey.
		return best == 0 && Math.Max(c.R, Math.Max(c.G, c.B)) > 40 ? 8 : best;
		int Far((int r, int g, int b) p) => (p.r - c.R) * (p.r - c.R) + (p.g - c.G) * (p.g - c.G) + (p.b - c.B) * (p.b - c.B);
	}

	public static string DumpText()
	{
		var sb = new StringBuilder();
		for (var r = 0; r < Rows; r++)
		{
			for (var c = 0; c < Cols; c++) Glyphs.Append(sb, Cells, r * Cols, c);
			sb.Append('\n');
		}
		return sb.ToString();
	}

	private sealed class CellComparer : IEqualityComparer<Cell>
	{
		public static readonly CellComparer Instance = new();
		public bool Equals(Cell a, Cell b) => a.Ch == b.Ch && a.Fg == b.Fg && a.Bg == b.Bg && a.Attr == b.Attr;
		public int GetHashCode(Cell c) => c.Ch;
	}
}
