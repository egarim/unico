using System.Numerics;
using Uno.UI.Composition.Drawing;
using Windows.UI.Text;

namespace Unico;

/// <summary>
/// The trick that turns Uno text into terminal text: a font whose glyph index IS the character, and whose
/// every glyph is exactly one cell wide and one cell tall. Layout then measures in cells, and the drawing
/// session gets the characters back.
/// </summary>
public sealed class ConsoleFont(byte attr) : IFont
{
	// An icon font the app brings along (Font Awesome, Material Icons): its icons are drawn from their real outlines,
	// in braille dots, two cells wide for each row of height. See Outline.
	private readonly SkiaSharp.SKFont? _icons;
	private readonly int _rows = 1;
	private readonly Dictionary<ushort, IGeometry?> _outlines = new();

	internal ConsoleFont(byte attr, byte[] data, float fontSize) : this(attr)
	{
		_rows = fontSize >= 28 ? 2 : 1;
		try { if (SkiaSharp.SKTypeface.FromData(SkiaSharp.SKData.CreateCopy(data)) is { } face) _icons = new SkiaSharp.SKFont(face, _rows * 16); }
		catch (Exception e) when (e is DllNotFoundException or TypeInitializationException or EntryPointNotFoundException) { }   // no Skia here: icons stay ▫
	}

	// ponytail: the glyph id of such an icon is its own code point, in the private-use block that Glyphs also hands
	// out ids from. They can only meet in a text with thousands of different emoji drawn in an icon font.
	private bool IsIcon(ReadOnlySpan<char> element)
		=> _icons is not null && element.Length == 1 && element[0] is >= '\uE000' and <= '\uF8FF' && Glyphs.Id(element) == '▫' && _icons.Typeface.GetGlyph(element[0]) != 0;

	/// <summary>The icon's shape, centred in its box of 2 x 1 (or 4 x 2) cells, relative to the baseline origin.</summary>
	private IGeometry? Outline(ushort glyph)
	{
		if (_icons is null || glyph is < 0xE000 or > 0xF8FF) return null;
		lock (_outlines)
		{
			if (_outlines.TryGetValue(glyph, out var known)) return known;
			IGeometry? made = null;
			if (_icons.Typeface.GetGlyph(glyph) is not 0 and var id && _icons.GetGlyphPath(id) is { IsEmpty: false } path)
			{
				var b = path.Bounds;
				path.Transform(SkiaSharp.SKMatrix.CreateTranslation(_rows * CellGrid.CellW - b.MidX, 4 - _rows * 8 - b.MidY));
				made = new IconGeometry(path, _rows);
			}
			return _outlines[glyph] = made;
		}
	}

	private static readonly ConsoleFont[] Styles = [new(0), new(Cell.Bold), new(Cell.Italic), new(Cell.Bold | Cell.Italic)];
	public static readonly ConsoleFont Instance = Styles[0];
	public static ConsoleFont For(FontWeight weight, FontStyle style) => Styles[(weight.Weight >= 600 ? 1 : 0) | (style != FontStyle.Normal ? 2 : 0)];

	public GlyphRun Shape(ReadOnlySpan<char> text, TextDirection direction, bool enableLigatures = true)
	{
		var glyphs = new List<ushort>(text.Length); var advances = new List<float>(text.Length); var clusters = new List<int>(text.Length);
		// One glyph for each thing a reader sees as one character: a flag, a family or a skin-toned hand is several
		// code points, and so is a letter with a combining accent.
		for (var i = 0; i < text.Length;)
		{
			var len = System.Globalization.StringInfo.GetNextTextElementLength(text[i..]);
			var glyph = IsIcon(text.Slice(i, len)) ? text[i] : Glyphs.Id(text.Slice(i, len));
			glyphs.Add(glyph); advances.Add(GetGlyphAdvance(glyph)); clusters.Add(i);
			i += len;
		}
		return new GlyphRun(glyphs.ToArray(), new Vector2[glyphs.Count], advances.ToArray(), clusters.ToArray());
	}

