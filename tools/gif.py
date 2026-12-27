"""Turns a --record folder into a GIF: python3 tools/gif.py <record-dir> <out.gif>. Needs Pillow.
Also the frame painter for marketing/film/film.py: frames(record_dir, font_size) yields (ms, image)."""
import glob, sys
from PIL import Image, ImageDraw, ImageFont


def painter(size):
    fonts = [ImageFont.truetype(p, size) for p in (
        "/System/Library/Fonts/Menlo.ttc", "/System/Library/Fonts/Apple Braille.ttf",
        "/System/Library/Fonts/Apple Symbols.ttf", "/System/Library/Fonts/Supplemental/Arial Unicode.ttf")]
    asc, desc = fonts[0].getmetrics()
    CW, CH = round(fonts[0].getlength("M")), asc + desc
    missing = [bytes(f.getmask("\uffff")) for f in fonts]
    try: emoji = ImageFont.truetype("/System/Library/Fonts/Apple Color Emoji.ttc", 20 if size < 24 else 32)   # it only comes in a few sizes
    except OSError: emoji = None
    cache = {}
    def font_for(ch):
        if ch not in cache:
            cache[ch] = next((f for f, m in zip(fonts, missing) if bytes(f.getmask(ch)) != m), fonts[0])
        return cache[ch]
    rgb = lambda n: (n >> 16 & 255, n >> 8 & 255, n & 255)
    t = max(1, size // 14)   # line thickness of box drawing

    def paint(path):
        lines = open(path).read().split("\n")
        cols, rows, ms = map(int, lines[0].split())
        img = Image.new("RGB", (cols * CW, rows * CH)); d = ImageDraw.Draw(img)
        cells = [tuple(map(int, line.split())) for line in lines[1:cols * rows + 1]]
        for i, (cp, fg, bg) in enumerate(cells):   # backgrounds first: a wide character reaches into the next cell
            x, y = i % cols * CW, i // cols * CH
            d.rectangle([x, y, x + CW - 1, y + CH - 1], fill=rgb(bg))
        for i, (cp, fg, bg) in enumerate(cells):
            x, y = i % cols * CW, i // cols * CH
            if cp >= 0x1F000 and emoji: d.text((x, y + (CH - (20 if size < 24 else 32)) // 2), chr(cp), font=emoji, embedded_color=True)
            elif cp > 32:
                ch = chr(cp)
                if 0x2500 <= cp <= 0x257F:   # box drawing: draw lines so frames join exactly
                    mx, my = x + CW // 2, y + CH // 2
                    if ch in "─╭╰┌└": d.line([mx, my, x + CW, my], fill=rgb(fg), width=t)
                    if ch in "─╮╯┐┘": d.line([x, my, mx, my], fill=rgb(fg), width=t)
                    if ch in "│╭╮┌┐": d.line([mx, my, mx, y + CH], fill=rgb(fg), width=t)
                    if ch in "│╰╯└┘": d.line([mx, y, mx, my], fill=rgb(fg), width=t)
                elif 0x2580 <= cp <= 0x2588:  # block elements: exact half/full cells
                    if ch in "█▀": d.rectangle([x, y, x + CW - 1, y + CH // 2 - 1], fill=rgb(fg))
                    if ch in "█▄": d.rectangle([x, y + CH // 2, x + CW - 1, y + CH - 1], fill=rgb(fg))
                else:
                    d.text((x, y), ch, font=font_for(ch), fill=rgb(fg))
        return ms, img
    return paint

def frames(record_dir, size=16):
    paint = painter(size)
    for path in sorted(glob.glob(record_dir + "/frame_*.txt")): yield paint(path)

if __name__ == "__main__":
    shots = list(frames(sys.argv[1]))
    times, images = [ms for ms, _ in shots], [img for _, img in shots]
    durations = [max(20, b - a) for a, b in zip(times, times[1:])] + [1500]
    images[0].save(sys.argv[2], save_all=True, append_images=images[1:], duration=durations, loop=0, optimize=True)
    print(len(images), "frames ->", sys.argv[2], images[0].size)
