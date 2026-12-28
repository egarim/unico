# Unico

**Uno + console.** A console head for [Uno Platform](https://platform.uno): the same WinUI/XAML app that
runs on Windows, macOS, Linux, the web and phones, drawn in a terminal with character cells and 24-bit colour.

![Unico Agent talking to a model](docs/agent-live.gif)

## Watch it

[![Unico: your Uno Platform app, in a terminal (2 minutes)](https://img.youtube.com/vi/1o--Gknvck4/hqdefault.jpg)](https://youtu.be/1o--Gknvck4)

| Film | |
| --- | --- |
| [Unico in two minutes](https://youtu.be/1o--Gknvck4) | What it is, what it does, how it works. Start here. |
| [The opening](https://youtu.be/LdA013obAE4) | One minute, no words, cut to its own music. [Upright](https://youtube.com/shorts/Gd1-uEgyQ5w) for phones. |
| [You can SSH into your Uno app](https://youtube.com/shorts/qLrzDqROWfw) | A server with no screen, a real SSH session, the mouse. |
| [A code editor in a terminal](https://youtube.com/shorts/FmmqT6Y_orE) | Ordinary WinUI code, drawn with characters. |
| [One line: UseConsole()](https://youtube.com/shorts/bGGPJCBOwkc) | The package, the line, the stock controls. |
| [Agents live in the terminal](https://youtube.com/shorts/z38DIaZyeNY) | An agent screen that is a normal Uno app. |
| [El Salvador, painted in a terminal](https://youtube.com/shorts/iG-j66hnGWY) | Four paintings from one XAML app. |

All of them in one place: the [Unico playlist](https://www.youtube.com/playlist?list=PLIGkn5WKAdLw). En español: the same films in Spanish, in the [Unico (Español) playlist](https://www.youtube.com/playlist?list=PLIcuD-TzQVaY). Everything on screen in the films is real terminal output. Articles and posts: [docs/press](docs/press/README.md).

**You can SSH into your Uno app.** A terminal goes where a window cannot: log in to a Linux server with no screen,
start the app, and use it with the keyboard and the mouse. Every change is tested that way
([tools/ssh](tools/ssh/test.sh)).

> Experimental. It works well enough to build a real terminal app, and it leans on Uno internals (see
> [How it works](#how-it-works)). Expect rough edges.

## Use it

Unico is an Uno runtime host, added the same way as the others: one line in the host builder.

**A new app** from the template that comes inside the package:

```bash
dotnet new install Unico::*-*
```

```bash
dotnet new unico -n MyApp
```

```bash
dotnet run --project MyApp
```

**In an existing Uno app** (the `unoapp` template, `Platforms/Desktop/Program.cs`), add the package and put
`UseConsole` first in the chain. The first supported host wins, so give it a condition:

```bash
dotnet add package Unico --prerelease
```

```csharp
var host = UnoPlatformHostBuilder.Create()
    .App(() => new App())
    .UseConsole(console => console.When(() => args.Contains("--console")))
    .UseX11()
    .UseLinuxFrameBuffer()
    .UseMacOS()
    .UseWin32()
    .Build();

host.Run();
```

`myapp` opens a window as before; `myapp --console` draws the same XAML pages in the terminal, including over
SSH on a machine with no display. Unico needs Uno 7.0.65 exactly (Uno.Sdk 7.0.22 resolves to it).

**In a console-only app**, a plain console project is enough:

```bash
dotnet new console -n MyApp && cd MyApp
dotnet add package Unico --prerelease
```

```csharp
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Uno.UI.Hosting;

UnoPlatformHostBuilder.Create().App(() => new App()).UseConsole().Build().Run();

class App : Application
{
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = new Window { Content = new TextBlock { Text = "Hello from XAML, in a terminal" } };
        window.Activate();
    }
}
```

There is no separate Uno reference to add: the Unico package depends on Uno Platform (`Uno.WinUI` and its
runtime) and brings it in, along with the build settings that turn a plain console project into an Uno head.
`Microsoft.UI.Xaml` in the code above *is* Uno: it is Uno's implementation of the WinUI API.

### A code editor, with the mouse

![Unico Code: a file tree, tabs and a syntax-coloured editor in a terminal](docs/code.gif)

`samples/Unico.Code` is a small code editor: a file tree, tabs, syntax colours, a status bar. Click a folder or a
file, click in the text to place the caret, scroll with the wheel, type, Ctrl+S to save. It is ordinary WinUI:
`Grid`, `Border`, `TextBlock` with coloured `Run`s, `PointerPressed`, `PointerWheelChanged`, `KeyDown`,
`CharacterReceived`.

```bash
dotnet run --project samples/Unico.Code -- --dir path/to/a/folder
```

### Stock controls

The console host adds a small console theme, so the common controls work without any styling: a `Button` is a
coloured bar, a `CheckBox` is `[x]`, a `RadioButton` is `(•)`, a `ToggleSwitch` is `[ on]`, and `TextBox`,
`ProgressBar` and `Slider` are one row tall. Tab moves between them, Space or Enter activates, and the focused
control changes colour. `samples/Unico.Gallery` shows them all. A style your app defines for one of these
controls wins over the console theme.

Controls without a console template yet (`ComboBox`, list selection, date pickers and so on) still use Fluent's
one-pixel lines, which are thinner than a cell: they work, but look bare.

One character cell is 8×16 layout units, so a one-cell border is `new Thickness(8, 16, 8, 16)`.
`FontFamily = "Block"` gives two-row block letters for titles.

For tests and recordings, start the app with `await UnicoHost.RunAsync(() => new App(), args)` instead; it accepts
`--dump [--size 100x30] [--keys "text\n"] [--seconds 8] [--record dir]`: it runs without a screen, types the
keys, and prints the final screen as text.

## The sample: Unico Agent

`samples/Unico.Agent` is a small coding-assistant UI: transcript, tool calls, diff view, spinner, a pulsing
input box, all ordinary WinUI controls.

```bash
dotnet run --project samples/Unico.Agent
```

With no configuration it plays a scripted demo. To talk to a real model, point it at any OpenAI-compatible
`/chat/completions` endpoint (OpenAI, DeepSeek, a LiteLLM or Ollama gateway):

```bash
export UNICO_BASE_URL=https://api.deepseek.com/v1   # default: https://api.openai.com/v1
export UNICO_API_KEY=...                            # OPENAI_API_KEY also works
export UNICO_MODEL=deepseek-chat                    # default: gpt-4o-mini
dotnet run --project samples/Unico.Agent
```

The agent has two read-only tools, `list_files` and `read_file`, confined to the directory it was started in.

It also paints. `/paint` is an animated night sky; `/places` is four animated paintings of El Salvador
(Izalco, Coatepeque, Suchitoto, El Tunco). Each is plain maths written into a `WriteableBitmap` and shown by an
`Image`, which Unico draws with half-block characters.

![Four places in El Salvador](docs/places.gif)

The same app also runs through Uno's normal renderer (`--window` on macOS). Only `Themes/Theme.cs` knows whether
it is on cells or pixels:

![The same app as pixels](docs/pixels-agent.png)

## How it works

Uno has a pluggable drawing backend. Unico supplies:

- a font whose every glyph is one cell wide, so XAML layout lands on the character grid;
- a drawing session that turns fills into background colours, borders into box-drawing characters, text into
  characters and images into half blocks;
- a host, derived from Uno's headless host, that feeds terminal keys in and writes changed rows out as ANSI.

What a terminal can show, it shows: bold, italic, underline and strikethrough, 24-bit colour, opacity (blended
into the cell colour), linear and radial gradients (one colour per cell), images (two stacked pixels per cell),
East Asian wide characters and emoji, including flags and joined ones (👩‍💻). The mouse works: click, drag and wheel. Pasted text arrives as typing.

Small shapes such as icons are drawn with braille dots (eight samples for each cell), and the common characters of the
Segoe icon font become ordinary ones (✕ ⚙ ⌕). Letter spacing never splits a word.

Whatever the app prints while it runs (log lines, `Console.WriteLine`) is kept off the screen and shown after it
exits; `UNICO_LOG=file` keeps it in a file instead, to follow from another terminal. A crash gives the terminal
back before the error is printed. On Windows the app draws on a console screen buffer of its own, so that
output lands in the shell's buffer and is there after exit; keys, the mouse and paste work in Windows Terminal
and the classic console (checked in CI on a real console; not on a Windows desktop by hand).

Drop-downs, menus, tool tips and dialogs open over the page as boxes with a frame; their see-through "acrylic"
background becomes a solid colour. Rows of lists, drop-downs and menus are one line each. `dotnet run --project
samples/Unico.Gallery -- --more` shows them.

Mouse: left and right buttons, the wheel (with Shift it scrolls sideways), and moves, so controls show their
"pointer over" look. Text pasted into the terminal goes in as one paste, line breaks included. Copy in the app also
puts the text on the clipboard of the computer the terminal runs on, through SSH too, on terminals that know the
"OSC 52" code (iTerm2, kitty, WezTerm, Windows Terminal, xterm; not Terminal.app). Ctrl+C copies; twice within a
second ends the app. On a Mac, Ctrl stands for Command in text boxes.

Colours are 24-bit. Apple's Terminal gets the 256-colour palette and the Linux text console 16 colours, by
themselves; `UNICO_COLORS=256` (or `16`, or `24`) sets it by hand, for a terminal that shows wrong colours.

Known limits: one text size; an emoji built from several code points (a flag, a family) is sent as one character,
and a terminal that cannot join it shows its parts; a hairline border is framed only around boxes of three
rows or more.

**Pixel mode (experimental).** `UseConsole(c => c.Pixels())` lets Uno draw the app as it does in a window, with Skia,
real fonts and the Fluent theme, and shows that picture with half blocks: one cell is one pixel wide and two tall.
Every control then looks as designed, but a 200 by 70 terminal is only 200 by 140 pixels, so text cannot be read
([what it looks like](docs/pixels.png)). It is there for pictures and charts, and as a way to compare. Keys and the
mouse work as in cell mode.

**The hack you should know about.** The host needs Uno interfaces that are internal. Unico is compiled against
them with a publicizer, and the runtime is told to allow it (`IgnoresAccessChecksTo`). Uno gives no promise about
those interfaces, so each Unico build goes with one exact Uno version (currently 7.0.65). A weekly job tries each new Uno
release on a branch and opens an issue with the result ([follow-uno](.github/workflows/follow-uno.yml)). The clean fix is for Uno
to make the host interfaces public, or for this host to live in Uno itself. Until version 0.2 the DLL borrowed
the name `Uno.UI.Runtime.Headless` instead; it is now simply `Unico.dll`.

## Tested with a real app

[Uno Chefs](https://github.com/unoplatform/uno.chefs), Uno's own sample with Material styles, navigation and
images, runs in the terminal with one package reference and one line (`.UseConsole(c => c.When(() =>
args.Contains("--console")))`): welcome, login, home, recipe, search, favorites and the profile panel all draw and
answer the mouse and keyboard, and so do the recipe tabs, the nutrition chart and the step-by-step cooking page.
The map page draws too (tiles and pins as half blocks), and so does the video on the cooking page. Drop shadows are
left out on purpose.

Video: a `MediaPlayerElement` plays in the terminal when `ffmpeg` and `ffprobe` are on the PATH. They decode the
file to frames as large as the player's cells, twelve a second; play, pause, seeking and the progress bar work, and
`ffplay` adds the sound when the app is not reached over SSH. Without ffmpeg the player reports a failed source.
`Unico.Gallery --video film.mp4` shows it.

Icon fonts an app ships (Font Awesome, Material Icons) are read from the font file: an icon that has no ordinary
character is drawn from its outline in braille dots, two cells wide. Small, but the real shape.

`UNICO_TRACE_CELL=col,row` writes, to the log, every drawing call that touches that cell and what the cell ends up as:
the way to find out why something looks wrong.

`tools/shot.py` is how that was looked at: it runs any terminal app in a pseudo-terminal, sends keys and clicks,
and saves pictures of the screen.

```bash
python3 tools/shot.py out 140x44 "wait:9 click:105,41 wait:3 shot:login" dotnet Chefs.dll --console
```

## Build

```bash
dotnet build samples/Unico.Agent
dotnet pack src/Unico -c Release -o artifacts
```

To publish, run the `ci` workflow from the Actions tab with a version, or push a tag `v1.2.3`. It signs in to NuGet
with trusted publishing (repo variable `NUGET_USER`), so no API key is stored.

## License

Apache-2.0. `src/Unico/Host` is derived from Uno Platform; see [NOTICE](NOTICE).

Films, posts and articles about Unico: [docs/press](docs/press/README.md). How the films are made: [marketing](marketing/README.md).
