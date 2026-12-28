"""On Windows: runs the gallery in a real console (ConPTY, what Windows Terminal uses), presses keys, clicks, and
ends it with Ctrl+C twice. Needs: pip install pywinpty. Run from the repository root after building the gallery."""
import re, sys, threading, time
import winpty

p = winpty.PtyProcess.spawn(["dotnet", r"samples\Unico.Gallery\bin\Release\net10.0\Unico.Gallery.dll"], dimensions=(38, 70))
out = []
def read():
    try:
        while True: out.append(p.read(65536))
    except EOFError: pass
threading.Thread(target=read, daemon=True).start()
def text(): return re.sub(r"\x1b\[[0-9;?<]*[A-Za-z]|\x1b\][^\x07]*\x07", "", "".join(out))
def send(s, wait=0.6): p.write(s); time.sleep(wait)

time.sleep(8)
drew = "Remember me" in text()
send("\t"); send(" "); send("\t"); send(" ", 1.5)
keys = "Save pressed 1 time" in text() and "Remember me: on" in text()
send("\x1b[<0;5;5M", 0.1); send("\x1b[<0;5;5m", 1.5)   # a click on Save
mouse = "Save pressed 2 time" in text()
send("\x03", 0.2); send("\x03", 0)
ended = False
for _ in range(100):
    if not p.isalive(): ended = True; break
    time.sleep(0.1)
print("drew:", drew, "| keys:", keys, "| mouse:", mouse, "| ended after Ctrl+C twice:", ended)
if not (drew and keys and ended): print(text()[-3000:].encode("ascii", "replace").decode())
sys.exit(0 if drew and keys and mouse and ended else 1)
