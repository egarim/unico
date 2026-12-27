# Everything for the press and for posting

Nothing here has been posted or sent. The order and the words for each post are in [posts.md](posts.md).

| | |
| --- | --- |
| [article-1-launch.md](article-1-launch.md) | For everybody: why, and what it does |
| [article-2-how-it-works.md](article-2-how-it-works.md) | For developers: how it draws, and what is still a hack |
| [press-release.md](press-release.md) | Needs a quote, a city and a contact address |
| [posts.md](posts.md) | Posts, film descriptions, text for people who cannot see the pictures |
| [posts.es.md](posts.es.md) | The same in Spanish |
| [chapters.md](chapters.md) | YouTube chapters for the movie |
| `artifacts/films/` | The films, not in git. How they are made: [marketing](../../marketing/README.md) |

**Before the first post:** check that `dotnet add package Unico --prerelease` works on another computer, make the
narration with the voice you want, and put the films at a public address.

**When you write your own text**, keep these true:

- Unico is an **early preview** and an experiment. It is open source (Apache-2.0).
- It is **not made or endorsed by Uno Platform**. It builds on Uno Platform, which is their work.
- Miguel de Icaza's gui.cs (today Terminal.Gui) was an **inspiration**. He has nothing to do with Unico.
- The films use **scripted keys and mouse** and a **computer voice**. The agent in the films is a scripted demo.
- Tested in real terminals on **Linux and macOS**, and over SSH. On Windows only the automated check runs so far,
  and the mouse does not work in the classic Windows console.
