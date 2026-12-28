"""Checks, in a pseudo-terminal, that text pasted into the gallery lands in its text box, that Ctrl+A Ctrl+C hands
it to the terminal's clipboard, that one Ctrl+C does not end the app and two do. Run from the repository root."""
import pty, os, time, select, struct, fcntl, termios, sys, base64, re
pid, fd = pty.fork()
if pid == 0: os.execvp('dotnet', ['dotnet', 'samples/Unico.Gallery/bin/Release/net10.0/Unico.Gallery.dll'])
fcntl.ioctl(fd, termios.TIOCSWINSZ, struct.pack('HHHH', 38, 70, 0, 0))
buf=b''
def pump(s):
    global buf
    t=time.time()
    while time.time()-t<s:
        if select.select([fd],[],[],0.05)[0]:
            try: buf+=os.read(fd,65536)
            except OSError: return
pump(3)
for _ in range(6): os.write(fd,b'\t'); pump(0.2)
os.write(fd,b'\x1b[200~one\rtwo \xc3\xb1\x1b[201~'); pump(1.5)
os.write(fd,b'\x01'); pump(0.5); os.write(fd,b'\x03'); pump(1.5)   # Ctrl+A, Ctrl+C
t=buf.decode('utf8','replace')
m=re.findall(r'\x1b\]52;c;([A-Za-z0-9+/=]*)\x07', t)
ok = '\x1b[?1003h' in t and '\x1b[?2004h' in t and [base64.b64decode(x).decode() for x in m] == ['one']
alive = os.waitpid(pid, os.WNOHANG) == (0, 0)
os.write(fd, b'\x03'); pump(0.2); os.write(fd, b'\x03')
ended = False
for _ in range(100):   # on Linux the terminal closes a moment before the process is gone
    if os.waitpid(pid, os.WNOHANG)[0] == pid: ended = True; break
    time.sleep(0.1)
if not ended: os.kill(pid, 9)
print('paste and copy:', ok, '| alive after one Ctrl+C:', alive, '| ended after two:', ended)
sys.exit(0 if ok and alive and ended else 1)
