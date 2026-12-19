<div align="center">

# ⚓ Battleship

**The classic naval strategy game for Windows: sink the computer's fleet before it sinks yours.**

[![Download](https://img.shields.io/github/v/release/christianvanr/battleship?label=download&style=for-the-badge&color=ffc440)](https://github.com/christianvanr/battleship/releases/latest)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-1e4e8c?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-512bd4?style=for-the-badge)
![MonoGame](https://img.shields.io/badge/MonoGame-3.8-e73c00?style=for-the-badge)

![Main menu](docs/screenshots/menu.png)

</div>

## Download and play

1. Download **`BattleshipSetup.msi`** from the [latest release](https://github.com/christianvanr/battleship/releases/latest).
2. Run it and follow the installer. .NET is included, so you don't need to install anything else.
3. Start **Battleship** from the Start menu or the desktop shortcut.

> Windows SmartScreen may warn you because the installer isn't digitally signed. Click **More info → Run anyway**.

## Features

- 🚢 **Place your fleet** by hand or at random: five ships, from the Carrier (5) to the Destroyer (2)
- 🤖 **Three computer opponents**
  - **Easy** fires at random
  - **Normal** searches in a checkerboard pattern and hunts down a ship once it hits
  - **Hard** works out where your remaining ships are most likely to be (a probability heatmap)
- 💥 **Animated battles** with an animated sea, explosions, splashes, screen shake, and a *blub blub blub* when a ship goes down
- 🏆 **Victory screen and top 10 high scores**: fewest shots to sink the whole enemy fleet wins
- 🎵 **Sea-shanty background music**, plus sound and music toggles that are remembered between sessions
- 🎨 **No image or audio files**: all graphics, sound effects and music are generated in code

## Screenshots

| Place your fleet | Battle |
| :---: | :---: |
| ![Ship placement](docs/screenshots/placement.png) | ![Battle](docs/screenshots/battle.png) |
| **Victory!** | **High scores** |
| ![Victory screen](docs/screenshots/victory.png) | ![High scores](docs/screenshots/scores.png) |

## How to play

| Action | Control |
| --- | --- |
| Place a ship / pick it up again | Left click |
| Rotate the ship | Right click or **R** |
| Place all ships at random | **Random** button |
| Start the battle | **Start!** button or **Enter** |
| Fire at the enemy board | Left click on a cell |
| Back to the menu | **Esc** |

You and the computer take turns firing. Sink all five enemy ships to win. Your high scores and settings are saved in `%LOCALAPPDATA%\Battleship`.

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/Battleship.Game      # play
dotnet test                                    # run the tests
dotnet build installer -c Release              # build artifacts/installer/BattleshipSetup.msi
```

### Project layout

```
src/Battleship.Core      Game rules, AI opponents and high scores (no UI, fully tested)
src/Battleship.Game      MonoGame front end: scenes, drawing, sound and music
tests/                   xUnit tests for the board, AI and high scores
installer/               WiX 5 project that builds the MSI installer
```

The game draws in a virtual 1100×650 resolution and scales up to fit your screen. The warship on the main menu, the ships, the explosions and the fireworks are all drawn from code-generated shapes. The music is a small sea-shanty waltz synthesised at startup: a Karplus-Strong plucked guitar, an accordion melody and a touch of reverb.
