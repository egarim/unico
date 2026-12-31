using System.Numerics;
using Uno.UI.Composition.Drawing;
using Windows.Foundation;
using Windows.UI;

namespace Unico;

/// <summary>A Uno drawing backend that paints into <see cref="CellGrid"/> instead of pixels.</summary>
public sealed class ConsoleBackend : IGraphicsProvider<IGraphicsContext>, IDrawingFactory<ISoftwareRenderTarget>
{
	public IReadOnlyList<GraphicsContextKind> PreferredContexts { get; } = [GraphicsContextKind.Software];
	public IDrawingFactory CreateGraphics(IGraphicsContext context) => this;

	public IPresentSession BeginPresent(ISoftwareRenderTarget target, ReadOnlySpan<Rect> damage)
	{
		CellGrid.Clear(CellGrid.DefaultBg);
		return new ConsoleSession(this);
	}

	// The neutral recorder ships in Uno.UI.Composition.Drawing; it replays the same verbs into ConsoleSession.
	public ICommandRecorder CreateRecording() => new CommandListRecorder(this);

	// ponytail: effects and offscreen layers have no cell equivalent; they are inert handles.
	public ITexture RenderOffscreen(int pixelWidth, int pixelHeight, Action<IDrawingSession> render) => new Inert(pixelWidth, pixelHeight);
	public Task<IImage> SnapshotAsync(ITexture texture) => Task.FromResult<IImage>(new Inert(texture.PixelWidth, texture.PixelHeight));
	public ITexture CreateTexture(IImage image)
	{
		var px = new byte[image.PixelWidth * image.PixelHeight * 4];
		image.CopyPixels(px);
		return new Inert(image.PixelWidth, image.PixelHeight) { Pixels = px };
	}
	public ITexture CreateTexture(int pixelWidth, int pixelHeight, ReadOnlySpan<byte> bgraPremul) => new Inert(pixelWidth, pixelHeight) { Pixels = bgraPremul.ToArray() };
	public IShader CreateLinearGradientShader(Vector2 start, Vector2 end, Color[] colors, float[] colorPositions, GradientTileMode tileMode, Matrix3x2 localMatrix)
		=> Gradient(colors, colorPositions, localMatrix, p => (end - start).LengthSquared() is > 0 and var l ? Vector2.Dot(p - start, end - start) / l : 0);
	public IShader CreateRadialGradientShader(Vector2 center, Vector2 gradientOrigin, float radiusX, float radiusY, Color[] colors, float[] colorPositions, GradientTileMode tileMode, Matrix3x2 localMatrix)
		=> Gradient(colors, colorPositions, localMatrix, p => ((p - center) / new Vector2(Math.Max(radiusX, 1e-3f), Math.Max(radiusY, 1e-3f))).Length());

