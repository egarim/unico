"""Turns a --record folder into a GIF: python3 tools/gif.py <record-dir> <out.gif>. Needs Pillow."""
import glob, sys
from PIL import Image, ImageDraw, ImageFont

SIZE = 16
FONTS = [ImageFont.truetype(p, SIZE) for p in (
    "/System/Library/Fonts/Menlo.ttc", "/System/Library/Fonts/Apple Braille.ttf",
    "/System/Library/Fonts/Apple Symbols.ttf", "/System/Library/Fonts/Supplemental/Arial Unicode.ttf")]
ASC, DESC = FONTS[0].getmetrics()
CW, CH = round(FONTS[0].getlength("M")), ASC + DESC
MISSING = [bytes(f.getmask("￿")) for f in FONTS]

def font_for(ch, cache={}):
    if ch not in cache:
        cache[ch] = next((f for f, m in zip(FONTS, MISSING) if bytes(f.getmask(ch)) != m), FONTS[0])
    return cache[ch]

def rgb(n): return (n >> 16 & 255, n >> 8 & 255, n & 255)

frames, times = [], []
for path in sorted(glob.glob(sys.argv[1] + "/frame_*.txt")):
    lines = open(path).read().split("\n")
    cols, rows, ms = map(int, lines[0].split())
    img = Image.new("RGB", (cols * CW, rows * CH)); d = ImageDraw.Draw(img)
    for i, line in enumerate(lines[1:cols * rows + 1]):
        cp, fg, bg = map(int, line.split()); x, y = i % cols * CW, i // cols * CH
        d.rectangle([x, y, x + CW - 1, y + CH - 1], fill=rgb(bg))
        if cp > 32:
            ch = chr(cp)
            if 0x2500 <= cp <= 0x257F:   # box drawing: draw lines so frames join exactly
                mx, my = x + CW // 2, y + CH // 2
                if ch in "─╭╰┌└": d.line([mx, my, x + CW, my], fill=rgb(fg))
                if ch in "─╮╯┐┘": d.line([x, my, mx, my], fill=rgb(fg))
                if ch in "│╭╮┌┐": d.line([mx, my, mx, y + CH], fill=rgb(fg))
                if ch in "│╰╯└┘": d.line([mx, y, mx, my], fill=rgb(fg))
            elif 0x2580 <= cp <= 0x2588:  # block elements: exact half/full cells
                if ch in "█▀": d.rectangle([x, y, x + CW - 1, y + CH // 2 - 1], fill=rgb(fg))
                if ch in "█▄": d.rectangle([x, y + CH // 2, x + CW - 1, y + CH - 1], fill=rgb(fg))
            else:
                d.text((x, y), ch, font=font_for(ch), fill=rgb(fg))
    frames.append(img); times.append(ms)
durations = [max(20, b - a) for a, b in zip(times, times[1:])] + [1500]
frames[0].save(sys.argv[2], save_all=True, append_images=frames[1:], duration=durations, loop=0, optimize=True)
print(len(frames), "frames ->", sys.argv[2], frames[0].size)
