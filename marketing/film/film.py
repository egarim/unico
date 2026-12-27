"""A --record folder as a film: python3 film.py <record-dir> <out.mp4> [font-size]. 30 pictures a second, real time.

If the folder has marks.txt (where the mouse was sent: "ms col row press|release|wheel"), a pointer is drawn: it
travels to each place during the half second before, and a ring shows the press. The terminal itself shows no pointer.
Needs Pillow and ffmpeg. A 120x34 screen at font size 26 is 1920 wide.
"""
import os, pathlib, subprocess, sys
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "tools"))
from gif import frames
from PIL import ImageDraw

FPS = 30
src, out, size = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 26
shots = list(frames(src, size))
cols, rows = map(int, open(sorted(pathlib.Path(src).glob("frame_*.txt"))[0]).readline().split()[:2])
w, h = shots[0][1].size; cw, ch = w / cols, h / rows; w -= w % 2; h -= h % 2
marks = []
if os.path.exists(src + "/marks.txt"):
    for line in open(src + "/marks.txt"):
        ms, c, r, what = line.split()
        if what == "press" or (what == "wheel" and (not marks or marks[-1][1:3] != (int(c), int(r)))): marks.append((int(ms), int(c), int(r), what))

def pointer(img, t):
    """The pointer at time t (ms): parked at the last place, gliding to the next one during the 500 ms before it."""
    nxt = next((m for m in marks if m[0] >= t), None); prev = [m for m in marks if m[0] < t]
    if not prev and nxt[0] - t > 700 or not nxt and t - prev[-1][0] > 2500: return img   # no pointer long before the first use or after the last
    if nxt is None: x, y = prev[-1][1], prev[-1][2]
    else:
        a = prev[-1][1:3] if prev else (cols * 0.6, rows * 0.6)
        k = min(1, max(0, 1 - (nxt[0] - t) / 500)); k = k * k * (3 - 2 * k)
        x, y = a[0] + (nxt[1] - a[0]) * k, a[1] + (nxt[2] - a[1]) * k
    px, py, s = (x + 0.5) * cw, (y + 0.5) * ch, size / 26
    img = img.copy(); d = ImageDraw.Draw(img)
    hit = next((m for m in reversed(prev) if m[3] == "press" and t - m[0] < 350), None)
    if hit: g = (t - hit[0]) / 350 * 26 * s + 6; d.ellipse([px - g, py - g, px + g, py + g], outline=(255, 200, 97), width=max(2, int(4 * s)))
    arrow = [(0, 0), (0, 30), (8, 23), (14, 36), (19, 34), (13, 21), (23, 21)]
    d.polygon([(px + ax * s, py + ay * s) for ax, ay in arrow], fill=(255, 255, 255), outline=(0, 0, 0))
    return img

ff = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(FPS), "-i", "-",
                       "-c:v", "libx264", "-crf", "16", "-pix_fmt", "yuv420p", out], stdin=subprocess.PIPE)
start, n = shots[0][0], 0
for i, (ms, img) in enumerate(shots):
    until = shots[i + 1][0] if i + 1 < len(shots) else ms + 1000   # the last picture stays a second
    still = None if marks else img.crop((0, 0, w, h)).tobytes()
    while n * 1000 / FPS < until - start:
        ff.stdin.write(still or pointer(img, start + n * 1000 / FPS).crop((0, 0, w, h)).tobytes()); n += 1
ff.stdin.close(); ff.wait()
print(out, f"{n / FPS:.1f} s", f"{w}x{h}")
