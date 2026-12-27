using System.Numerics;
using Uno.UI.Composition.Drawing;
using Windows.UI.Text;

namespace Unico;

/// <summary>
/// The trick that turns Uno text into terminal text: a font whose glyph index IS the character, and whose
/// every glyph is exactly one cell wide and one cell tall. Layout then measures in cells, and the drawing
/// session gets the characters back.
/// </summary>
// ponytail: UTF-16 units only, every char one cell. Wide (CJK) and non-BMP (emoji) chars need a width table
// and a glyph-id table, since glyph ids are 16-bit.
public sealed class ConsoleFont : IFont
{
	public static readonly ConsoleFont Instance = new();

	public GlyphRun Shape(ReadOnlySpan<char> text, TextDirection direction, bool enableLigatures = true)
	{
		var n = text.Length;
		var glyphs = new ushort[n]; var offsets = new Vector2[n]; var advances = new float[n]; var clusters = new int[n];
		for (var i = 0; i < n; i++) { glyphs[i] = text[i]; advances[i] = CellGrid.CellW; clusters[i] = i; }
		return new GlyphRun(glyphs, offsets, advances, clusters);
	}

	// Uno's neutral recorder turns a glyph run into "outlines" through this method. Instead of a vector outline,
	// each glyph hands back a CharGeometry that just carries its character; ConsoleSession recognises it.
	public void BuildGlyphRun(IGeometryFactory geometry, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, IList<GlyphRunElement> elements)
	{
		for (var i = 0; i < glyphs.Length; i++)
			if (glyphs[i] > ' ')
				elements.Add(new GlyphOutlineRef(CharGeometry.For((char)glyphs[i]), new Vector2(positions[i].X, baselineY + positions[i].Y)));
	}

	public float Ascent => -12;
	public float Descent => 4;
	public float CapHeight => 10;
	public float? UnderlinePosition => null;
	public float? UnderlineThickness => null;
	public float? StrikeoutPosition => null;
	public float? StrikeoutThickness => null;
	public ushort GetGlyphIndex(int codepoint) => codepoint is > 0 and <= 0xFFFF ? (ushort)codepoint : (ushort)'?';
	public bool ContainsGlyph(int codepoint) => true;
	public float GetGlyphAdvance(ushort glyph) => CellGrid.CellW;
	public string FamilyName => "Console";
}

public sealed class ConsoleFontProvider : IFontProvider
{
	// Font size, weight and style are ignored: a terminal has one size. The family picks the cell font.
	private static IFont Pick(string? family) => family is not null && family.Contains("Block", StringComparison.OrdinalIgnoreCase) ? BlockFont.Instance : ConsoleFont.Instance;

	public IFont? CreateFont(byte[] data, string? familyNameHint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => Pick(familyNameHint);
	public IFont? MatchFamily(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => Pick(familyName);
	public ValueTask<IFont?> MatchFamilyAsync(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(Pick(familyName));
	public ValueTask<IFont?> MatchCharacterAsync(int codepoint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(ConsoleFont.Instance);
	public IFont GetDefaultFont(FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => ConsoleFont.Instance;
}

/// <summary>A "glyph outline" that is really one character, placed at its baseline origin.</summary>
internal sealed class CharGeometry(char ch) : DrawingResource, IGeometry
{
	private static readonly CharGeometry?[] Cache = new CharGeometry?[0x10000];
	public static CharGeometry For(char ch) => Cache[ch] ??= new CharGeometry(ch);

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
