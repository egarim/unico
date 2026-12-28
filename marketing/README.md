# How the films are made

Marketing only; nothing here ships with the package. Takes and films are too big for git, so they live in
`artifacts/`, **on one computer only: back it up**. Everything can be filmed and rendered again with the scripts here.

```bash
marketing/film/takes.sh                 # all takes into artifacts/takes, or name some: takes.sh code ssh
cd marketing/videos && npm ci && node opening.mjs ../../artifacts/takes
python3 ../film/voice.py ../../artifacts/takes/narration < narration.lines
./render.sh                             # all films into artifacts/films, or name some: ./render.sh movie short-ssh
./render.sh stills movie@300            # one picture of a film, to check a change quickly
node script.mjs                         # script.md and the YouTube chapters
```

Needs .NET 10, Python with Pillow, ffmpeg, Node, and Docker for the SSH take.

| Take | What it is |
| --- | --- |
| `agent` | `samples/Unico.Agent` in its scripted demo mode: a typed request, tool calls, a diff |
| `code` | `samples/Unico.Code`: open folders and a file with the mouse, scroll, click, type |
| `gallery` | `samples/Unico.Gallery`: stock controls, clicked and typed into |
| `paint`, `places` | the agent sample's paintings: a night sky, and four places in El Salvador |
| `ssh` | a real SSH session into a Linux container with no display, running the editor there |

- **What is real:** the apps, the Uno pipeline, every frame of terminal output, the SSH session, the server without a
  display. **What is not:** the person. Keys and mouse come from scripts (`takes.sh`, `ssh_take.py`), and the agent
  take is the sample's scripted demo, not a model. The films say "scripted demo" where the app does.
- **How a take becomes a film:** the apps record every frame they present as text (`--record`: characters and
  colours per cell). `film.py` paints those frames with a terminal font, at their real times. Nothing is sped up.
- **The SSH take** logs what the terminal really received, byte by byte with its time (`session.log`); `term.py`
  replays that log into frames. It is a small terminal of our own, enough for a shell prompt and Unico's output.
- **The mouse pointer** is drawn by `film.py` at the places where clicks were sent (`marks.txt`), because a
  terminal shows no pointer. It glides to each place during the half second before the click.
- **The voice:** `voice.py` uses a natural Azure voice when `~/.config/unico/azure-speech.env` exists (the key is
  read at run time and never shown). Without it, it uses the Mac's own voice, which is fine for timing. Delete
  `artifacts/takes/narration` and run it again to change the voice. Check that the speech plan allows the use
  before posting.
- **The music** is one song, computed by `opening.mjs`: the song itself, a soft version of the same chords for under
  the voice. The films start with two bars of the song alone, hold the soft version unchanged while someone
  speaks, and end on the song's last bar. No recording and no sample is used.
- **The opening** (`opening`) is a one-minute film with no voice, cut to its own music. `node opening.mjs
  ../../artifacts/takes` composes the music (a drum machine, short slices with silences between them, and a break
  where every instrument plays the same figure) and writes `src/opening.json`, the times `Opening.tsx` cuts on.
  It also uses the Uno Chefs screenshots in `presentation/assets/`. It dims instead of strobing; keep it that way.
- A new take changes times. The shots (`a`, `b` in seconds) are in `videos/src/Movie.tsx` and `Shorts.tsx`.
- `takes.sh code` makes a small folder `~/unico-demo` for the editor to open, so the title bar shows a neutral path.

Remotion is free for people and companies of up to three; larger companies need a licence.
The words to post with each film are in [docs/press](../docs/press/README.md).

## The presentation

`presentation/index.html` is a scrolling presentation for showing Unico in person: one page, no dependencies, works
offline. Down or Space goes to the next step, Up goes back, N shows speaker notes, F is full screen. Scenes marked
LIVE name a launcher to run next to it (`1-gallery`, `4-chefs`, ...): small `.cmd` files that live with the demo
folder on the presenting computer, not in this repository.

Its films and pictures are in `presentation/assets/`, which git ignores: the take films from `artifacts/takes`
(`gallery.mp4` cropped to its content), and screenshots of Uno Chefs taken with `tools/shot.py`.
