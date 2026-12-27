namespace Unico.Agent;

/// <summary>
/// A procedural, animated night sky in the manner of Van Gogh's "The Starry Night": swirling sky, haloed
/// stars, crescent moon, cypress, hills and a village. Pure maths into a BGRA buffer; nothing here knows
/// about terminals. The app shows it with an ordinary Image + WriteableBitmap.
/// </summary>
public static class Painting
{
	private static readonly (double x, double y, double r)[] Stars =
		[(0.30, 0.13, 0.035), (0.44, 0.07, 0.022), (0.52, 0.30, 0.028), (0.24, 0.36, 0.022), (0.66, 0.10, 0.030), (0.72, 0.36, 0.020), (0.36, 0.52, 0.018), (0.58, 0.52, 0.016)];
	private static readonly (double x, double w, double h)[] Houses =
		[(0.40, 0.045, 0.045), (0.47, 0.035, 0.035), (0.53, 0.05, 0.05), (0.66, 0.04, 0.04), (0.73, 0.05, 0.035), (0.81, 0.04, 0.05), (0.88, 0.05, 0.04)];

	private static double Hash(int x, int y) { var n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0; }
	private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

	private static (double r, double g, double b) Lerp((double r, double g, double b) a, (double r, double g, double b) c, double t)
		=> (a.r + (c.r - a.r) * t, a.g + (c.g - a.g) * t, a.b + (c.b - a.b) * t);

	private static (double, double, double) SkyPalette(double v)
	{
		(double, double, double)[] stops = [(8, 14, 48), (18, 40, 110), (36, 84, 170), (96, 150, 215), (190, 215, 205)];
		var s = Clamp(v) * (stops.Length - 1); var i = Math.Min((int)s, stops.Length - 2);
		return Lerp(stops[i], stops[i + 1], s - i);
	}

	/// <summary>A rotating spiral centred on (cx, cy), fading with distance.</summary>
	private static double Swirl(double x, double y, double cx, double cy, double t, double arms, double reach)
	{
		double dx = x - cx, dy = y - cy, r = Math.Sqrt(dx * dx + dy * dy);
		return Math.Sin(Math.Atan2(dy, dx) * arms + Math.Log(r + 0.02) * 7 - t * 1.6) * Math.Exp(-r / reach);
	}

	/// <param name="t">Seconds since the painting started; the first ~3 s it is "painted in" stroke by stroke.</param>
	public static void Render(byte[] bgra, int w, int h, double t)
	{
		var aspect = (double)w / h;
		for (var py = 0; py < h; py++)
			for (var px = 0; px < w; px++)
			{
				// u runs 0..1 across; x is u in height units so circles stay round.
				double u = (px + 0.5) / w, v = (py + 0.5) / h, x = u * aspect;

				// Sky: long wavy strokes drifting right, plus two big spirals and a small one.
				var flow = 0.45 * Math.Sin(u * 10 + 1.6 * Math.Sin(v * 8 + t * 0.5) - t * 0.9)
					+ 0.25 * Math.Sin(v * 22 + u * 6 + Math.Sin(u * 5 - t * 0.4) * 2)
					+ 0.9 * Swirl(x, v, 0.46 * aspect, 0.40, t, 2, 0.16)
					+ 0.7 * Swirl(x, v, 0.61 * aspect, 0.47, -t, 2, 0.10)
					+ 0.5 * Swirl(x, v, 0.20 * aspect, 0.22, t * 0.7, 3, 0.08);
				var c = SkyPalette(0.42 + 0.3 * flow + 0.12 * (1 - v));

				// Stars: a white core, a yellow halo and rings that ripple outwards.
				foreach (var s in Stars)
				{
					double dx = x - s.x * aspect, dy = v - s.y, d = Math.Sqrt(dx * dx + dy * dy);
					var glow = Math.Exp(-d * d / (s.r * s.r * 2.2)) * (0.75 + 0.25 * Math.Sin(t * 3 + s.x * 40));
					var rings = Math.Exp(-d / (s.r * 2.5)) * (0.5 + 0.5 * Math.Sin(d * 170 - t * 5)) * 0.45;
					c = Lerp(c, (255, 225, 110), Clamp(glow + rings));
					c = Lerp(c, (255, 252, 235), Clamp(glow * glow * 1.4 - 0.25));
				}

				// Moon: an orange crescent inside a wide halo.
				{
					double mx = x - 0.87 * aspect, my = v - 0.16, d = Math.Sqrt(mx * mx + my * my);
					c = Lerp(c, (250, 215, 95), Clamp(Math.Exp(-d / 0.09) * (0.75 + 0.25 * Math.Sin(d * 110 - t * 3))));
					var cut = Math.Sqrt((mx + 0.028) * (mx + 0.028) + (my + 0.012) * (my + 0.012));
					if (d < 0.062 && cut > 0.055) c = (255, 170, 40);
				}

				// Hills, with strokes that follow the ridge line.
				var ridge = 0.72 + 0.05 * Math.Sin(u * 6 + 1) + 0.02 * Math.Sin(u * 19) - 0.06 * Clamp(1 - u * 2.5);
				if (v > ridge)
				{
					var stroke = 0.5 + 0.5 * Math.Sin((v - ridge) * 70 + u * 24 + Math.Sin(u * 9 + t * 0.3));
					c = Lerp((14, 30, 70), (40, 80, 120), stroke * 0.7 * Clamp(1.2 - (v - ridge) * 5));
				}

				// Village: dark houses with a few windows that flicker, and a church spire.
				foreach (var hs in Houses)
				{
					var baseY = ridge + 0.07;
					if (u >= hs.x && u < hs.x + hs.w && v > baseY - hs.h && v <= baseY + 0.03)
					{
						c = (9, 13, 30);
						int wx = (int)((u - hs.x) / hs.w * 3), wy = (int)((baseY - v) / hs.h * 3);
						if (wx == 1 && wy == 1 && Hash((int)(hs.x * 100), (int)(t * 0.7 + hs.x * 9)) > 0.3) c = (255, 200, 70);
					}
				}
				if (Math.Abs(u - 0.615) < 0.006 && v > ridge - 0.10 && v < ridge + 0.09) c = (9, 13, 30);

				// Cypress: a dark flame on the left that wavers.
				{
					var k = (v - 0.10) / 0.90;
					if (k > 0)
					{
						var centre = 0.135 + 0.012 * Math.Sin(v * 13 - t * 2.2);
						var half = 0.060 * Math.Pow(k, 0.65) * (1 + 0.22 * Math.Sin(v * 30 - t * 3.5));
						var dxn = Math.Abs(u - centre) / half;
						if (dxn < 1)
						{
							var streak = 0.5 + 0.5 * Math.Sin(v * 60 - u * 80 - t * 3);
							c = Lerp((6, 16, 14), (22, 62, 40), streak * (1 - dxn) * 0.9);
						}
					}
				}

				// Painted in: each small patch appears once the brush "reaches" it, sweeping left to right.
				var reveal = t / 3.0 * 1.6 - u * 0.6 - Hash(px / 3, py / 2) * 0.6;
				if (reveal < 0) c = (16, 16, 22);
				else if (reveal < 0.08) c = Lerp(c, (245, 240, 220), 0.6);

				var i = (py * w + px) * 4;
				bgra[i] = (byte)Math.Clamp(c.Item3, 0, 255);
				bgra[i + 1] = (byte)Math.Clamp(c.Item2, 0, 255);
				bgra[i + 2] = (byte)Math.Clamp(c.Item1, 0, 255);
				bgra[i + 3] = 255;
			}
	}
}
