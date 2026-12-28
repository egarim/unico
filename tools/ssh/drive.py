# Drives a real `ssh -t` session into the display-less container and checks the Uno app draws and answers keys.
import pty, os, sys, time, select, fcntl, termios, struct, signal, re
key, app, keys, expect = sys.argv[1], sys.argv[2], sys.argv[3].encode().decode("unicode_escape").encode("latin1"), sys.argv[4:]
pid, fd = pty.fork()
if pid == 0:
    os.execvp("ssh", ["ssh", "-tt", "-i", key, "-p", "2222", "-o", "StrictHostKeyChecking=no", "-o", "UserKnownHostsFile=/dev/null",
                      "-o", "LogLevel=ERROR", "demo@127.0.0.1", "dotnet " + app])
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack("HHHH", 40, 100, 0, 0))
buf = b""
def pump(sec):
    global buf
    end = time.time() + sec
    while time.time() < end:
        if select.select([fd], [], [], 0.1)[0]:
            try: buf += os.read(fd, 65536)
            except OSError: return
pump(6)
for part in keys.split(b'|'): os.write(fd, part); pump(0.6)   # '|' separates what is sent together
pump(3); os.write(fd, b"\x03"); pump(0.3); os.write(fd, b"\x03"); pump(2)   # Ctrl+C twice ends the app
text = re.sub(rb"\x1b\[[0-9;?]*[A-Za-z]", b"", buf).decode("utf8", "replace")
print("alt screen entered:", b"\x1b[?1049h" in buf, "| restored:", b"\x1b[?1049l" in buf, "| bytes:", len(buf))
for e in expect: print(repr(e), e in text)
print("no exception text:", "Exception" not in text)
try: os.kill(pid, signal.SIGKILL)
except ProcessLookupError: pass
