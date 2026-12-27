# Unico

**Uno + console.** A console head for [Uno Platform](https://platform.uno): the same WinUI/XAML app that
runs on Windows, macOS, Linux, the web and phones, drawn in a terminal with character cells and 24-bit colour.

![Unico Agent talking to a model](docs/agent-live.gif)

> Experimental. It works well enough to build a real terminal app, and it leans on Uno internals (see
> [How it works](#how-it-works)). Expect rough edges.

## Use it

```bash
dotnet new console -n MyApp && cd MyApp
dotnet add package Unico --prerelease
```

```csharp
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Unico;

await UnicoHost.RunAsync(() => new App(), args);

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

One character cell is 8×16 layout units, so a one-cell border is `new Thickness(8, 16, 8, 16)`.
`FontFamily = "Block"` gives two-row block letters for titles.

For tests and recordings, any Unico app also accepts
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

Known limits: no mouse or paste, no wide characters or emoji, no bold or underline, borders thinner than half
a cell are dropped, gradients and opacity are ignored.

**The hack you should know about.** The host needs Uno interfaces that are internal, so the Unico assembly is
named `Uno.UI.Runtime.Headless` to receive Uno's `InternalsVisibleTo` grant. Consequences: Unico is pinned to
one exact Uno version (currently 7.0.65) and cannot be referenced together with `Uno.WinUI.Runtime.Headless`.
The clean fix is for this host to live in Uno itself, or for Uno to make those interfaces public.

## Build

```bash
dotnet build samples/Unico.Agent
dotnet pack src/Unico -c Release -o artifacts
```

Pushing a tag `v1.2.3` publishes `Unico 1.2.3` to NuGet (see `.github/workflows/ci.yml`).

## License

Apache-2.0. `src/Unico/Host` is derived from Uno Platform; see [NOTICE](NOTICE).
