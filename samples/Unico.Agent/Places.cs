namespace Unico.Agent;

/// <summary>
/// Four animated paintings of El Salvador. Each scene is built back to front like an oil painting: a sky of
/// drifting, swirling colour, hazy far hills, the subject, water or cloud, then a dark foreground. Everything is
/// soft gradients, glow and reflection, which is what half-block cells show best. Pure maths into a BGRA
/// buffer; nothing here knows about terminals.
/// </summary>
public static class Places
{
	public static readonly (string Name, string Where)[] Scenes =
	[
		("IZALCO", "Volcán de Izalco, the Lighthouse of the Pacific · Sonsonate"),
		("COATEPEQUE", "Lago de Coatepeque and Isla Teopán · Santa Ana"),
		("SUCHITOTO", "Iglesia Santa Lucía at blue hour · Cuscatlán"),
		("EL TUNCO", "Sunset behind the rock at Playa El Tunco · La Libertad"),
	];
	public const double SceneSeconds = 9;
	public static int SceneAt(double t) => (int)(t / SceneSeconds) % Scenes.Length;

	// ---- a small painter's toolkit ----

	private readonly record struct V(double R, double G, double B)
	{
		public static implicit operator V((double r, double g, double b) c) => new(c.r, c.g, c.b);
		public static V operator *(V a, double k) => new(a.R * k, a.G * k, a.B * k);
		public static V operator +(V a, V b) => new(a.R + b.R, a.G + b.G, a.B + b.B);
	}

	private static double Sq(double v) => v * v;
	private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
	private static double Smooth(double a, double b, double x) { var k = Clamp((x - a) / (b - a)); return k * k * (3 - 2 * k); }
	private static V Mix(V a, V b, double k) { k = Clamp(k); return new(a.R + (b.R - a.R) * k, a.G + (b.G - a.G) * k, a.B + (b.B - a.B) * k); }
	private static V Ramp(double k, params V[] stops)
	{
		var s = Clamp(k) * (stops.Length - 1); var i = Math.Min((int)s, stops.Length - 2);
		return Mix(stops[i], stops[i + 1], s - i);
	}

	private static double Hash(int x, int y) { var n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0; }

	/// <summary>Smooth value noise, 0..1.</summary>
	private static double Noise(double x, double y)
	{
		int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
		double fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
		double a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
		return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
	}

	/// <summary>Three layers of noise: clouds, rock, foliage.</summary>
	private static double Fbm(double x, double y) => (Noise(x, y) * 4 + Noise(x * 2.1 + 9, y * 2.1 + 5) * 2 + Noise(x * 4.3 + 3, y * 4.3 + 7)) / 7;

	/// <summary>Long curling strokes, the way the night-sky painting moves: noise bent by a slow sine drift.</summary>
	private static double Strokes(double x, double y, double t)
		=> Fbm(x * 1.6 + 0.5 * Math.Sin(y * 4.2 + t * 0.25) + t * 0.05, y * 4.6 + 0.35 * Math.Sin(x * 2.6 - t * 0.2));

	private static V Stars(V c, double x, double y, double t, double asp, double maxY, int count, int seed)
	{
		for (var i = 0; i < count; i++)
		{
			double sx = Hash(i, seed) * asp, sy = Hash(i, seed + 1) * maxY, big = Hash(i, seed + 2);
			var r = 0.004 + 0.012 * big * big;
			var glow = Math.Exp(-(Sq(x - sx) + Sq(y - sy)) / (r * r)) * (0.6 + 0.4 * Math.Sin(t * (2 + 3 * big) + i));
			c = Mix(c, (255, 244, 205), glow * Smooth(maxY, maxY * 0.6, sy));
		}
		return c;
	}

	// ---- Izalco: the black cone glowing at night above a sea of cloud ----

