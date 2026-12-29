# Brief for another session: make this kind of film for another project

Paste everything below the line into the other session, and fill in the three blanks at the top.

---

Make a set of promotional films for **[PROJECT NAME]**, in the same way the Unico films were made.
The project is at **[PATH OR REPO]**. What it does, in one sentence: **[ONE SENTENCE]**.

## Start from the working example

The Unico films are in `/Users/joche/dev/uno-console-spike/marketing` (GitHub: `egarim/unico`, folder `marketing`).
Read `marketing/README.md` first, then copy `marketing/videos` into the new project and adapt it. Do not start
from an empty folder. The parts:

| File | What it does |
| --- | --- |
| `videos/opening.mjs` | Composes the music in code (no samples) and writes the times the picture cuts on |
| `videos/src/Opening.tsx` | The one-minute opening, cut to those times; it also renders upright for phones |
| `videos/src/Movie.tsx` | The long narrated film: a list of scenes, each as long as its spoken line |
| `videos/src/Shorts.tsx` | Upright shorts, one idea each |
| `videos/src/kit.tsx` | Shared parts: footage in a window, captions, code panels, the end card |
| `film/voice.py` | Speaks `narration.lines` into sound files with ElevenLabs |
| `videos/render.sh` | Renders everything with Remotion |

## What to make

1. **An opening**, about 60 seconds, no voice, in the manner of an animated series opening: one giant word per
   beat, real footage with a new shot every two beats, a break where feature names hit on the beat, a build, then
   the name and where to get it. Wide (1920x1080) and upright (1080x1920).
2. **A long film**, 90 to 120 seconds, narrated: why it exists, what it is in one sentence, what it does (real
   footage), how it works, where to get it.
3. **Four or five upright shorts**, 15 to 30 seconds, one idea each, readable without sound.

## Rules that made the Unico films work

- **Real footage only.** Record the real product doing real things. Say on screen when something is scripted.
- **One song for everything.** The opening is the song. Under a voice, play the same chords, key and tempo softly,
  with no drums. Films start on the song, drop to the soft version on a bar line, and end on the song's last bar.
  Never mix two unrelated pieces of music.
- **Keep the voice clear.** The voice should be about 15 dB louder than the music under it. Measure it with
  `ffmpeg -af volumedetect`; do not guess.
- **Cut on the music.** The music script writes the hit times to a file; the picture reads that file. Never time
  cuts by hand.
- **Words burned in.** Every spoken sentence is also shown as text.
- **No strobing.** Dim instead of flashing black and white; a white flash at most once a bar.
- **Explain the one idea a newcomer does not know** (for Unico: what a "head" is). Show it, do not only say it.
- **Honest labels.** "Early preview" where it is one. If the project builds on someone else's product, thank
  them for their work; never imply they made or endorse it.
- **Look at frames before sending.** Render stills of every scene (`./render.sh stills name@frame`) and check for
  clipped text, empty shots, and a background that starts changing just before a cut.

## Voice

Use ElevenLabs through `film/voice.py`. The key is in the environment variable `elevenlabs`; never print it.
The owner's own cloned voice is the voice named `Joche` in that account (look the id up with the voices list).
Send the owner a 10-second sample before recording everything. Spell hard names the way they sound and ask the
owner to listen for them; you cannot hear the result yourself, so say so.

## Music style the owner likes

Robotic and tight: short chopped slices with hard silences between them, a four-on-the-floor drum machine, and a
break where every instrument plays the same odd-length figure together. Compose it in code as `opening.mjs` does;
use no recordings or samples of existing songs. Pick a different key and tempo than Unico's so the projects do not
sound the same.

## How to deliver

- Send the owner the opening first, then the long film, then the shorts. Small preview copies (about 15 MB) are
  enough to judge.
- Upload nothing anywhere until the owner says so. When asked, upload to YouTube as **unlisted** through the
  owner's Chrome, and give the links.
- Put the code in a pull request in the project's own repository. Films and recordings stay out of git.
