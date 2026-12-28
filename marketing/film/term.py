"""A recorded terminal session as --record frames: python3 term.py <session.log> <record-dir> [cols rows].

session.log is what the terminal received: one line per piece, "ms hex-bytes". This is a small terminal: enough for
a shell prompt and for Unico's own output (cursor moves, 24-bit colour, the alternate screen). Not a full emulator.
"""
import pathlib, re, sys
log, out = sys.argv[1], pathlib.Path(sys.argv[2]); cols, rows = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (120, 34)
FG, BG = 0xD8D8E2, 0x101016
XTERM = [0x000000, 0xCD0000, 0x00CD00, 0xCDCD00, 0x0000EE, 0xCD00CD, 0x00CDCD, 0xE5E5E5, 0x7F7F7F, 0xFF0000, 0x00FF00, 0xFFFF00, 0x5C5CFF, 0xFF00FF, 0x00FFFF, 0xFFFFFF]
BASIC = [0x1B1B25, 0xFF8D86, 0xA5E3A8, 0xFFC861, 0x7FA4FF, 0xC9B3FF, 0x7FC8D8, 0xD8D8E2]
blank = lambda: [[32, FG, BG] for _ in range(cols)]
main = [blank() for _ in range(rows)]; alt = [blank() for _ in range(rows)]
scr, r, c, fg, bg, cursor, saved = main, 0, 0, FG, BG, True, (0, 0)
out.mkdir(parents=True, exist_ok=True); n = 0; last = -100

def snap(ms):
    global n, last
    if ms - last < 33: return
    last = ms
    cells = [list(x) for row in scr for x in row]
    if cursor and r < rows and c < cols: cells[r * cols + c][1:] = [BG, FG]   # block cursor
    (out / f"frame_{n:04d}.txt").write_text(f"{cols} {rows} {ms}\n" + "\n".join(f"{a} {b} {d}" for a, b, d in cells)); n += 1

def newline():
    global r
    r += 1
    if r >= rows: scr.pop(0); scr.append(blank()); r = rows - 1

def csi(private, params, final):
    global scr, r, c, fg, bg, cursor, saved
    p = [int(x) if x else 0 for x in params.split(";")] if params else []
    if private:
        if 1049 in p:
            if final == "h": saved = (r, c); scr = alt; alt[:] = [blank() for _ in range(rows)]; r = c = 0
            else: scr = main; r, c = saved
        if 25 in p: cursor = final == "h"
    elif final in "Hf": r, c = min(rows, max(1, p[0] if p else 1)) - 1, min(cols, max(1, p[1] if len(p) > 1 else 1)) - 1
    elif final == "K": scr[r][c:] = [[32, fg, bg] for _ in range(cols - c)]
    elif final == "J": scr[:] = [blank() for _ in range(rows)]
    elif final == "G": c = min(cols, max(1, p[0] if p else 1)) - 1
    elif final == "C": c = min(cols - 1, c + (p[0] if p and p[0] else 1))
    elif final == "D": c = max(0, c - (p[0] if p and p[0] else 1))
    elif final == "m":
        i = 0; p = p or [0]
        while i < len(p):
            v = p[i]
            if v == 0: fg, bg = FG, BG
            elif v in (38, 48) and p[i + 1:i + 2] == [2]:
                colour = p[i + 2] << 16 | p[i + 3] << 8 | p[i + 4]; i += 4
                if v == 38: fg = colour
                else: bg = colour
            elif v in (38, 48) and p[i + 1:i + 2] == [5]:
                k = p[i + 2]; i += 2
                lv = [0, 95, 135, 175, 215, 255]
                colour = XTERM[k] if k < 16 else (8 + 10 * (k - 232)) * 0x010101 if k >= 232 else lv[(k - 16) // 36] << 16 | lv[(k - 16) // 6 % 6] << 8 | lv[(k - 16) % 6]
                if v == 38: fg = colour
                else: bg = colour
            elif 40 <= v <= 47 or 100 <= v <= 107: bg = XTERM[v % 10 + (8 if v >= 100 else 0)]
            elif 90 <= v <= 97: fg = XTERM[v % 10 + 8]
            elif 30 <= v <= 37: fg = BASIC[v % 10]
            elif v == 39: fg = FG
            elif v == 49: bg = BG
            i += 1

token = re.compile(r"\x1b\[(\??)([0-9;]*)([A-Za-z])|\x1b\][^\x07\x1b]*(?:\x07|\x1b\\)|\x1b[()][A-Za-z0-9]|\x1b[=>]|([\r\n\b\x07\t])|([^\x1b\r\n\b\x07\t]+)", re.S)
import codecs
decode, held = codecs.getincrementaldecoder("utf8")("ignore"), ""
for line in open(log):
    ms, data = line.split()
    text = held + decode.decode(bytes.fromhex(data))
    cut = re.search(r"\x1b(\[[0-9;?]*|\][^\x07\x1b]*|[()])?$", text)   # an escape code cut in two by the network: wait for the rest
    held, text = (text[cut.start():], text[:cut.start()]) if cut else ("", text)
    for m in token.finditer(text):
        if m.group(3): csi(m.group(1), m.group(2), m.group(3))
        elif m.group(4):
            k = m.group(4)
            if k == "\r": c = 0
            elif k == "\n": newline()
            elif k == "\b": c = max(0, c - 1)
            elif k == "\t": c = min(cols - 1, c // 8 * 8 + 8)
        elif m.group(5):
            for ch in m.group(5):
                o = ord(ch)
                if o in (0x200D, 0xFE0F) or 0x300 <= o <= 0x36F: continue   # ponytail: joiners are dropped, a joined emoji shows as its first part
                if c >= cols: c = 0; newline()
                scr[r][c] = [o, fg, bg]; c += 1
                wide = 0x1100 <= o <= 0x115F or 0x2E80 <= o <= 0xA4CF or 0xAC00 <= o <= 0xD7A3 or 0xF900 <= o <= 0xFAFF or 0xFF00 <= o <= 0xFF60 or 0x1F1E6 <= o <= 0x1FAFF or o >= 0x20000
                if wide and c < cols: scr[r][c] = [0, fg, bg]; c += 1
    snap(int(ms))
last = -100; snap(int(ms))   # the last piece always shows, even when it came right after the one before
print(n, "frames ->", out)