	private static V Izalco(double x, double y, double t, double asp)
	{
		double cx = asp * 0.57, top = 0.27;

		var c = Ramp(y / 0.80 + (Strokes(x, y, t) - 0.5) * 0.45, (8, 8, 34), (26, 20, 78), (78, 38, 112), (176, 70, 92), (246, 138, 72), (255, 200, 120));
		c = Stars(c, x, y, t, asp, 0.52, 46, 11);

		// Far away, the long shoulder of the Santa Ana volcano, blue with distance.
		var far = 0.63 - 0.17 * Math.Exp(-Sq((x - asp * 0.17) / 0.50)) + 0.012 * Noise(x * 9, 2);
		c = Mix(c, Mix((70, 50, 104), (40, 32, 78), (y - far) * 5), Smooth(far - 0.006, far + 0.006, y));

		// The plume: lit orange from below, cooling to violet as it leans away on the wind.
		var up = top - y;
		if (up > -0.03)
		{
			var px = cx + up * 0.60 + 0.03 * Math.Sin(up * 13 - t * 0.9);
			var body = Clamp(1 - Math.Abs(x - px) / (0.03 + up * 0.46)) * Clamp(Fbm(x * 6.5 - t * 0.28, y * 6.5 + t * 0.60) * 2.2 - 0.55) * Clamp(1.25 - up * 2.4);
			c = Mix(c, Ramp(up * 4.5, (255, 170, 80), (214, 110, 96), (120, 96, 150), (70, 62, 120)), body * 0.95);
		}

		// The cone itself: bare black scoria, faintly ribbed, warmed by the fire at its mouth.
		var d = Math.Abs(x - cx);
		var edge = top + Math.Max(0, d - 0.028) * 0.98 - 0.20 * Sq(Math.Min(d, 1.4)) + 0.006 * Noise(x * 34, 4);
		var cone = Smooth(edge - 0.006, edge + 0.006, y);
		if (cone > 0)
		{
			var rib = Fbm(Math.Atan2(y - top + 0.06, x - cx) * 15, (y - top) * 2.5);
			var rock = Mix((14, 11, 20), (54, 40, 54), rib * 0.85);
			var summit = Math.Sqrt(Sq(x - cx) + Sq(y - top));
			rock = Mix(rock, (214, 86, 34), Math.Exp(-summit / 0.14) * 0.70 * (0.86 + 0.14 * Math.Sin(t * 5)));
			foreach (var (lean, phase, length) in new[] { (-0.42, 0.0, 0.30), (0.16, 2.0, 0.40), (0.62, 4.0, 0.24) })   // lava running down
			{
				var down = y - top;
				if (down < 0 || down > length) continue;
				var heat = Math.Exp(-Math.Abs(x - (cx + lean * down + 0.016 * Math.Sin(y * 27 + phase))) / 0.011)
					* (0.62 + 0.38 * Math.Sin(y * 44 - t * 5 + phase)) * (1 - 0.75 * down / length);
				rock = Mix(rock, Ramp(heat, (110, 26, 10), (250, 110, 22), (255, 236, 160)), heat * 1.35);
			}
			c = Mix(c, rock, cone);
		}
		c = Mix(c, (255, 222, 140), Math.Exp(-Math.Sqrt(Sq(x - cx) + Sq((y - top) * 1.5)) / 0.045) * (0.82 + 0.18 * Math.Sin(t * 6.5)));

		// The view from Cerro Verde: a slow sea of cloud below, catching the last light.
		var sea = 0.79 - 0.06 * Fbm(x * 2.2 + t * 0.05, 7);
		c = Mix(c, Ramp(Fbm(x * 3.6 + t * 0.07, y * 11) + (y - sea) * 0.6, (58, 48, 112), (126, 92, 150), (226, 150, 150), (255, 206, 170)), Smooth(sea, sea + 0.07, y));

		// Foreground: the dark, wooded rim we are standing on.
		var rim = 0.95 - 0.06 * Fbm(x * 16, 2) - 0.14 * Sq(Clamp(1 - x / 0.42)) - 0.16 * Sq(Clamp((x - asp + 0.46) / 0.46));
		return Mix(c, (7, 8, 16), Smooth(rim - 0.005, rim + 0.005, y));
	}

	// ---- Coatepeque: looking down into the caldera from the rim road ----

