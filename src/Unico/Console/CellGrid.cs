using System.Text;
using Windows.UI;

namespace Unico;

public struct Cell
{
	public char Ch;
	public Color Fg, Bg;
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

	public static ref Cell At(int col, int row) => ref Cells[row * Cols + col];

	/// <summary>Writes only the rows that changed since the last flush, as 24-bit ANSI.</summary>
	public static void Flush(TextWriter o)
	{
		var full = _shown.Length != Cells.Length;
		var sb = new StringBuilder();
		for (var r = 0; r < Rows; r++)
		{
			if (!full && Cells.AsSpan(r * Cols, Cols).SequenceEqual(_shown.AsSpan(r * Cols, Cols), CellComparer.Instance)) continue;
			sb.Append($"\e[{r + 1};1H");
			Color? fg = null, bg = null;
			for (var c = 0; c < Cols; c++)
			{
				var cell = Cells[r * Cols + c];
				if (cell.Bg != bg) { bg = cell.Bg; sb.Append($"\e[48;2;{cell.Bg.R};{cell.Bg.G};{cell.Bg.B}m"); }
				if (cell.Fg != fg) { fg = cell.Fg; sb.Append($"\e[38;2;{cell.Fg.R};{cell.Fg.G};{cell.Fg.B}m"); }
				sb.Append(cell.Ch < ' ' ? ' ' : cell.Ch);
			}
		}
		if (sb.Length > 0) { sb.Append("\e[0m"); o.Write(sb); o.Flush(); }
		_shown = (Cell[])Cells.Clone();
	}

	public static string DumpText()
	{
		var sb = new StringBuilder();
		for (var r = 0; r < Rows; r++)
		{
			for (var c = 0; c < Cols; c++) sb.Append(Cells[r * Cols + c].Ch < ' ' ? ' ' : Cells[r * Cols + c].Ch);
			sb.Append('\n');
		}
		return sb.ToString();
	}

	private sealed class CellComparer : IEqualityComparer<Cell>
	{
		public static readonly CellComparer Instance = new();
		public bool Equals(Cell a, Cell b) => a.Ch == b.Ch && a.Fg == b.Fg && a.Bg == b.Bg;
		public int GetHashCode(Cell c) => c.Ch;
	}
}
