# You can SSH into your Uno app

*An early preview of Unico, a console head for Uno Platform.*

Terminal apps are back. A few years ago the terminal was where you typed commands and read logs. Today it is where
coding agents live, and people have got used to real interfaces there again: panels, diffs, progress, colour.

Over the holidays we asked a simple question: **what if an Uno Platform app could run there too?** The same app,
the same controls, the same code, with the terminal as one more place it can be drawn.

The answer is Unico. The name is Uno plus console.

## One line

Uno apps choose where they run with a host builder. Unico adds one more choice:

```csharp
var host = UnoPlatformHostBuilder.Create()
    .App(() => new App())
    .UseConsole(console => console.When(() => args.Contains("--console")))
    .UseX11().UseMacOS().UseWin32()
    .Build();
host.Run();
```

Start the app as before and it opens a window. Start it with `--console` and the same pages are drawn in the
terminal, with characters instead of pixels.

## What works

- **Stock controls.** Buttons, check boxes, radio buttons, switches, sliders, text boxes and progress bars get a
  small console theme, so they look right without any styling: a button is a coloured bar, a check box is `[x]`.
- **Keyboard and mouse.** Tab, Space and Enter work as on the desktop. So do clicks, drags and the wheel.
- **Text.** Bold, italic, underline, 24-bit colour, East Asian characters and emoji.
- **Pictures.** An image becomes half blocks, two stacked pixels in each cell. One of the samples paints four
  places in El Salvador this way.

## Three samples

- **Unico.Gallery** shows the stock controls.
- **Unico.Agent** is an interface for a coding agent: a prompt, tool calls, a diff. It can talk to any
  OpenAI-compatible API, or run a scripted demo.
- **Unico.Code** is a small code editor with a file tree, tabs and syntax colours. It is about three hundred lines
  of ordinary WinUI code, and it is used with the mouse.

## The part we like most

A terminal goes where a window cannot. Take a Linux server with no screen and no display server. Log in with SSH,
start your Uno app, and there it is: click a file, scroll, type.

We test exactly this on every change: a container with nothing but .NET and an SSH server, a real SSH session, a
mouse click and a key press.

## A conversation from 25 years ago

About 25 years ago I was building web applications with the first versions of Ajax. They were slow to draw and
refresh, with postbacks everywhere. In banking, where I worked, we were competing with console applications that drew
instantly.

Someone told me then: you are never going to win against a dumb terminal on an AS/400.

Now the same app can be drawn extremely fast as text. So I no longer have to win against the dumb terminal. The app
can be one.

## Where it comes from

Years ago Miguel de Icaza's gui.cs showed that .NET belongs in the terminal. Unico is a holiday experiment in that
spirit, with a different starting point: not a new toolkit for the terminal, but the toolkit you already use.

## Try it

```bash
dotnet add package Unico --prerelease
```

The code is at [github.com/egarim/unico](https://github.com/egarim/unico), under the Apache-2.0 licence.

Unico is an early preview, and it needs one exact Uno version for now. Thanks to the Uno Platform team for the great
work on the multi-platform architecture: they did the heavy lifting, Unico just adds a new head.
The [second article](article-2-how-it-works.md) explains why, and how it works.
