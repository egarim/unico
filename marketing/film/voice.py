"""Speak lines into WAV files: voice.py <folder> [voice] [rate] < lines ("name|text"). A file that exists is kept.

With a speech account (~/.config/unico/azure-speech.env with AZURE_SPEECH_KEY and AZURE_SPEECH_REGION, read at run
time and never shown) it uses a natural Azure voice, default en-US-AndrewMultilingualNeural. Without one it falls
back to the Mac's own voice (say), which is good enough to time the films; make the real voice before posting.
"""
import http.client, pathlib, subprocess, sys, tempfile, time, urllib.request
from xml.sax.saxutils import escape

out = pathlib.Path(sys.argv[1]); voice = sys.argv[2] if len(sys.argv) > 2 else None; rate = sys.argv[3] if len(sys.argv) > 3 else "0%"
conf = pathlib.Path.home() / ".config/unico/azure-speech.env"
env = dict(l.strip().split("=", 1) for l in conf.read_text().splitlines() if "=" in l and not l.startswith("#")) if conf.exists() else {}
out.mkdir(parents=True, exist_ok=True)

def azure(text, file):
    key, region = (env[k].strip("\"'") for k in ("AZURE_SPEECH_KEY", "AZURE_SPEECH_REGION"))
    ssml = f"<speak version='1.0' xml:lang='en-US'><voice name='{voice or 'en-US-AndrewMultilingualNeural'}'><prosody rate='{rate}'>{escape(text)}</prosody></voice></speak>"
    req = urllib.request.Request(f"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1", ssml.encode(),
        {"Ocp-Apim-Subscription-Key": key, "X-Microsoft-OutputFormat": "audio-24khz-160kbitrate-mono-mp3", "Content-Type": "application/ssml+xml", "User-Agent": "film"})
    for attempt in range(6):
        try: sound = urllib.request.urlopen(req, timeout=60).read(); break
        except (OSError, http.client.HTTPException):
            if attempt == 5: raise
            time.sleep(2)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", "-", "-ar", "24000", "-ac", "1", str(file)], input=sound, check=True)

def mac(text, file):
    with tempfile.NamedTemporaryFile(suffix=".aiff") as t:
        subprocess.run(["say", "-v", voice or "Samantha", "-o", t.name, text], check=True)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", t.name, "-ar", "24000", "-ac", "1", str(file)], check=True)

for line in sys.stdin:
    if "|" not in line: continue
    name, text = line.rstrip("\n").split("|", 1)
    file = out / f"{name}.wav"
    if file.exists(): continue
    (azure if env else mac)(text, file)
    print(name, "azure" if env else "mac voice", round(file.stat().st_size / 48000, 1), "s")