	private static V Coatepeque(double x, double y, double t, double asp)
	{
		// The lake is a wide oval seen from above; everything else is arranged around it.
		double cx = asp * 0.46, cy = 0.68, rx = asp * 0.66, ry = 0.20, sunX = asp * 0.60;
		var oval = Sq((x - cx) / rx) + Sq((y - cy) / ry);   // < 1 inside the lake

		// Late-afternoon sky: deep blue overhead, warm at the horizon, towering cumulus lit from the side.
		var c = Ramp(y / 0.42, (24, 86, 180), (58, 132, 214), (140, 190, 232), (246, 226, 196));
		var puff = Fbm(x * 2.4 - t * 0.03, y * 5.5) + 0.25 * Fbm(x * 9 - t * 0.05, y * 14);
		var cloud = Smooth(0.66, 0.80, puff + 0.22 * Math.Exp(-Sq((y - 0.24) / 0.10)));
		c = Mix(c, Mix((255, 250, 240), (226, 190, 190), Smooth(0.60, 1.0, puff + (y - 0.16) * 1.6)), cloud);
		c = Mix(c, (255, 244, 206), Math.Exp(-Math.Sqrt(Sq(x - sunX) + Sq(y - 0.07)) / 0.16) * 0.8);

		// Beyond the far rim, the three volcanoes: broad Santa Ana, round Cerro Verde, and the dark point of Izalco.
		var santaAna = 0.40 - Math.Min(0.205, 0.50 * (0.48 - Math.Abs(x - asp * 0.60))) + 0.006 * Noise(x * 20, 1);
		var cerroVerde = 0.40 - 0.13 * Math.Exp(-Sq((x - asp * 0.83) / 0.13));
		var izalco = 0.40 - Math.Max(0, 0.10 - 0.95 * Math.Abs(x - asp * 0.955));
		c = Mix(c, Mix((104, 124, 176), (150, 168, 200), (y - santaAna) * 4.5), Smooth(santaAna - 0.005, santaAna + 0.005, y));
		c = Mix(c, Mix((70, 110, 120), (112, 150, 150), (y - cerroVerde) * 5), Smooth(cerroVerde - 0.005, cerroVerde + 0.005, y));
		c = Mix(c, (66, 62, 84), Smooth(izalco - 0.004, izalco + 0.004, y));

		// The caldera wall: a steep green ring, sunlit crests, shadowed ravines running down to the water.
		var crest = 0.375 - 0.035 * Fbm(x * 3.0, 3) + 0.05 * Sq((x - cx) / rx);
		if (y > crest - 0.006)
		{
			var ravine = Fbm(x * 22, y * 3.5);
			var wall = Ramp(ravine * 1.15 + (y - crest) * 1.4, (166, 196, 96), (88, 150, 72), (34, 100, 66), (18, 70, 62));
			c = Mix(c, wall, Smooth(crest - 0.006, crest + 0.004, y));
		}

		// The near slopes we look down over, darker and closer, falling away to the shore.
		if (y > cy && oval > 1)
			c = Mix((30, 96, 58), (12, 54, 40), Fbm(x * 12, y * 12) * 0.9 + (y - cy) * 1.2);

		if (oval < 1)
		{
			// Water: turquoise shallows around the edge, cobalt in the deep middle, and the sky laid over it.
			var edge = 1 - oval;   // 0 at the shore, 1 at the centre
			var ripple = Noise(x * 5 + t * 0.25, y * 70 - t * 0.9);
			var water = Ramp(Math.Pow(edge, 0.55) + 0.10 * (ripple - 0.5), (96, 214, 200), (40, 170, 204), (22, 112, 196), (14, 70, 164), (10, 52, 138));
			water = Mix(water, (150, 200, 232), Smooth(cy - ry * 0.35, cy - ry, y) * 0.35);   // far water pales into haze
			var shadow = Smooth(0.56, 0.70, Fbm(x * 2.0 - t * 0.04, y * 4.5 + 9));               // cloud shadows drifting across
			water = Mix(water, (10, 56, 120), shadow * 0.35);
			water = Mix(water, (24, 84, 78), Smooth(0.055, 0.0, y - (cy - ry * Math.Sqrt(Math.Max(0, 1 - Sq((x - cx) / rx))))) * 0.6);   // the wall, mirrored
			var path = Math.Exp(-Sq((x - sunX) / (0.05 + (y - (cy - ry)) * 0.42)));
			water = Mix(water, (255, 250, 222), path * Smooth(0.50, 0.82, Noise(x * 38, y * 110 - t * 2.6)) * 0.95);
			c = water;

			// Isla Teopán: a wooded island near the south-western shore, lit on its crown, with its reflection.
			double ix = asp * 0.25, iy = cy + 0.03;
			var island = Sq((x - ix) / 0.19) + Sq((y - iy) / 0.022);
			var hill = iy - 0.060 * Math.Exp(-Sq((x - ix + 0.03) / 0.085)) - 0.028 * Math.Exp(-Sq((x - ix - 0.10) / 0.05)) - 0.010 * Math.Exp(-Sq((x - ix) / 0.15));
			if ((y > hill && y < iy) || island < 1) c = Ramp(Fbm(x * 26, y * 34) * 0.6 + (y - hill) * 9, (170, 200, 96), (62, 134, 66), (18, 74, 54));
			else if (y >= iy && Sq((x - ix) / 0.17) + Sq((y - iy - 0.035) / 0.050) < 1) c = Mix(c, (14, 66, 78), 0.55);

			// A white sail far below, trailing a wake.
			double bx = asp * ((t * 0.02 + 0.62) % 0.6 + 0.2), by = cy + 0.10;
			c = Mix(c, (236, 248, 250), Smooth(0.007, 0.0, Math.Abs(y - by - 0.004)) * Smooth(0.0, 0.03, bx - x) * Smooth(0.22, 0.0, bx - x) * 0.7);
			if (x > bx - 0.004 && x < bx + 0.030 * (1 - (by - y) / 0.055) && y < by && y > by - 0.055) c = (255, 255, 250);

			// Lakeside houses along the near shore: white walls, tiled roofs.
			if (y > cy && oval > 0.93 && Hash((int)(x * 34), 3) > 0.62) c = Hash((int)(x * 34), 4) > 0.5 ? (250, 244, 232) : (206, 96, 62);
		}

		// Foreground: the dark, leafy edge of the rim, with bougainvillea catching the sun.
		var leaves = 0.90 - 0.06 * Fbm(x * 9, 4) - 0.16 * Sq(Clamp(1 - x / 0.50)) - 0.30 * Sq(Clamp((x - asp + 0.60) / 0.60)) + 0.012 * Math.Sin(x * 60 + t * 1.4);
		if (y > leaves)
		{
			c = Mix((8, 34, 26), (22, 70, 40), Fbm(x * 30, y * 30));
			var flower = Fbm(x * 16 + 0.01 * Math.Sin(t * 1.5 + x * 30), y * 16 + 3);
			if (flower > 0.64 && y < leaves + 0.09) c = Ramp(Noise(x * 70, y * 70), (190, 30, 110), (236, 60, 140), (255, 150, 190));
		}
		return c;
	}

