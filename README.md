# Sootline

**Race patched-up cargo craft through a dying industrial city, and settle every score you start.**

Sootline is a third-person combat hover racer for Windows. Eight craft, three laps, about three minutes. One to four players share one screen, or up to eight race over a network. It needs no account and collects no data.

**[Download the newest release](https://github.com/Gear-Box-Git/Sootline/releases/latest)** or see [all releases](https://github.com/Gear-Box-Git/Sootline/releases), with candidates for testing. Unpack the zip and start `Sootline.exe`. The game is not signed, so Windows may show a notice first. The `README.txt` in the zip explains it, and lists the controls.

![A red craft under burning lamps on High Main in the Stacks](docs/images/high-main.jpg)

| | |
|---|---|
| ![A white ring closes round the craft: a rocket from Vex is coming](docs/images/spillway.jpg) | ![A craft on the open water of the Sump at sunset](docs/images/burnoff.jpg) |
| Spillway: Vex has fired. Raise the shield when the ring closes. | Burnoff: the sea moves, and so does the way through. |

![Four players on one screen at The Coil](docs/images/four-players.jpg)

These are frames from the game, made smaller and nothing else. Software drew them on a machine without a graphics card.

## What is in it
- **Ten courses in three places.** The Stacks are fast and vertical. In the Works, a storm charges your craft and you pass the charge on. In the Sump, the sea itself is the road, and everybody's wake builds it up. The last race runs through all three.
- **Rivals who remember.** Seven drivers keep a score with you. Hit one often enough and a duel follows: one lap, and the loser hands over a part.
- **A season of sixteen nights,** with parts to win, buy and lose, and three endings.
- **Party nights for two to four,** with votes, debts, bets and duels. Players can share a keyboard.
- **Quick race, duel, time trial with ghosts, and practice.**
- **Comfort settings:** large text, fewer flashes, colour-safe signs, subtitles, driving help, and pad layouts for one hand.

## What you need
Windows 10 or 11, 64 bit, and a graphics card with Direct3D 12 or Vulkan. About 300 MB on the disk. A pad is best, a keyboard works.

The game has not been measured on a real graphics card yet. [Tell us how it runs](https://github.com/Gear-Box-Git/Sootline/issues).

## Build it
The tools run on Linux (Ubuntu 24.04) and make the Windows download there. You need Git 2.42 or newer, because this repository uses SHA-256 object names. For the same reason some tools that fetch from GitHub do not work with it.

```sh
git clone https://github.com/Gear-Box-Git/Sootline && cd Sootline
tools/setup.sh                                # .NET 10 SDK, Godot 4.7.2 and its export templates
dotnet test -c Release                        # the rules
tools/export.sh                               # build/Sootline-<version>-windows.zip, checked
```

To work on the game, open the folder `game` with the .NET edition of Godot 4.7.2, on Windows or Linux. Run `tools/setup.sh --art` first if you want pictures without a display, with `tools/shot.sh`, or the scripts that make the models and sounds.

`tools/walk.sh` plays the game through its own menus. A push to `main` or a pull request runs the tests, builds the zip and starts it on a clean Windows machine. A tag such as `v1.0.0` does the same and then makes the release.

## Where things are
| Path | What it is |
|---|---|
| `src/Sootline.Core` | Every rule, in plain C# without the engine: driving, water, rockets, rivals, grudges, season, saves. |
| `tests` | Tests of the rules. |
| `game` | The Godot project. It shows what the core decides. |
| `tools` | Build and test scripts, the race simulator, and the scripts that make all models, textures, sound and music. |
| `docs` | [Architecture](docs/ARCHITECTURE.md), [vision](docs/VISION.md), [courses](docs/COURSES.md), [balance](docs/BALANCE.md), [decisions](docs/DECISIONS.md), [status](docs/STATUS.md). |

## Credits and licences
Made with [Godot Engine](https://godotengine.org) and .NET. The fonts are Big Shoulders Stencil and Barlow Condensed. All models, textures, sound, music and writing are original. See [CREDITS.md](CREDITS.md) and the [changelog](CHANGELOG.md).

No licence has been chosen for Sootline's own code and content yet. Until the owner chooses one, the usual copyright rules apply.
