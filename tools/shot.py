"""Runs a terminal app in a pseudo-terminal, sends it keys and clicks, and saves pictures of the screen.

    python3 tools/shot.py <out-dir> <cols>x<rows> "<steps>" <command...>

Steps, separated by spaces:  wait:2  text:hello  key:\\t  click:10,4  wheel:10,4,-1  shot:home
(col,row count from 0; key: takes escapes such as \\r \\t \\x1b[B). Each shot:<name> writes <out-dir>/<name>.png and
<name>.txt. Needs Pillow. The screen is rebuilt from what the app really wrote, by marketing/film/term.py.
"""
import fcntl, os, pathlib, pty, select, shutil, signal, struct, subprocess, sys, tempfile, termios, time
here = pathlib.Path(__file__).resolve().parent; sys.path.insert(0, str(here))
import gif

out, (cols, rows), steps, cmd = pathlib.Path(sys.argv[1]), map(int, sys.argv[2].split("x")), sys.argv[3].split(), sys.argv[4:]
out.mkdir(parents=True, exist_ok=True)
pid, fd = pty.fork()
if pid == 0:
    os.environ["TERM"] = "xterm-256color"; os.execvp(cmd[0], cmd)
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack("HHHH", rows, cols, 0, 0))
start, log, paint = time.time(), [], gif.painter(16)

def pump(sec):
    end = time.time() + sec
    while time.time() < end:
        if select.select([fd], [], [], 0.05)[0]:
            try: data = os.read(fd, 65536)
            except OSError: return
            if data: log.append(f"{int((time.time() - start) * 1000)} {data.hex()}")

def shot(name):
    with tempfile.TemporaryDirectory() as tmp:
        pathlib.Path(tmp, "session.log").write_text("\n".join(log) + "\n")
        subprocess.run([sys.executable, str(here.parent / "marketing/film/term.py"), tmp + "/session.log", tmp + "/rec", str(cols), str(rows)], check=True)
        last = sorted(pathlib.Path(tmp, "rec").glob("frame_*.txt"))[-1]
        paint(str(last))[1].save(out / f"{name}.png")
        cells = [int(l.split()[0]) for l in last.read_text().split("\n")[1:cols * rows + 1]]
        (out / f"{name}.txt").write_text("\n".join("".join(chr(c) if c >= 32 else "" if c == 0 else " " for c in cells[r * cols:(r + 1) * cols]).rstrip() for r in range(rows)) + "\n")

mouse = lambda code, col, row, up=False: os.write(fd, f"\x1b[<{code};{int(col) + 1};{int(row) + 1}{'m' if up else 'M'}".encode())
pump(0.2)
for step in steps:
    kind, _, arg = step.partition(":")
    if kind == "wait": pump(float(arg))
    elif kind == "text": os.write(fd, arg.encode()); pump(0.3)
    elif kind == "key": os.write(fd, arg.encode().decode("unicode_escape").encode("latin1")); pump(0.3)
    elif kind == "click": c, r = arg.split(","); mouse(0, c, r); pump(0.08); mouse(0, c, r, True); pump(0.6)
    elif kind == "wheel": c, r, n = arg.split(","); mouse(64 if int(n) < 0 else 65, c, r); pump(0.3)
    elif kind == "shot": shot(arg)
    else: sys.exit(f"unknown step {step}")
os.kill(pid, signal.SIGKILL)