	// ---- Suchitoto: Santa Lucía church at blue hour ----

	private static V Suchitoto(double x, double y, double t, double asp)
	{
		double cx = asp * 0.5, ground = 0.84;

		var c = Ramp(y / 0.74 + (Strokes(x, y, t) - 0.5) * 0.50, (6, 10, 44), (14, 30, 96), (30, 64, 150), (70, 110, 190), (214, 150, 120));
		c = Stars(c, x, y, t, asp, 0.56, 54, 31);
		{   // a crescent moon with a wide halo
			double mx = x - asp * 0.83, my = y - 0.15, dm = Math.Sqrt(mx * mx + my * my);
			c = Mix(c, (236, 226, 170), Math.Exp(-dm / 0.085) * 0.8);
			if (dm < 0.050 && Math.Sqrt(Sq(mx + 0.022) + Sq(my + 0.010)) > 0.046) c = (255, 244, 196);
		}

		// Hills, and Lake Suchitlán holding the last light.
		var hills = 0.62 - 0.06 * Fbm(x * 2.6, 9) - 0.05 * Math.Exp(-Sq((x - asp * 0.12) / 0.3));
		c = Mix(c, (20, 30, 66), Smooth(hills - 0.005, hills + 0.005, y));
		if (y > 0.69 && y < 0.74) c = Mix((112, 132, 196), (228, 166, 140), Noise(x * 5, y * 90 + t) * 0.7);

		// Low colonial houses either side: tiled roofs, lit windows and doorways.
		foreach (var side in new[] { -1.0, 1.0 })
		{
			var near = Math.Abs(x - cx) - 0.50;
			if ((x - cx) * side < 0.50) continue;
			var roof = 0.66 + 0.02 * Math.Floor(near / 0.22) % 2 * 1.5;
			if (y > roof && y < roof + 0.035) c = Mix((120, 58, 40), (78, 36, 30), Math.Abs(Math.Sin(x * 150)));
			else if (y >= roof + 0.035 && y < ground)
			{
				c = Mix((186, 160, 142), (92, 84, 110), (y - roof) * 3.2);
				var bay = near % 0.11;
				if (bay > 0.035 && bay < 0.075 && y > roof + 0.075 && y < ground - 0.012 - (Math.Floor(near / 0.11) % 2 == 0 ? 0.03 : 0))
					c = Mix((255, 196, 96), (255, 232, 170), 0.5 + 0.5 * Math.Sin(t * 2.2 + Math.Floor(near / 0.11) * 3 * side));
			}
		}

		// The church: white, floodlit from below, six columns, a clock in the pediment, three towers.
		double left = cx - 0.34, right = cx + 0.34, eave = 0.46;
		var lit = Mix((255, 240, 206), (150, 168, 214), Smooth(ground, 0.20, y));
		bool Body(double x0, double y0, double x1, double y1) => x >= x0 && x < x1 && y >= y0 && y < y1;
		if (Body(left, eave, right, ground))
		{
			c = lit;
			var col = (x - left) / (right - left) * 7;   // six columns between seven bays
			if (y > eave + 0.04 && Math.Abs(col - Math.Round(col)) < 0.13 && Math.Round(col) is >= 1 and <= 6) c = Mix(lit, (255, 252, 236), 0.75);
			else if (y > eave + 0.04) c = Mix(lit, (120, 120, 160), 0.30);
			if (y < eave + 0.04) c = Mix(lit, (255, 250, 230), 0.5);
			if (Math.Abs(x - cx) < 0.055 && (y > 0.66 || Sq(x - cx) + Sq(y - 0.66) < Sq(0.055)))   // the doorway, light spilling out
				c = Mix((255, 190, 90), (120, 60, 30), Smooth(0.0, 0.055, Math.Abs(x - cx)) * 0.8);
		}
		if (y < eave && y > eave - 0.13 && Math.Abs(x - cx) < (y - (eave - 0.13)) / 0.13 * 0.30)   // pediment
		{
			c = Mix(lit, (255, 250, 232), 0.4);
			if (Sq(x - cx) + Sq(y - (eave - 0.045)) < Sq(0.026)) c = (250, 214, 120);   // the clock
		}
		foreach (var (tx, half, towerTop) in new[] { (cx - 0.27, 0.070, 0.24), (cx + 0.27, 0.070, 0.24), (cx, 0.050, 0.20) })
		{
			if (tx == cx ? Body(tx - half, towerTop, tx + half, eave - 0.12) : Body(tx - half, towerTop, tx + half, eave))
			{
				c = lit;
				if (Math.Abs(x - tx) < half * 0.42 && y > towerTop + 0.035 && y < towerTop + 0.10) c = (40, 40, 78);   // belfry opening
			}
			if (y < towerTop && Sq(x - tx) / Sq(half * 0.95) + Sq(y - towerTop) / Sq(0.055) < 1) c = Mix((214, 206, 220), (150, 160, 206), Smooth(towerTop, towerTop - 0.055, y));
			if (Math.Abs(x - tx) < 0.004 && y < towerTop - 0.05 && y > towerTop - 0.10) c = (220, 214, 226);   // cross
			if (Math.Abs(x - tx) < 0.016 && Math.Abs(y - (towerTop - 0.082)) < 0.004) c = (220, 214, 226);
		}

		// The plaza: cobbles catching pools of lamplight, and two lamps.
		if (y > ground)
		{
			var cobble = 0.5 + 0.5 * Math.Sin(x * 70 / (0.5 + (y - ground) * 5)) * Math.Sin(y * 190);
			c = Mix((38, 36, 62), (86, 76, 96), cobble * 0.6);
			c = Mix(c, (255, 206, 128), Math.Exp(-Sq((x - cx) / 0.34)) * Smooth(1.0, ground, y) * 0.55);
		}
		foreach (var lx in new[] { cx - 0.50, cx + 0.50 })
		{
			if (Math.Abs(x - lx) < 0.005 && y > 0.60 && y < 0.90) c = (16, 16, 30);
			var halo = Math.Sqrt(Sq(x - lx) + Sq(y - 0.59));
			c = Mix(c, (255, 214, 130), Math.Exp(-halo / 0.045) * (0.86 + 0.14 * Math.Sin(t * 7 + lx * 9)));
			if (y > ground) c = Mix(c, (255, 200, 120), Math.Exp(-Sq((x - lx) / 0.16)) * Smooth(1.0, ground, y) * 0.45);
		}
		return c;
	}

