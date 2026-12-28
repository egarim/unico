"""Films a real SSH session: python3 ssh_take.py <key> <port> <take-dir>.

Logs in to the display-less container from tools/ssh, types commands at the shell like a person would, starts the
editor there, and uses it with the mouse. Everything the terminal receives goes into session.log, with its time;
where the mouse was sent goes into marks.txt. term.py turns the log into pictures.
"""
import fcntl, os, pathlib, pty, select, struct, sys, termios, time
key, port, take = sys.argv[1], sys.argv[2], pathlib.Path(sys.argv[3]); take.mkdir(parents=True, exist_ok=True)
COLS, ROWS = 120, 34
os.environ["TERM"] = "xterm-256color"
pid, fd = pty.fork()
if pid == 0:
    os.execvp("ssh", ["ssh", "-tt", "-i", key, "-p", port, "-o", "StrictHostKeyChecking=no", "-o", "UserKnownHostsFile=/dev/null", "-o", "LogLevel=ERROR", "demo@127.0.0.1"])
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack("HHHH", ROWS, COLS, 0, 0))
t0 = time.time(); now = lambda: int((time.time() - t0) * 1000)
log, marks = open(take / "session.log", "w"), open(take / "marks.txt", "w")

def wait(sec):
    end = time.time() + sec
    while time.time() < end:
        if select.select([fd], [], [], 0.02)[0]:
            try: data = os.read(fd, 65536)
            except OSError: return
            if not data: return
            log.write(f"{now()} {data.hex()}\n")

def say(text, each=0.055):
    for ch in text: os.write(fd, ch.encode()); wait(each)
def enter(pause=1.0): os.write(fd, b"\r"); wait(pause)
def click(col, row, pause=0.9):
    wait(0.5)   # the pointer travels here in the film
    marks.write(f"{now()} {col} {row} press\n")
    os.write(fd, f"\x1b[<0;{col + 1};{row + 1}M".encode()); wait(0.08)
    os.write(fd, f"\x1b[<0;{col + 1};{row + 1}m".encode()); wait(pause)
def wheel(col, row, lines, pause=0.5):
    marks.write(f"{now()} {col} {row} wheel\n")
    for _ in range(abs(lines)): os.write(fd, f"\x1b[<{65 if lines > 0 else 64};{col + 1};{row + 1}M".encode()); wait(0.12)
    wait(pause)

wait(2.0)
say("uname -sm"); enter()
say('echo "display: [$DISPLAY]"'); enter(1.4)
say("dotnet /code/Unico.Code.dll --dir /work"); enter(5.0)
click(4, 3)          # samples
click(6, 4)          # Unico.Code
click(10, 5)         # Program.cs
wheel(70, 12, 6); wheel(70, 12, 6, 0.9)
click(40, 12, 0.4); os.write(fd, b"\x1b[F"); wait(0.3); enter(0.3)   # End, then a new line
say("// edited over SSH, on a server with no screen", 0.045); wait(1.6)
click(31, 1, 1.6)    # back to the first tab
os.write(fd, b"\x03"); wait(0.3); os.write(fd, b"\x03"); wait(1.5)
say("exit"); enter(0.5)
print("session", now() / 1000, "s")
