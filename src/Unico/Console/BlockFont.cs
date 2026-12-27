using System.Numerics;
using Uno.UI.Composition.Drawing;

namespace Unico;

/// <summary>
/// FontFamily="Block" in the terminal: every letter is drawn two rows tall out of half-block characters.
/// The font is ours, so a "display font" is just a table of cells; other platforms map the same
/// TextBlock to a real typeface.
/// </summary>
// ponytail: A-Z only (lowercase folds to uppercase, anything else is drawn as itself on the bottom row).
public sealed class BlockFont : IFont
{
	public static readonly BlockFont Instance = new();
	private const float W = CellGrid.CellW, H = CellGrid.CellH;

	private static readonly Dictionary<char, string[]> Glyphs = new()
	{
		['A'] = ["▄▀█", "█▀█"], ['B'] = ["█▄▄", "█▄█"], ['C'] = ["█▀▀", "█▄▄"], ['D'] = ["█▀▄", "█▄▀"], ['E'] = ["█▀▀", "██▄"],
		['F'] = ["█▀▀", "█▀ "], ['G'] = ["█▀▀", "█▄█"], ['H'] = ["█ █", "█▀█"], ['I'] = ["█", "█"], ['J'] = ["  █", "█▄█"],
		['K'] = ["█▄▀", "█ █"], ['L'] = ["█  ", "█▄▄"], ['M'] = ["█▀▄▀█", "█ ▀ █"], ['N'] = ["█▄ █", "█ ▀█"], ['O'] = ["█▀█", "█▄█"],
		['P'] = ["█▀█", "█▀▀"], ['Q'] = ["█▀█", "▀▀█"], ['R'] = ["█▀█", "█▀▄"], ['S'] = ["█▀", "▄█"], ['T'] = ["▀█▀", " █ "],
		['U'] = ["█ █", "█▄█"], ['V'] = ["█ █", "▀▄▀"], ['W'] = ["█ █ █", "▀▄▀▄▀"], ['X'] = ["▀▄▀", "█ █"], ['Y'] = ["█▄█", " █ "],
		['Z'] = ["▀█", "█▄"], [' '] = ["  ", "  "],
	};

	private static string[] Rows(ushort glyph)
		=> Glyphs.TryGetValue(char.ToUpperInvariant((char)glyph), out var rows) ? rows : [" ", ((char)glyph).ToString()];

	public GlyphRun Shape(ReadOnlySpan<char> text, TextDirection direction, bool enableLigatures = true)
	{
		var n = text.Length;
		var glyphs = new ushort[n]; var advances = new float[n]; var clusters = new int[n];
		for (var i = 0; i < n; i++) { glyphs[i] = text[i]; advances[i] = GetGlyphAdvance(text[i]); clusters[i] = i; }
		return new GlyphRun(glyphs, new Vector2[n], advances, clusters);
	}

	public void BuildGlyphRun(IGeometryFactory geometry, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, IList<GlyphRunElement> elements)
	{
		for (var i = 0; i < glyphs.Length; i++)
		{
			var rows = Rows(glyphs[i]);
			for (var r = 0; r < 2; r++)
				for (var c = 0; c < rows[r].Length; c++)
					if (rows[r][c] > ' ')
						elements.Add(new GlyphOutlineRef(CharGeometry.For(rows[r][c]), new Vector2(positions[i].X + c * W, baselineY + positions[i].Y - (1 - r) * H)));
		}
	}

	public float Ascent => -(H + 12);   // two rows: the baseline is the bottom row's baseline
	public float Descent => 4;
	public float CapHeight => H + 10;
	public float? UnderlinePosition => null;
	public float? UnderlineThickness => null;
	public float? StrikeoutPosition => null;
	public float? StrikeoutThickness => null;
	public ushort GetGlyphIndex(int codepoint) => codepoint is > 0 and <= 0xFFFF ? (ushort)codepoint : (ushort)'?';
	public bool ContainsGlyph(int codepoint) => true;
	public float GetGlyphAdvance(ushort glyph) => (Rows(glyph)[0].Length + 1) * W;   // one cell between letters
	public string FamilyName => "Block";
}