	// ---- El Tunco: the sun going down behind the rock ----

	private static V ElTunco(double x, double y, double t, double asp)
	{
		double horizon = 0.56, sunX = asp * 0.42, sunY = horizon - 0.035 + 0.02 * Math.Sin(t * 0.2);

		// A sky on fire: violet overhead, through magenta and orange to gold, with long lit clouds.
		var c = Ramp(y / horizon + (Strokes(x * 0.8, y * 1.3, t) - 0.5) * 0.30, (30, 18, 84), (96, 30, 120), (196, 50, 110), (246, 110, 60), (255, 176, 70), (255, 226, 130));
		var bank = Smooth(0.50, 0.72, Fbm(x * 1.7 - t * 0.03, y * 9.5 + 0.6 * Math.Sin(x * 2)));
		c = Mix(c, Ramp(y / horizon, (70, 36, 110), (150, 50, 110), (255, 120, 80), (255, 190, 110)), bank * 0.75);
		var sd = Math.Sqrt(Sq(x - sunX) + Sq(y - sunY));
		c = Mix(c, (255, 214, 120), Math.Exp(-sd / 0.22) * 0.85);
		c = Mix(c, (255, 250, 220), Smooth(0.075, 0.062, sd));

		if (y > horizon)
		{
			// The sea: dark swell, lines of foam rolling in, and the sun laid across it in broken strokes.
			var depth = (y - horizon) / (1 - horizon);
			var swell = Math.Sin(y * 70 / (0.35 + depth) - t * 2.2 + 3 * Noise(x * 3, y * 9));
			var sea = Ramp(depth + 0.06 * swell, (150, 70, 110), (64, 50, 120), (30, 44, 104), (18, 30, 70));
			var path = Math.Exp(-Sq((x - sunX) / (0.07 + depth * 0.30)));
			sea = Mix(sea, Ramp(depth, (255, 236, 160), (255, 170, 80), (250, 120, 70)), path * Smooth(-0.2, 0.7, swell) * (1 - depth * 0.35));
			var foam = Smooth(0.86, 0.98, Math.Sin(y * 26 / (0.3 + depth) - t * 1.8 + 2.5 * Noise(x * 4, 3))) * Smooth(0.15, 0.5, depth);
			sea = Mix(sea, (255, 226, 214), foam * 0.8 * Noise(x * 24, y * 60));
			c = sea;

			// Wet black sand: a mirror for the sky, with the last wave sliding back.
			var beach = 0.86 + 0.02 * Math.Sin(x * 3.2) + 0.012 * Math.Sin(t * 1.1);
			if (y > beach)
			{
				var wet = Smooth(1.0, beach, y);
				c = Mix((20, 16, 26), Ramp(1 - (y - beach) * 4, (150, 50, 100), (250, 120, 70), (255, 196, 120)), wet * 0.55 * (0.55 + 0.45 * path));
				c = Mix(c, (255, 236, 226), Smooth(0.014, 0.0, y - beach) * 0.85);
			}
		}

		// The rock that names the beach: a hunched basalt stack, rim-lit on the sun side.
		{
			double rx = asp * 0.66, baseY = horizon + 0.07;
			var back = baseY - 0.21 * Math.Exp(-Sq((x - rx) / 0.085)) - 0.13 * Math.Exp(-Sq((x - rx - 0.15) / 0.07)) - 0.05 * Math.Exp(-Sq((x - rx + 0.14) / 0.05))
				+ 0.012 * Noise(x * 40, 6);
			if (y > back && y < baseY + 0.012 * Math.Sin(x * 30 + t * 2) && Math.Abs(x - rx - 0.03) < 0.30)
				c = Mix((16, 12, 22), (255, 150, 70), Smooth(0.022, 0.0, y - back) * Smooth(rx + 0.10, rx - 0.12, x) * 0.9);
		}

		// Palms leaning in from the left, fronds stirring.
		foreach (var (px, height, lean) in new[] { (0.16, 0.56, 0.20), (0.34, 0.40, 0.10) })
		{
			var k = Clamp((0.99 - y) / height);
			var trunk = px + lean * k * k;
			if (y < 0.99 && y > 0.99 - height && Math.Abs(x - trunk) < 0.012 - 0.005 * k) c = (12, 9, 18);
			// Fronds: arcs that spring from the crown and droop under their own weight, thick at the rib, ragged at the edge.
			double tx = px + lean, ty = 0.99 - height, length = 0.15 + height * 0.16;
			if (Sq(x - tx) + Sq(y - ty - 0.04) > Sq(length + 0.08)) continue;
			foreach (var angle in new[] { -3.05, -2.35, -1.57, -0.80, -0.10 })   // five fronds: few and bold, so they survive at one cell per stroke
			{
				var sway = 0.07 * Math.Sin(t * 1.3 + px * 20 + angle);
				for (var step = 0; step <= 16; step++)
				{
					var along = step / 16.0;
					double fx = tx + Math.Cos(angle + sway * along) * along * length, fy = ty + Math.Sin(angle + sway * along) * along * length + 0.13 * along * along;
					if (Sq(x - fx) + Sq(y - fy) < Sq(0.013 - 0.008 * along)) c = (12, 9, 18);
				}
			}
		}

		// Pelicans heading home.
		for (var i = 0; i < 5; i++)
		{
			double bx = asp * ((t * 0.03 + 0.55 + i * 0.035) % 1.15 - 0.05), by = 0.20 + i * 0.022 + 0.01 * Math.Sin(t + i);
			var flap = 0.5 * Math.Sin(t * 5 + i);
			if (Math.Abs(x - bx) < 0.030 && Math.Abs(y - by + Math.Abs(x - bx) * flap) < 0.009) c = (20, 12, 34);
		}
		return c;
	}