	// Uno's neutral recorder turns a glyph run into "outlines" through this method. Instead of a vector outline,
	// each glyph hands back a CharGeometry that just carries its character; ConsoleSession recognises it.
	public void BuildGlyphRun(IGeometryFactory geometry, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, IList<GlyphRunElement> elements)
	{
		for (var i = 0; i < glyphs.Length; i++)
			if (glyphs[i] > ' ')
				elements.Add(new GlyphOutlineRef(Outline(glyphs[i]) ?? CharGeometry.For((char)glyphs[i], attr), new Vector2(positions[i].X, baselineY + positions[i].Y)));
	}

	internal IGeometry? Icon(ushort glyph) => Outline(glyph);

	public float Ascent => 4 - _rows * 16;
	public float Descent => 4;
	public float CapHeight => 10;
	// Uno draws these as hairlines; the drawing session turns a hairline low in a row into the underline attribute.
	public float? UnderlinePosition => 2;
	public float? UnderlineThickness => 1;
	public float? StrikeoutPosition => -4;
	public float? StrikeoutThickness => 1;
	public ushort GetGlyphIndex(int codepoint) => Glyphs.Id(char.ConvertFromUtf32(codepoint));
	public bool ContainsGlyph(int codepoint) => true;
	public float GetGlyphAdvance(ushort glyph) => glyph == ' ' ? CellGrid.CellW : Outline(glyph) is not null ? _rows * 2 * CellGrid.CellW : Glyphs.Width((char)glyph) * CellGrid.CellW;
	public string FamilyName => "Console";
}

/// <summary>
/// Glyph ids are 16 bits, and so is a cell's character. Anything that is not one plain 16-bit character (most
/// emoji, and every character made of several code points) gets an id from the private-use block, and is turned
/// back into its real text when the screen is written.
/// </summary>
internal static class Glyphs
{
	private static readonly Dictionary<string, ushort> Ids = new();
	private static readonly List<string> Texts = new();

	public static ushort Id(ReadOnlySpan<char> text)
	{
		if (text.Length == 1 && !Joiner(text[0])) return ZeroWidth(text[0]) ? ' ' : text[0] is < '\uE000' or > '\uF8FF' ? text[0] : Icon(text[0]);
		lock (Ids)
		{
			var key = text.ToString();
			if (Ids.TryGetValue(key, out var id)) return id;
			if (Texts.Count >= 0x1900) return '?';   // ponytail: 6400 distinct ones per run
			Texts.Add(key);
			return Ids[key] = (ushort)(0xE000 + Texts.Count - 1);
		}
	}

	/// <summary>
	/// A character of an icon font (Segoe Fluent Icons, and Uno's copy of it) as the nearest ordinary character.
	/// ponytail: the few that apps use most; any other icon shows as a small square. Add to the list as needed.
	/// </summary>
	private static char Icon(char ch) => ch switch
	{
		'\uE700' => '☰', '\uE710' => '+', '\uE738' => '−', '\uE711' or '\uE8BB' or '\uE894' => '✕', '\uE712' => '…',
		'\uE713' => '⚙', '\uE715' => '✉', '\uE721' => '⌕', '\uE72A' => '→', '\uE72B' => '←', '\uE72C' => '↻',
		'\uE734' => '☆', '\uE735' => '★', '\uE73E' or '\uE8FB' => '✓', '\uE70D' => '▾', '\uE70E' => '▴',
		'\uE76B' => '‹', '\uE76C' => '›', '\uE70F' => '✎', '\uE80F' => '⌂', '\uE74A' or '\uE898' => '↑', '\uE74B' or '\uE896' => '↓',
		'\uE921' => '─', '\uE922' => '□', '\uE923' => '❐', '\uE946' => 'ⓘ', '\uE7BA' => '⚠', '\uE897' => '?',
		'\uEB51' => '♡', '\uEB52' => '♥', '\uE768' => '▶', '\uE769' => '‖', '\uE71A' => '■',
		// The older Segoe MDL2 code points that Fluent's own templates still use (the drop-down arrow, the clear button).
		'\uE0E5' or '\uE099' or '\uE011' => '▾', '\uE0E4' or '\uE010' => '▴', '\uE0E2' or '\uE012' => '‹', '\uE0E3' or '\uE013' => '›',
		'\uE10A' or '\uE106' => '✕', '\uE10B' or '\uE001' or '\uE0E7' => '✓', '\uE094' or '\uE11A' => '⌕', '\uE052' => '◉',
		_ => '▫',
	};

