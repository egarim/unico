# How Unico draws a WinUI app with characters

*For developers. What it does, and what is still a hack.*

## Uno already separates what from how

An Uno app builds a visual tree, lays it out, and hands a list of drawing commands to a drawing backend: fill this
rectangle, draw this run of glyphs, clip here. On the desktop that backend is Skia.

Unico is another backend for the same commands. It paints into a grid of cells instead of a bitmap:

| The app draws | The terminal shows |
| --- | --- |
| Text | characters |
| A fill | a background colour |
| A border | box lines: `┌─┐` |
| A hairline under text | the underline attribute |
| A gradient | one colour per cell |
| An image | half blocks `▀`: two stacked pixels per cell |

## The trick that makes layout work

One cell is 8 by 16 layout units. Unico gives Uno a font in which every glyph is exactly one cell wide and one cell
tall, and in which the glyph number *is* the character. Uno then measures and wraps text in whole cells without
knowing it, and when the glyphs come back to be drawn, the backend reads the characters straight out of them.

Wide characters take two cells. Characters above U+FFFF, which do not fit a 16-bit glyph number, get a private
number and are turned back when the screen is written.

## Input

Keys come from `Console.ReadKey` and go into Uno as key events, at the same place where Uno's Linux framebuffer
host feeds them. Mouse reports from the terminal (the "SGR" format) become pointer events at the centre of the
cell. From there on it is plain WinUI: `PointerPressed`, `KeyDown`, `CharacterReceived`, focus and Tab order.

## A theme, because one pixel is not a cell

Fluent draws controls with one-pixel lines and icon-font glyphs. Neither survives on a grid of characters. The
host adds a small console theme with cell-sized templates for the common controls. A style of your own wins.

## What is still a hack

The host needs a few Uno interfaces that are internal. Unico reaches them by borrowing the assembly name of Uno's
own headless host, which Uno already trusts. Two results:

- Unico works with **one exact Uno version** (7.0.65 today).
- It cannot be used together with Uno's own headless host package.

The clean fix is for this host to live in Uno itself, or for those interfaces to become public.

## What is not there yet

No hover. No mouse in the classic Windows console. Controls without a console template (combo boxes, lists with
selection, date pickers) work but look bare. One text size. The editor sample has no selection, undo or find.

## How it is tested

Every change builds on Linux, macOS and Windows and runs the samples with scripted keys and clicks. On Linux it
also starts a container with no display, logs in over real SSH, and clicks a button there.

The code: [github.com/egarim/unico](https://github.com/egarim/unico).