	private static V Scene(int scene, double x, double y, double t, double asp) => scene switch
	{
		0 => Izalco(x, y, t, asp),
		1 => Coatepeque(x, y, t, asp),
		2 => Suchitoto(x, y, t, asp),
		_ => ElTunco(x, y, t, asp),
	};

	public static void Render(byte[] bgra, int w, int h, double t)
	{
		var asp = (double)w / h;
		var scene = SceneAt(t); var local = t % SceneSeconds;
		var previous = (scene + Scenes.Length - 1) % Scenes.Length;
		for (var py = 0; py < h; py++)
			for (var px = 0; px < w; px++)
			{
				double x = (px + 0.5) / h, y = (py + 0.5) / h;
				var c = Scene(scene, x, y, local, asp);

				// Each new scene is brushed in over the last one, left to right, in ragged strokes.
				var brush = local / 1.6 * 1.5 - x / asp * 0.5 - Noise(x * 5, y * 16) * 0.5;
				if (brush < 0) c = t < SceneSeconds ? new V(16, 16, 22) : Scene(previous, x, y, SceneSeconds + local, asp);
				else if (brush < 0.05) c = Mix(c, (255, 248, 230), 0.45);

				// A little canvas grain, visible where there are enough pixels to show it.
				c = c * (0.965 + 0.07 * Noise(x * 60, y * 22));

				var i = (py * w + px) * 4;
				bgra[i] = (byte)Math.Clamp(c.B, 0, 255); bgra[i + 1] = (byte)Math.Clamp(c.G, 0, 255); bgra[i + 2] = (byte)Math.Clamp(c.R, 0, 255); bgra[i + 3] = 255;
			}
	}
}