	/// <summary>A gradient is a function from a point to a colour; a cell takes the colour at its centre.</summary>
	private static Inert Gradient(Color[] colors, float[] positions, Matrix3x2 local, Func<Vector2, float> along)
	{
		if (!Matrix3x2.Invert(local, out var inverse)) inverse = Matrix3x2.Identity;
		return new Inert(colors)
		{
			At = colors.Length == 0 ? null : p =>
			{
				var t = Math.Clamp(along(Vector2.Transform(p, inverse)), 0, 1);
				var i = 0;
				while (i < colors.Length - 2 && t > positions[i + 1]) i++;
				if (colors.Length == 1 || t <= positions[i]) return colors[i];
				var k = Math.Clamp((t - positions[i]) / Math.Max(positions[i + 1] - positions[i], 1e-6f), 0, 1);
				Color a = colors[i], b = colors[i + 1];
				return Color.FromArgb((byte)(a.A + (b.A - a.A) * k), (byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
			},
		};
	}
	public IColorFilter CreateTintColorFilter(Color color) => new Inert();
	public IColorFilter CreateColorMatrixColorFilter(float[] matrix) => new Inert();
	// Acrylic (the see-through material behind menus, drop-downs and dialogs) is a blur of what is behind, with colours laid over it.
	// A terminal cannot blur, so the surface gets the strongest of those colours, solid. Other effects are not drawn.
	public IEffectFilter? CreateEffectFilter(EffectNode tree, Rect bounds)
	{
		static IEnumerable<EffectNode> All(EffectNode n) => n.Children.SelectMany(All).Prepend(n);
		var nodes = All(tree).ToList();
		if (!nodes.Any(n => n is BlurEffectNode) || nodes.OfType<ColorInput>().MaxBy(c => c.Color.A) is not { Color: var tint }) return null;
		return new Inert([Color.FromArgb(255, tint.R, tint.G, tint.B)]) { Bounds = bounds };
	}
	public IEffectFilter CreateDropShadowFilter(float dx, float dy, float sigmaX, float sigmaY, Color color) => new Inert();

	internal sealed class Inert : DrawingResource, ITexture, IImage, IShader, IColorFilter, IEffectFilter
	{
		public Inert(int w = 0, int h = 0) { PixelWidth = w; PixelHeight = h; }
		public Inert(Color[] colors) => Color = colors.Length > 0 ? colors[0] : default;
		public Color Color { get; }
		public Func<Vector2, Color>? At { get; init; }   // gradients
		public byte[]? Pixels { get; init; }   // BGRA, premultiplied
		public Rect Bounds { get; init; }      // effects
		public int PixelWidth { get; }
		public int PixelHeight { get; }
		public void CopyPixels(Span<byte> destination) => destination.Clear();
		public override void Free() { }
	}
}

internal sealed class ConsoleSession(ConsoleBackend factory) : IPresentSession
{
	private const float W = CellGrid.CellW, H = CellGrid.CellH;
	private static readonly Rect NoClip = new(-1e6, -1e6, 2e6, 2e6);
	private readonly Stack<(Matrix4x4, Rect, Rect?)> _stack = new();
	private Rect? _hole;   // a Difference clip: Uno draws some borders as "fill the outer shape minus the inner one"
	private Matrix4x4 _m = Matrix4x4.Identity;
	private Rect _clip = NoClip;

	public static readonly Dictionary<string, int> Unhandled = new();
	private static void Miss(string verb) => Unhandled[verb] = Unhandled.GetValueOrDefault(verb) + 1;

	public Matrix4x4 TotalMatrix => _m;
	public object? NativeSurface => null;
	public IDrawingFactory Factory => factory;

	public void SetMatrix(in Matrix4x4 matrix) => _m = matrix;
	public void Concat(in Matrix4x4 matrix) => _m = matrix * _m;
	public void Translate(float dx, float dy) => _m = Matrix4x4.CreateTranslation(dx, dy, 0) * _m;
	public void Scale(float sx, float sy) => _m = Matrix4x4.CreateScale(sx, sy, 1) * _m;
	public int Save() { _stack.Push((_m, _clip, _hole)); return _stack.Count; }
	public int SaveCount => _stack.Count + 1;
	public void Restore() { if (_stack.Count > 0) (_m, _clip, _hole) = _stack.Pop(); }
	public void RestoreToCount(int count) { while (_stack.Count >= count && _stack.Count > 0) Restore(); }
	public void SaveLayer() => Save();
	public void SaveLayer(IColorFilter colorFilter) => Save();
	public void SaveLayerMask() => Save();
	public void SaveLayer(IEffectFilter filter) => Save();

	private Vector2 Dev(double x, double y) { var v = Vector3.Transform(new Vector3((float)x, (float)y, 0), _m); return new(v.X, v.Y); }
	private Rect Dev(in Rect r)
	{
		var a = Dev(r.Left, r.Top); var b = Dev(r.Right, r.Bottom);
		return new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
	}

	// ponytail: clips are axis-aligned rectangles and only intersect; rounded/path clips use their bounds.
	public void ClipRect(in Rect rect, ClipOperation operation = ClipOperation.Intersect)
	{
		if (operation != ClipOperation.Intersect) { _hole = Dev(rect); return; }
		var d = Dev(rect); d.Intersect(_clip); _clip = d;
	}
	public void ClipRoundRect(in RoundRectangle roundRect, ClipOperation operation = ClipOperation.Intersect) => ClipRect(roundRect.Rect, operation);
	public void ClipPath(IGeometry geometry, ClipOperation operation = ClipOperation.Intersect)
	{
		if (geometry.TryGetRoundRect() is { } rr) ClipRect(rr.Rect, operation); else Miss("ClipPath");
	}

	/// <summary>A cell belongs to a rectangle when its centre is inside it.</summary>
	private bool Visible(int col, int row)
		=> col >= 0 && row >= 0 && col < CellGrid.Cols && row < CellGrid.Rows && !_clip.IsEmpty
			&& _clip.Contains(new Point(col * W + W / 2, row * H + H / 2));

	private static Color Over(Color top, Color under)
	{
		if (top.A == 255) return top;
		var a = top.A / 255f;
		return Color.FromArgb(255, (byte)(top.R * a + under.R * (1 - a)), (byte)(top.G * a + under.G * (1 - a)), (byte)(top.B * a + under.B * (1 - a)));
	}

	private void Fill(in Rect rect, Color color, Func<Vector2, Color>? gradient = null)
	{
		if (color.A < 8 && gradient is null) return;
		var d = Dev(rect);
		var inverse = Matrix4x4.Identity;
		if (gradient is not null && !Matrix4x4.Invert(_m, out inverse)) gradient = null;
		// A faint ring around a box is its shadow: a terminal has no shadows, and a frame there would look like a border.
		if (_hole is { } hole) { if (color.A >= 64) Frame(d, hole, color, round: true); return; }
		if (d.Width < W / 2 && d.Height >= H / 2)
		{
			// A thin, tall bar is a text caret: show it as a block cursor on the cell it sits before.
			int cc = (int)Math.Floor((d.Left + 1) / W), cr = (int)Math.Floor((d.Top + d.Height / 2) / H);
			if (Visible(cc, cr)) { ref var k = ref CellGrid.At(cc, cr); k.Bg = Over(color, k.Bg); k.Fg = CellGrid.DefaultBg; }
			return;
		}
		int c0 = (int)Math.Ceiling((d.Left - W / 2) / W), c1 = (int)Math.Ceiling((d.Right - W / 2) / W);
		int r0 = (int)Math.Ceiling((d.Top - H / 2) / H), r1 = (int)Math.Ceiling((d.Bottom - H / 2) / H);
		if (d.Height < H / 4 && d.Width >= W)
		{
			// A hairline that covers no cell centre is a text decoration (or a separator). Low in the row it becomes
			// the underline attribute, mid-row strikethrough: both real terminal features, drawn by the terminal.
			var row = (int)Math.Floor(d.Top / H);
			var at = (d.Top + d.Height / 2 - row * H) / H;
			var bit = at >= 0.7 ? Cell.Underline : at is >= 0.35 and < 0.65 ? Cell.Strike : (byte)0;
			if (bit == 0) { Miss("ThinLine"); return; }
			for (var c = Math.Max(c0, 0); c < Math.Min(c1, CellGrid.Cols); c++)
			{
				if (!Visible(c, row)) continue;
				ref var cell = ref CellGrid.At(c, row);
				cell.Attr |= bit;
				if (cell.Ch == ' ') cell.Fg = Over(color, cell.Bg);
			}
			return;
		}
		for (var r = Math.Max(r0, 0); r < Math.Min(r1, CellGrid.Rows); r++)
			for (var c = Math.Max(c0, 0); c < Math.Min(c1, CellGrid.Cols); c++)
			{
				if (!Visible(c, r)) continue;
				if (gradient is not null)
				{
					var local = Vector3.Transform(new Vector3(c * W + W / 2, r * H + H / 2, 0), inverse);
					color = gradient(new Vector2(local.X, local.Y));
				}
				ref var cell = ref CellGrid.At(c, r);
				cell.Bg = Over(color, cell.Bg);
				if (color.A > 200) { cell.Ch = ' '; cell.Attr = 0; } else cell.Fg = Over(color, cell.Fg);
			}
	}

	private (int, int) _join = (-1, -1); private int _joinBase;

	private void Put(int col, int row, char ch, Color fg, byte attr = 0)
	{
		if (!Visible(col, row)) return;
		// Uno hands a joiner (the invisible character inside 👩‍💻, an accent, a skin tone) over as a run of its own,
		// and then the next emoji as another. Both are folded into the character before them, so the terminal gets
		// the whole sequence in one cell. The cells the layout kept for the second emoji stay empty.
		var joiner = Glyphs.IsJoiner(ch);
		if (joiner || _join == (col, row))
		{
			var at = joiner ? col - 1 - (col > 1 && CellGrid.At(col - 1, row).Ch == '\0' ? 1 : 0) : _joinBase;
			_join = (-1, -1);
			if (at >= 0 && CellGrid.At(at, row).Ch > ' ' && Glyphs.Join(CellGrid.At(at, row).Ch, ch) is not '\0' and var joined && (joiner || ch >= '\u2000'))
			{
				CellGrid.At(at, row).Ch = joined;
				if (Glyphs.EndsWithJoin(joined)) { _join = (col, row); _joinBase = at; }
				return;
			}
			if (joiner) return;
		}
		ref var cell = ref CellGrid.At(col, row);
		cell.Ch = ch; cell.Fg = Over(fg, cell.Bg);
		cell.Attr = (byte)(attr | cell.Attr & (Cell.Underline | Cell.Strike));   // a decoration may have been drawn first
		if (Glyphs.Width(ch) == 2 && Visible(col + 1, row)) CellGrid.At(col + 1, row) = cell with { Ch = '\0' };
	}

	public void Clear(Color color) => CellGrid.Clear(color);
	public void DrawRect(in Rect rect, Color color) => Fill(rect, color);
	public void DrawRect(in Rect rect, IShader shader) => Fill(rect, (shader as ConsoleBackend.Inert)?.Color ?? default, (shader as ConsoleBackend.Inert)?.At);
	public void DrawRoundedRect(in RoundRectangle roundRect, Color color) => Fill(roundRect.Rect, color);

	/// <summary>A border at least half a cell thick becomes a box-drawing frame on the outer ring of cells.</summary>
	public void DrawRoundedRectBorder(in RoundRectangle outer, in RoundRectangle inner, Color color)
	{
		Frame(Dev(outer.Rect), Dev(inner.Rect), color, outer.TopLeft.X > 0);
	}

	private void Frame(Rect o, Rect i, Color color, bool round)
	{
		if (color.A < 8) return;
		int c0 = (int)Math.Round(o.Left / W), c1 = (int)Math.Round(o.Right / W) - 1;
		int r0 = (int)Math.Round(o.Top / H), r1 = (int)Math.Round(o.Bottom / H) - 1;
		// A hairline border has no cells of its own. Around a box of three rows or more it still gets a frame,
		// drawn over the outermost cells (the box's padding); on anything smaller it would cover the content.
		var thin = i.Left - o.Left < W / 2 || i.Top - o.Top < H / 2;
		if (thin && (r1 - r0 < 2 || c1 - c0 < 2)) { Miss("ThinBorder"); return; }
		if (c1 <= c0 || r1 <= r0) return;
		for (var c = c0 + 1; c < c1; c++) { Put(c, r0, '─', color); Put(c, r1, '─', color); }
		for (var r = r0 + 1; r < r1; r++) { Put(c0, r, '│', color); Put(c1, r, '│', color); }
		Put(c0, r0, round ? '╭' : '┌', color); Put(c1, r0, round ? '╮' : '┐', color);
		Put(c0, r1, round ? '╰' : '└', color); Put(c1, r1, round ? '╯' : '┘', color);
	}

	private int _textRow = -1, _textCol; private float _textX;

	/// <summary>
	/// The row a text line goes in. The text and the clip of a one-line box are rounded to rows separately, so a box that
	/// lies between two rows could clip its own text away: there the text takes the row the box shows.
	/// </summary>
	// ponytail: only for clips under two rows; in a taller one the moved line could land on its neighbour.
	private static int TextRow(float baseline, in Rect clip)
	{
		var row = (int)Math.Floor((baseline - 6) / H);
		double middle = row * H + H / 2, real = baseline - 4;
		if (clip.IsEmpty || clip.Height >= 2 * H || real < clip.Top || real >= clip.Bottom) return row;
		return middle < clip.Top ? row + 1 : middle >= clip.Bottom ? row - 1 : row;
	}

	/// <summary>A one-line box of 22 units shows its line wherever it lies; a line scrolled out of it stays out.</summary>
	internal static void CheckRows()
	{
		for (var top = 0; top < 64; top++)
		{
			var clip = new Rect(0, top, 100, 22);
			var row = TextRow(top + 3 + 12, clip);
			if (row * H + H / 2 < clip.Top || row * H + H / 2 >= clip.Bottom) throw new InvalidOperationException($"A box at {top} hides its text.");
			if (TextRow(top + 60, clip) != (int)Math.Floor((top + 60 - 6) / (double)H)) throw new InvalidOperationException($"A box at {top} pulls in a line from outside.");
		}
	}

	private void PutChar(Vector2 baselineOrigin, char ch, Color color, byte attr = 0)
	{
		var p = Dev(baselineOrigin.X, baselineOrigin.Y);
		// The baseline sits 12px below the cell top; +-6px of tolerance absorbs sub-cell layout offsets.
		int col = (int)Math.Floor((p.X + W / 2) / W), row = TextRow(p.Y, _clip);
		// Letter spacing (CharacterSpacing, which Material styles set) moves each character a fraction of a cell.
		// Rounding each one alone opens a gap inside a word, so a character that follows the last one closely
		// goes into the next cell whatever the fraction.
		// Spaces are not drawn, so up to three of them may lie between: whole cells are counted, the fraction dropped.
		var gap = p.X - _textX;
		if (row == _textRow && gap > -W * 0.75f && gap < W * 3.75f) col = _textCol + (int)Math.Floor((gap + W * 0.25f) / W);
		var wide = Glyphs.Width(ch);
		(_textRow, _textCol, _textX) = (row, col + wide, p.X + wide * W);
		Put(col, row, ch, color, attr);
	}

	public void DrawGlyphRun(IFont font, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, Color color)
	{
		if (color.A < 8) return;
		for (var i = 0; i < glyphs.Length; i++)
			if ((font as ConsoleFont)?.Icon(glyphs[i]) is { } icon) DrawPath(icon, color, new(positions[i].X, baselineY + positions[i].Y));
			else if (glyphs[i] > ' ') PutChar(new(positions[i].X, baselineY + positions[i].Y), (char)glyphs[i], color);
	}

	public void DrawPath(IGeometry geometry, Color color, Vector2 offset)
	{
		if (geometry is CharGeometry g) { if (color.A >= 8) PutChar(offset, g.Ch, color, g.Attr); }
		else if (geometry is IconGeometry icon)
		{
			// Like a character, an icon from a font goes into whole cells: the layout's baseline may sit a few units off the grid.
			var p = Dev(offset.X, offset.Y);
			int col = (int)Math.Floor((p.X + W / 2) / W), row = (int)Math.Floor((p.Y - 6 - (icon.Rows - 1) * H) / H);
			Save(); _m = Matrix4x4.CreateTranslation(col * W, row * H + icon.Rows * H - 4, 0); FillShape(geometry, color); Restore();
		}
		else { Save(); Translate(offset.X, offset.Y); DrawPath(geometry, color); Restore(); }
	}

	public void DrawPaths(ReadOnlySpan<PathInstance> instances, Color color)
	{
		foreach (var i in instances) DrawPath(i.Geometry, color, i.Offset);
	}

	public void StrokeGlyphRun(IFont font, ReadOnlySpan<ushort> glyphs, ReadOnlySpan<Vector2> positions, float baselineY, Color color, float strokeWidth)
		=> DrawGlyphRun(font, glyphs, positions, baselineY, color);

	public void DrawLine(Vector2 p0, Vector2 p1, Color color, float strokeWidth)
	{
		var a = Dev(p0.X, p0.Y); var b = Dev(p1.X, p1.Y);
		if (Math.Abs(a.Y - b.Y) < 1)
			for (var c = (int)Math.Floor(Math.Min(a.X, b.X) / W); c < (int)Math.Ceiling(Math.Max(a.X, b.X) / W); c++) Put(c, (int)Math.Floor(a.Y / H), '─', color);
		else if (Math.Abs(a.X - b.X) < 1)
			for (var r = (int)Math.Floor(Math.Min(a.Y, b.Y) / H); r < (int)Math.Ceiling(Math.Max(a.Y, b.Y) / H); r++) Put((int)Math.Floor(a.X / W), r, '│', color);
		else Miss("DrawLine.Diagonal");
	}

	public void DrawPath(IGeometry geometry, Color color)
	{
		if (geometry is CharGeometry g) PutChar(default, g.Ch, color, g.Attr);
		else if (geometry.TryGetRoundRect() is { } rr) Fill(rr.Rect, color); else FillShape(geometry, color);
	}

	/// <summary>Any other shape (a Rectangle, an Ellipse, a Path): a cell is filled when its centre is inside the shape.</summary>
	private void FillShape(IGeometry geometry, Color color)
	{
		if (color.A < 8 || geometry.IsEmpty || !Matrix4x4.Invert(_m, out var inverse)) return;
		var d = Dev(geometry.Bounds);
		if (d.Width <= 6 * W && d.Height <= 3 * H) { FillSmallShape(geometry, color, d, inverse); return; }
		for (var r = Math.Max(0, (int)Math.Floor(d.Top / H)); r < Math.Min(CellGrid.Rows, (int)Math.Ceiling(d.Bottom / H)); r++)
			for (var c = Math.Max(0, (int)Math.Floor(d.Left / W)); c < Math.Min(CellGrid.Cols, (int)Math.Ceiling(d.Right / W)); c++)
			{
				var local = Vector3.Transform(new Vector3(c * W + W / 2, r * H + H / 2, 0), inverse);
				if (!Visible(c, r) || !geometry.FillContains(new Vector2(local.X, local.Y))) continue;
				ref var cell = ref CellGrid.At(c, r);
				cell.Bg = Over(color, cell.Bg);
				if (color.A > 200) cell.Ch = ' '; else cell.Fg = Over(color, cell.Fg);
			}
	}

	/// <summary>
	/// An icon is a few cells at most, and one sample for each cell turns it into a blot. Braille characters have
	/// 2 by 4 dots in a cell, so a small shape is drawn with those: eight samples for each cell.
	/// </summary>
	private void FillSmallShape(IGeometry geometry, Color color, Rect d, Matrix4x4 inverse)
	{
		ReadOnlySpan<int> bit = [0x01, 0x08, 0x02, 0x10, 0x04, 0x20, 0x40, 0x80];   // dots left to right, top to bottom
		for (var r = Math.Max(0, (int)Math.Floor(d.Top / H)); r < Math.Min(CellGrid.Rows, (int)Math.Ceiling(d.Bottom / H)); r++)
			for (var c = Math.Max(0, (int)Math.Floor(d.Left / W)); c < Math.Min(CellGrid.Cols, (int)Math.Ceiling(d.Right / W)); c++)
			{
				if (!Visible(c, r)) continue;
				var dots = 0;
				for (var i = 0; i < 8; i++)
				{
					// Icons are drawn with thin lines; four samples for each dot so that a line between two samples still counts.
					for (var k = 0; k < 4 && (dots & bit[i]) == 0; k++)
					{
						var local = Vector3.Transform(new Vector3(c * W + W * (0.125f + 0.5f * (i % 2) + 0.25f * (k % 2)), r * H + H * (0.0625f + 0.25f * (i / 2) + 0.125f * (k / 2)), 0), inverse);
						if (geometry.FillContains(new Vector2(local.X, local.Y))) dots |= bit[i];
					}
				}
				if (dots == 0) continue;
				ref var cell = ref CellGrid.At(c, r);
				if (cell.Ch is >= '\u2800' and <= '\u28FF') dots |= cell.Ch - 0x2800;   // another part of the same icon
				cell.Ch = (char)(0x2800 | dots); cell.Fg = Over(color, cell.Bg); cell.Attr = 0;
				// ponytail: dots are thin, so an icon close to its background in brightness (dark on a dark bar) cannot
				// be seen at all. It takes the opposite brightness instead of the colour the app asked for.
				if (Math.Abs(Luma(cell.Fg) - Luma(cell.Bg)) < 60) cell.Fg = Luma(cell.Bg) < 128 ? Color.FromArgb(255, 230, 230, 235) : Color.FromArgb(255, 40, 40, 46);
			}
	}

	private static int Luma(Color c) => (c.R * 3 + c.G * 6 + c.B) / 10;

	public void StrokePath(IGeometry geometry, Color color, float strokeWidth, StrokeJoin join = StrokeJoin.Miter) => Miss("StrokePath");
	public void DrawShadow(IGeometry silhouette, Color color, float sigmaX, float sigmaY, bool additive) { }
	public void DrawImage(ITexture texture, float x, float y, float opacity = 1f) => Blit(texture, x, y);
	public void DrawImage(ITexture texture, float x, float y, IColorFilter colorFilter) => Blit(texture, x, y);

	/// <summary>
	/// Images become half blocks: each cell shows '▀' with the picture's upper sample as foreground and the lower
	/// one as background, so a cell carries two stacked pixels. Sampling goes through the inverse transform, which
	/// handles whatever stretch the Image element applied.
	/// </summary>
	private void Blit(ITexture texture, float x, float y)
	{
		if (texture is not ConsoleBackend.Inert { Pixels: { } px } tex || !Matrix4x4.Invert(_m, out var inv)) { Miss("DrawImage.NoPixels"); return; }
		var d = Dev(new Rect(x, y, tex.PixelWidth, tex.PixelHeight));

		Color? Sample(float dx, float dy)
		{
			var p = Vector3.Transform(new Vector3(dx, dy, 0), inv);
			int tx = (int)Math.Floor(p.X - x), ty = (int)Math.Floor(p.Y - y);
			if (tx < 0 || ty < 0 || tx >= tex.PixelWidth || ty >= tex.PixelHeight) return null;
			var i = (ty * tex.PixelWidth + tx) * 4;
			return px[i + 3] < 8 ? null : Color.FromArgb(px[i + 3], px[i + 2], px[i + 1], px[i]);   // still premultiplied
		}

		for (var r = Math.Max(0, (int)Math.Floor(d.Top / H)); r < Math.Min(CellGrid.Rows, (int)Math.Ceiling(d.Bottom / H)); r++)
			for (var c = Math.Max(0, (int)Math.Floor(d.Left / W)); c < Math.Min(CellGrid.Cols, (int)Math.Ceiling(d.Right / W)); c++)
			{
				if (!Visible(c, r)) continue;
				Color? top = Sample(c * W + W / 2, r * H + H / 4), bottom = Sample(c * W + W / 2, r * H + 3 * H / 4);
				if (top is null && bottom is null) continue;
				ref var cell = ref CellGrid.At(c, r);
				// A half-transparent pixel (a chart's faint track) is mixed with what is behind it, not shown as near black.
				Color Mix(Color? s, Color under) => s is not { } v ? under : Color.FromArgb(255, (byte)Math.Min(255, v.R + under.R * (255 - v.A) / 255), (byte)Math.Min(255, v.G + under.G * (255 - v.A) / 255), (byte)Math.Min(255, v.B + under.B * (255 - v.A) / 255));
				var under = cell.Bg;
				cell.Ch = '▀'; cell.Fg = Mix(top, under); cell.Bg = Mix(bottom, under);
			}
	}
	public void DrawImageTiled(ITexture texture, in Rect destination, EdgeExtend extendX, EdgeExtend extendY, float opacity = 1f) => Miss("DrawImageTiled");
	public void DrawImageNineSlice(ITexture texture, in Rect centerSlice, in Rect destination, bool centerHollow) => Miss("DrawImageNineSlice");
	public void DrawEffectBackdrop(IEffectFilter filter, float opacity) { if (filter is ConsoleBackend.Inert { Color.A: > 0 } tint && opacity > 0.5f) Fill(tint.Bounds, tint.Color); }
	public void Dispose() { }
}
