# Posts and film descriptions

Nothing has been posted yet. The shorts are upright (1080x1920), the movie is wide (1920x1080); all have the words
burned in, so they work without sound.
Say in every film description: *Early preview. Scripted keys and mouse, real terminal output. Nothing is sped up.*

## Order

| Day | Film | Where | Words |
| --- | --- | --- | --- |
| 1 | `movie` | YouTube, LinkedIn, blog | Terminal apps are back. What if your Uno app could run there too? |
| 2 | `short-ssh` | all | You can SSH into your Uno app. |
| 3 | `short-code` | all, r/dotnet | A code editor in a terminal. It is a WinUI app. |
| 4 | `short-line` | all | One line: `.UseConsole()` |
| 5 | `short-agent` | all | Agents live in the terminal. Now your Uno app can too. |
| 6 | `short-paint` | all | El Salvador, painted by a XAML app in a terminal. |

YouTube chapters: [chapters.md](chapters.md). Spanish: [posts.es.md](posts.es.md). The rules for your own words are
in the [README](README.md).

## Launch post, X / Bluesky / Mastodon

> Terminal apps are back. Coding agents live there.
> So over the holidays I asked: what if an Uno Platform app could run there too?
>
> Unico: a console head for Uno. One line, `.UseConsole()`.
> Same app, drawn with characters. Yes, you can SSH into it.
>
> Early preview, open source.
> #UnoPlatform #dotnet #tui

## Launch post, LinkedIn

> **You can SSH into your Uno app.**
>
> Terminal apps are back: it is where coding agents live now, and people expect real interfaces there again.
> Over the holidays I tried something. What if an Uno Platform app, the same XAML and the same controls, could be
> drawn in a terminal?
>
> It can. Unico is a console head for Uno Platform:
>
> - one line in the host builder: `.UseConsole()`
> - stock WinUI controls, with keyboard and mouse
> - a code editor sample in about 300 lines of WinUI code
> - it runs over SSH, on a server with no screen
>
> Miguel de Icaza's gui.cs showed years ago that .NET belongs in the terminal. This is an experiment in that
> spirit, starting from the toolkit we already use.
>
> It is an early preview, it is open source, and it is on NuGet: `dotnet add package Unico --prerelease`
>
> Thanks to the Uno Platform team for the great work on the multi-platform architecture. They did the heavy lifting; we just added a new head.
>
> github.com/egarim/unico

## r/dotnet

**Title:** I made a console head for Uno Platform: WinUI controls drawn in a terminal, usable over SSH (early preview)

> Holiday project. Uno hands drawing commands to a backend; I wrote a backend that paints character cells instead
> of pixels. A font where every glyph is one cell makes layout come out in columns and rows.
>
> What works: stock controls with a small console theme, keyboard, mouse (click, drag, wheel), bold/italic/underline,
> wide characters, images as half blocks. There is a small code editor sample, and CI logs into a display-less
> container over SSH and clicks a button.
>
> What is a hack: it compiles against Uno's internal host interfaces (publicizer + IgnoresAccessChecksTo), so each
> build goes with one exact Uno version. Details in the README.
>
> `dotnet add package Unico --prerelease` · github.com/egarim/unico · Apache-2.0
>
> Thanks to the Uno Platform team for the great work on the multi-platform architecture. They did the heavy lifting; we just added a new head. Feedback welcome, especially from people who know Uno's hosts.

## Short posts for the shorts

| Film | Words |
| --- | --- |
| `short-ssh` | This server has no screen. I logged in with SSH and started an Uno app. Then I used it with the mouse. |
| `short-code` | A code editor, in a terminal. File tree, tabs, syntax colours. It is an Uno Platform app: about 300 lines of WinUI code. |
| `short-line` | `.UseConsole()` One line, and the stock WinUI controls show up in your terminal. |
| `short-agent` | Coding agents live in the terminal. This agent interface is XAML, drawn as characters. |
| `short-paint` | Izalco, Coatepeque, Suchitoto, El Tunco. Every picture is a WinUI visual tree, painted in a terminal. |

## Text for people who cannot see the pictures

| Film | Description |
| --- | --- |
| `movie` | A terminal window shows an app with buttons, check boxes and sliders made of characters. Then an agent interface, then a code editor with a file tree. Then a login to a Linux server over SSH, where the same editor starts and is used with a mouse. A diagram shows text becoming characters and borders becoming box lines. |
| `short-ssh` | A terminal logs in to a Linux server, prints an empty display variable, and starts an app. A code editor appears in the terminal; a pointer opens folders and a file, and a line is typed. |
| `short-code` | A code editor in a terminal: a pointer opens a folder and a C# file, scrolls, clicks into the text and types a comment. |
| `short-line` | Four lines of C# with `.UseConsole()` highlighted. Below, a terminal with a button, a check box, radio buttons, a switch, a text box and sliders, being clicked. |
| `short-agent` | A terminal app titled Unico Agent. A request is typed; the app shows tool calls and a red and green code change. |
| `short-paint` | Four blocky paintings in a terminal: a volcano at dusk, a crater lake with an island, a white church at night, a beach at sunset. |
