# Everything for the press and for posting

The films are public on YouTube (table below). The articles, the posts and the press release have not been posted or
sent. The order and the words for each post are in [posts.md](posts.md).

| | |
| --- | --- |
| [article-1-launch.md](article-1-launch.md) | For everybody: why, and what it does |
| [article-2-how-it-works.md](article-2-how-it-works.md) | For developers: how it draws, and what is still a hack |
| [press-release.md](press-release.md) | Needs a quote, a city and a contact address |
| [posts.md](posts.md) | Posts, film descriptions, text for people who cannot see the pictures |
| [posts.es.md](posts.es.md) | The same in Spanish |
| [chapters.md](chapters.md) | YouTube chapters for the movie |
| `artifacts/films/` | The films, not in git. How they are made: [marketing](../../marketing/README.md) |

**Before the first post:** check that `dotnet add package Unico --prerelease` works on another computer.

## The films

| Film | Address |
| --- | --- |
| All of them (playlist) | https://www.youtube.com/playlist?list=PLIGkn5WKAdLw |
| The movie, 1:54 | https://youtu.be/1o--Gknvck4 |
| The opening, 1:04 | https://youtu.be/LdA013obAE4 |
| The opening, upright | https://youtube.com/shorts/Gd1-uEgyQ5w |
| SSH into your Uno app | https://youtube.com/shorts/qLrzDqROWfw |
| A code editor in a terminal | https://youtube.com/shorts/FmmqT6Y_orE |
| One line: UseConsole() | https://youtube.com/shorts/bGGPJCBOwkc |
| Agents live in the terminal | https://youtube.com/shorts/z38DIaZyeNY |
| El Salvador, painted in a terminal | https://youtube.com/shorts/iG-j66hnGWY |

In Spanish (the opening has no words and is shared):

| Film | Address |
| --- | --- |
| All of them (playlist) | https://www.youtube.com/playlist?list=PLIcuD-TzQVaY |
| The movie, 2:05 | https://youtu.be/Bzbg9KWqKPo |
| SSH into your Uno app | https://youtube.com/shorts/CyhnC0ZBI3c |
| A code editor in a terminal | https://youtube.com/shorts/5TYMnaB6YmE |
| One line: UseConsole() | https://youtube.com/shorts/mlmCvR7z-VI |
| Agents live in the terminal | https://youtube.com/shorts/G_gc42oWxmE |
| El Salvador, painted in a terminal | https://youtube.com/shorts/S3uuYy0AWPo |

**When you write your own text**, keep these true:

- Unico is an **early preview** and an experiment. It is open source (Apache-2.0).
- **Thank the Uno Platform team.** They did the heavy multi-platform architecture; Unico just adds a new head. Do not
  write "not made or endorsed by Uno Platform"; never say or imply that Uno Platform made it or endorses it either.
- Miguel de Icaza's gui.cs (today Terminal.Gui) was an **inspiration**. He has nothing to do with Unico.
- The films use **scripted keys and mouse**. The voice is the author's, made with a voice model. The agent in the films is a scripted demo.
- Tested in real terminals on **Linux and macOS**, and over SSH. On Windows only the automated check runs so far,
  and the mouse does not work in the classic Windows console.