	/// <summary>The text a cell's character stands for.</summary>
	public static string Text(char ch)
	{
		if (ch is < '\uE000' or > '\uF8FF') return ch.ToString();
		lock (Ids) return ch - 0xE000 < Texts.Count ? Texts[ch - 0xE000] : "?";
	}

	/// <summary>The first code point of a cell's character. ponytail: recordings keep only this, so a film shows a flag as its first letter.</summary>
	public static int Codepoint(char ch) => char.ConvertToUtf32(Text(ch), 0);

	private static bool ZeroWidth(int cp) => cp is (>= 0x200B and <= 0x200F) or 0xFEFF or (>= 0xFE00 and <= 0xFE0F) or (>= 0x0300 and <= 0x036F);

	// Uno starts a new run at these (their script is "inherited"), so they reach the font alone. They keep an id
	// and no width, and the drawing session joins them to the character before them: see Join.
	private static bool Joiner(int cp) => cp is 0x200D or 0xFE0F or (>= 0x0300 and <= 0x036F);
	public static bool IsJoiner(char ch) => ch is >= '\uE000' and <= '\uF8FF' && Text(ch) is var t && Joiner(char.ConvertToUtf32(t, 0)) && t.Length <= 2;
	public static bool EndsWithJoin(char ch) => Text(ch).EndsWith('\u200D');

	/// <summary>The id of two characters as one, or 0 when that would change how many cells the first one takes.</summary>
	public static char Join(char first, char second)
	{
		var id = (char)Id(Text(first) + Text(second));
		return Width(id) == Width(first) ? id : '\0';
	}

	private static bool Wide(int cp) => cp is (>= 0x1100 and <= 0x115F) or (>= 0x2E80 and <= 0x303E) or (>= 0x3041 and <= 0x4DBF)
		or (>= 0x4E00 and <= 0xA4CF) or (>= 0xAC00 and <= 0xD7A3) or (>= 0xF900 and <= 0xFAFF) or (>= 0xFE30 and <= 0xFE4F)
		or (>= 0xFF00 and <= 0xFF60) or (>= 0xFFE0 and <= 0xFFE6) or (>= 0x1F1E6 and <= 0x1F1FF) or (>= 0x1F300 and <= 0x1F64F)
		or (>= 0x1F680 and <= 0x1F6FF) or (>= 0x1F900 and <= 0x1FAFF) or (>= 0x20000 and <= 0x3FFFD);

	/// <summary>
	/// Cells a character takes: 2 for East Asian wide characters and emoji, else 1. A character of several code
	/// points is as wide as its widest part, and 2 when it asks for emoji presentation (U+FE0F).
	/// </summary>
	public static int Width(char ch)
	{
		if (ch is < '\uE000' or > '\uF8FF') return Wide(ch) ? 2 : 1;
		if (IsJoiner(ch)) return 0;
		foreach (var rune in Text(ch).EnumerateRunes()) if (rune.Value == 0xFE0F || Wide(rune.Value)) return 2;
		return 1;
	}

	/// <summary>Writes cell <paramref name="col"/> of a row. The right half of a wide character writes nothing: the terminal already moved past it.</summary>
	public static void Append(System.Text.StringBuilder sb, Cell[] cells, int rowStart, int col)
	{
		var ch = cells[rowStart + col].Ch;
		if (ch == '\0' && col > 0 && Width(cells[rowStart + col - 1].Ch) == 2) return;
		if (ch < ' ') sb.Append(' ');
		else if (ch is < '\uE000' or > '\uF8FF') sb.Append(ch);
		else sb.Append(Text(ch));
	}

