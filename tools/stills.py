"""Contact sheet of the --stills output: python3 tools/stills.py <dir> <out.png> <width>x<height>"""
import sys
from PIL import Image
d, out, size = sys.argv[1], sys.argv[2], sys.argv[3]
w, h = map(int, size.split("x"))
tiles = [Image.frombuffer("RGBA", (w, h), open(f"{d}/{i}_{size}.bgra", "rb").read(), "raw", "BGRA", 0, 1).convert("RGB").resize((880, 496), Image.NEAREST) for i in range(4)]
sheet = Image.new("RGB", (1760, 992))
for i, t in enumerate(tiles): sheet.paste(t, (i % 2 * 880, i // 2 * 496))
sheet.save(out)
