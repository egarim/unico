using System.Numerics;
using Uno.UI.Composition.Drawing;
using Windows.UI.Text;

namespace Unico;

/// <summary>
/// The trick that turns Uno text into terminal text: a font whose glyph index IS the character, and whose
/// every glyph is exactly one cell wide and one cell tall. Layout then measures in cells, and the drawing
/// session gets the characters back.
/// </summary>
// ponytail: one codepoint is one glyph. Emoji built from several codepoints (skin tones, families, flags) show
// as their parts; that needs grapheme clustering.
public sealed class ConsoleFont(byte attr) : IFont
{
	private static readonly ConsoleFont[] Styles = [new(0), new(Cell.Bold), new(Cell.Italic), new(Cell.Bold | Cell.Italic)];
	public static readonly ConsoleFont Instance = Styles[0];
	public static ConsoleFont For(FontWeight weight, FontStyle style) => Styles[(weight.Weight >= 600 ? 1 : 0) | (style != FontStyle.Normal ? 2 : 0)];

	public GlyphRun Shape(ReadOnlySpan<char> text, TextDirection direction, bool enableLigatures = true)
	{
		var glyphs = new List<ushort>(text.Length); var advances = new List<float>(text.Length); var clusters = new List<int>(text.Length);
		for (var i = 0; i < text.Length;)
		{
			var pair = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
			var cp = pair ? char.ConvertToUtf32(text[i], text[i + 1]) : text[i];
			var glyph = GetGlyphIndex(cp);
			glyphs.Add(glyph); advances.Add(GetGlyphAdvance(glyph)); clusters.Add(i);
			i += pair ? 2 : 1;
		}
		return new GlyphRun(glyphs.ToArray(), new Vector2[glyphs.Count], advances.ToArray(), clusters.ToArray());
	}

	// Uno's neutral recorder turns a glyph run into "outlines" through this method. Instead of a vector outline,
	// each glyph hands back a CharGeometry that just carries its character; ConsoleSession recognises it.
	public void BuildGlyphRun(IGeometryFactory geometry, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, IList<GlyphRunElement> elements)
	{
		for (var i = 0; i < glyphs.Length; i++)
			if (glyphs[i] > ' ')
				elements.Add(new GlyphOutlineRef(CharGeometry.For((char)glyphs[i], attr), new Vector2(positions[i].X, baselineY + positions[i].Y)));
	}

	public float Ascent => -12;
	public float Descent => 4;
	public float CapHeight => 10;
	// Uno draws these as hairlines; the drawing session turns a hairline low in a row into the underline attribute.
	public float? UnderlinePosition => 2;
	public float? UnderlineThickness => 1;
	public float? StrikeoutPosition => -4;
	public float? StrikeoutThickness => 1;
	public ushort GetGlyphIndex(int codepoint) => Glyphs.ZeroWidth(codepoint) ? ' ' : Glyphs.Id(codepoint);
	public bool ContainsGlyph(int codepoint) => true;
	public float GetGlyphAdvance(ushort glyph) => glyph == ' ' ? CellGrid.CellW : Glyphs.Width((char)glyph) * CellGrid.CellW;
	public string FamilyName => "Console";
}

/// <summary>
/// Glyph ids are 16 bits, and so is a cell's character. A character above U+FFFF (most emoji) gets an id from the
/// private-use block, and is turned back into the real character when the screen is written.
/// </summary>
internal static class Glyphs
{
	private static readonly Dictionary<int, ushort> Ids = new();
	private static readonly List<int> Codepoints = new();

	public static ushort Id(int cp)
	{
		if (cp is > 0 and < 0xE000 or > 0xF8FF and <= 0xFFFF) return (ushort)cp;
		lock (Ids)
		{
			if (Ids.TryGetValue(cp, out var id)) return id;
			if (cp <= 0 || Codepoints.Count >= 0x1900) return '?';   // ponytail: 6400 distinct ones per run
			Codepoints.Add(cp);
			return Ids[cp] = (ushort)(0xE000 + Codepoints.Count - 1);
		}
	}