	// ponytail: the check. `dotnet Unico.Gallery.dll --check-glyphs` runs it in CI.
	public static void Check()
	{
		static void Is(bool ok, string what) { if (!ok) throw new InvalidOperationException("glyphs: " + what); }
		// Colours for terminals without 24 bits: the cube, the grey ramp and the 16 basic ones.
		var was = CellGrid.Colours;
		CellGrid.Colours = 256;
		Is(CellGrid.Sgr(Windows.UI.Color.FromArgb(255, 255, 0, 0), 38) == "\e[38;5;196m" && CellGrid.Sgr(Windows.UI.Color.FromArgb(255, 128, 128, 128), 48) == "\e[48;5;244m", "256 colours");
		CellGrid.Colours = 16;
		Is(CellGrid.Sgr(Windows.UI.Color.FromArgb(255, 250, 250, 250), 38) == "\e[97m" && CellGrid.Sgr(Windows.UI.Color.FromArgb(255, 10, 10, 200), 48) == "\e[44m", "16 colours");
		CellGrid.Colours = was;
		var run = ConsoleFont.Instance.Shape("a🇸🇻👨‍👩‍👧👍🏽e\u0301❤️日", default);
		Is(run.Glyphs.Length == 7, $"7 characters, got {run.Glyphs.Length}");
		Is(Text((char)run.Glyphs[1]) == "🇸🇻" && Width((char)run.Glyphs[1]) == 2, "a flag is one wide character");
		Is(Text((char)run.Glyphs[2]) == "👨‍👩‍👧" && Width((char)run.Glyphs[2]) == 2, "a family is one wide character");
		Is(Width((char)run.Glyphs[3]) == 2, "a skin tone joins its hand");
		Is(Text((char)run.Glyphs[4]) == "e\u0301" && Width((char)run.Glyphs[4]) == 1, "an accent joins its letter, one cell");
		Is(Width((char)run.Glyphs[5]) == 2, "a heart with U+FE0F is wide");
		Is(run.Glyphs[6] == '日' && Width('日') == 2, "a plain wide character keeps its own id");
		var alone = (char)ConsoleFont.Instance.Shape("\u200D", default).Glyphs[0];
		Is(IsJoiner(alone) && ConsoleFont.Instance.GetGlyphAdvance(alone) == 0, "a joiner alone takes no room");
		var both = Join(Join((char)Id("👩"), alone), (char)Id("💻"));
		Is(Text(both) == "👩\u200D💻" && Width(both) == 2, "two emoji join across runs");
		Is(Join('❤', (char)Id("\uFE0F")) == '\0', "a narrow character is not made wide after layout");
	}
}

public sealed class ConsoleFontProvider : IFontProvider
{
	// Font size is ignored: a terminal has one size. The family picks the cell font; weight and style become bold and italic.
	private static IFont Pick(string? family, FontWeight weight, FontStyle style)
		=> family is not null && family.Contains("Block", StringComparison.OrdinalIgnoreCase) ? BlockFont.Instance : ConsoleFont.For(weight, style);

	// A font file the app ships. Its letters are terminal text like any other; only icons that have no ordinary
	// character are drawn from the file.
	public IFont? CreateFont(byte[] data, string? familyNameHint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize)
		=> Pick(familyNameHint, weight, style) is ConsoleFont ? new ConsoleFont((byte)((weight.Weight >= 600 ? Cell.Bold : 0) | (style != FontStyle.Normal ? Cell.Italic : 0)), data, fontSize) : BlockFont.Instance;
	public IFont? MatchFamily(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => Pick(familyName, weight, style);
	public ValueTask<IFont?> MatchFamilyAsync(string familyName, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(Pick(familyName, weight, style));
	public ValueTask<IFont?> MatchCharacterAsync(int codepoint, FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => new(ConsoleFont.For(weight, style));
	public IFont GetDefaultFont(FontWeight weight, FontStretch stretch, FontStyle style, float fontSize) => ConsoleFont.For(weight, style);
}

/// <summary>An icon's outline from a font file. The drawing session only asks where it is and whether a point is inside.</summary>
internal sealed class IconGeometry(SkiaSharp.SKPath path, int rows) : DrawingResource, IGeometry
{
	public int Rows => rows;
	public Windows.Foundation.Rect Bounds => new(path.Bounds.Left, path.Bounds.Top, path.Bounds.Width, path.Bounds.Height);
	public GeometryFillRule FillRule => default;
	public bool IsEmpty => false;
	public int SegmentCount => 0;
	public bool FillContains(Vector2 point) => path.Contains(point.X, point.Y);
	public IGeometry Transform(Matrix3x2 matrix) => this;
	public IGeometry Combine(IGeometry other, GeometryCombineMode mode) => this;
	public IGeometry GetFilledGeometry(float trimStart, float trimEnd) => this;
	public IGeometry GetStrokeFillGeometry(in StrokeStyle style) => this;
	public void StreamFlattened(IFlattenedPathSink sink) { }
	public void StreamSegments(IGeometrySink sink) { }
	public override void Free() { }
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
	public override void Free() { }
}