	public static int Codepoint(char ch)
	{
		if (ch is < '\uE000' or > '\uF8FF') return ch;
		lock (Ids) return ch - 0xE000 < Codepoints.Count ? Codepoints[ch - 0xE000] : ch;
	}

	public static bool ZeroWidth(int cp) => cp is (>= 0x200B and <= 0x200F) or 0xFEFF or (>= 0xFE00 and <= 0xFE0F) or (>= 0x0300 and <= 0x036F);

	/// <summary>Cells a character takes: 2 for East Asian wide characters and emoji, else 1.</summary>
	public static int Width(char ch) => Codepoint(ch) is (>= 0x1100 and <= 0x115F) or (>= 0x2E80 and <= 0x303E) or (>= 0x3041 and <= 0x4DBF)
		or (>= 0x4E00 and <= 0xA4CF) or (>= 0xAC00 and <= 0xD7A3) or (>= 0xF900 and <= 0xFAFF) or (>= 0xFE30 and <= 0xFE4F)
		or (>= 0xFF00 and <= 0xFF60) or (>= 0xFFE0 and <= 0xFFE6) or (>= 0x1F300 and <= 0x1F64F) or (>= 0x1F680 and <= 0x1F6FF)
		or (>= 0x1F900 and <= 0x1FAFF) or (>= 0x20000 and <= 0x3FFFD) ? 2 : 1;

	/// <summary>Writes cell <paramref name="col"/> of a row. The right half of a wide character writes nothing: the terminal already moved past it.</summary>
	public static void Append(System.Text.StringBuilder sb, Cell[] cells, int rowStart, int col)
	{
		var ch = cells[rowStart + col].Ch;
		if (ch == '\0' && col > 0 && Width(cells[rowStart + col - 1].Ch) == 2) return;
		if (ch < ' ') sb.Append(' ');
		else if (ch is < '\uE000' or > '\uF8FF') sb.Append(ch);
		else sb.Append(char.ConvertFromUtf32(Codepoint(ch)));
	}
}

public sealed class ConsoleFontProvider : IFontProvider
{
	// Font size is ignored: a terminal has one size. The family picks the cell font; weight and style become bold and italic.
	private static IFont Pick(string? family, FontWeight weight, FontStyle style)
		=> family is not null && family.Contains("Block", StringComparison.OrdinalIgnoreCase) ? BlockFont.Instance : ConsoleFont.For(weight, style);

	public IFont? CreateFont(byte[] data, string? familyNameHint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => Pick(familyNameHint, weight, style);
	public IFont? MatchFamily(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => Pick(familyName, weight, style);
	public ValueTask<IFont?> MatchFamilyAsync(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(Pick(familyName, weight, style));
	public ValueTask<IFont?> MatchCharacterAsync(int codepoint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(ConsoleFont.For(weight, style));
	public IFont GetDefaultFont(FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => ConsoleFont.For(weight, style);
}

/// <summary>A "glyph outline" that is really one character, placed at its baseline origin.</summary>
internal sealed class CharGeometry(char ch, byte attr) : DrawingResource, IGeometry
{
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, CharGeometry> Cache = new();
	public static CharGeometry For(char ch, byte attr = 0) => Cache.GetOrAdd(attr << 16 | ch, _ => new CharGeometry(ch, attr));

	public byte Attr => attr;
	public char Ch => ch;
	public Windows.Foundation.Rect Bounds => new(0, -12, CellGrid.CellW, CellGrid.CellH);
	public GeometryFillRule FillRule => default;
	public bool IsEmpty => false;
	public int SegmentCount => 0;
	public bool FillContains(Vector2 point) => false;
	public IGeometry Transform(Matrix3x2 matrix) => this;
	public IGeometry Combine(IGeometry other, GeometryCombineMode mode) => this;
	public IGeometry GetFilledGeometry(float trimStart, float trimEnd) => this;
	public IGeometry GetStrokeFillGeometry(in StrokeStyle style) => this;
	public void StreamFlattened(IFlattenedPathSink sink) { }
	public void StreamSegments(IGeometrySink sink) { }
	protected override void Free() { }
}
