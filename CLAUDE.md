# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Battleship is a game for Windows, played against the computer. It uses MonoGame (DesktopGL) on .NET 10. All UI text is in English. The repo folder is still called `zeeslag` (the original Dutch name); everything else is named `Battleship`.

## Commands

```
dotnet build Battleship.slnx
dotnet run --project src/Battleship.Game
dotnet test
dotnet test --filter "FullyQualifiedName~BoardTests"          # one test class
dotnet test --filter "FullyQualifiedName~AiTests.Match_AlternatesTurnsAndDetectsWinner"
dotnet build installer -c Release     # publishes self-contained + builds artifacts/installer/BattleshipSetup.msi
```

The MonoGame content pipeline (MGCB, a local dotnet tool in `src/Battleship.Game/.config`) runs as part of the build. It compiles `Content/Content.mgcb`. A rebuild fails while the game is running, because the exe is locked. The game assembly is called `Battleship` (`Battleship.exe`); the project and namespace are `Battleship.Game`.

## Installer

`installer/` is a WiX 5 SDK project (`WixToolset.Sdk/5.0.2`, NuGet only, so nothing needs installing). It is deliberately left out of `Battleship.slnx`. Its `PublishGame` target first runs `dotnet publish` (Release, win-x64, self-contained) into `artifacts/publish/`, and `Package.wxs` then picks up that whole folder with `<Files Include="$(var.PublishDir)**">`. It is a per-machine install in Program Files, with Start menu and desktop shortcuts, the `WixUI_InstallDir` wizard (licence text in `License.rtf`) and a "Launch Battleship" checkbox. For a new release, raise `Version` in both `Package.wxs` and `Battleship.Game.csproj`, and never change `UpgradeCode`. `artifacts/` is in `.gitignore`.

## Architecture

- **`src/Battleship.Core`**: all game rules. It has no MonoGame dependency and is the only project with tests.
  - `Board` (10×10) handles placement (within the board, no overlap; touching ships is allowed), `Fire` → `ShotResult`, and `AllSunk`.
  - `Match` holds one game: the human board, a randomly placed computer board, the AI, alternating turns and the winner. It is called `Match` because `Game` clashes with MonoGame.
  - `AI/Ai.cs` has `IComputerPlayer` (`ChooseShot` / `Report`) and three difficulties via `AiFactory`: `EasyAi` (random), `NormalAi` (checkerboard hunt plus targeting along hits) and `HardAi` (probability heatmap over the remaining ships). `AiBase` keeps the AI's knowledge of the board. Like the human player, the AI learns the cells of a ship once it is sunk.
  - `HighScoreTable` is the top 10 of wins: fewest shots first, then the harder difficulty, then the earlier date. It is stored as JSON. `Storage` gives the paths: `%LOCALAPPDATA%\Battleship\highscores.json` and `settings.json`.
- **`src/Battleship.Game`**: the MonoGame front end.
  - `BattleshipGame` holds shared services (`Gfx`, `Sfx`, `Music`, `Settings`, `HighScores`, `Input`, `Rng`, `Time`) and the current `Scene`, which it switches with `SwitchTo`. Scene flow: `MenuScene` → `PlacementScene` → `BattleScene`. From the battle, a win goes to `VictoryScene` (fireworks, name entry, table) and a loss shows an overlay inside `BattleScene`. `MenuScene` also leads to `HighScoresScene`.
  - The sound and music toggle buttons are owned by `BattleshipGame` and drawn on top of every scene, in the top-right corner (virtual area x ≥ 838, y ≤ 40). Keep that area free in scenes. A click on a toggle is swallowed with `Input.ConsumeClick()`.
  - Text entry: `Window.TextInput` → `Input.OnTextInput` → `Input.TypedText` (this frame's characters). Backspace and Enter are read with `KeyPressed`.
  - Everything is drawn in code. `Gfx` builds a pixel texture and circle/ring textures and provides FillRect, rounded rects and text. `BoardView` handles one board and `HighScoreView` draws the table. There are no image or audio assets; the only content is the three Arial `.spritefont` files in `Content/Fonts`. Their `CharacterRegions` cover ASCII plus Latin-1 (160–255) and —. Any other character renders as `?`, which is why `Input` filters typed text to those ranges.
  - Scenes draw in **virtual coordinates of 1100×650**. The window scale is `BattleshipGame.FontScale` (1.8), reduced automatically to fit smaller screens (`Scale`). `Gfx.Begin` multiplies in `Scale`, and `Input.MousePos` maps the mouse back to virtual coordinates. The `.spritefont` sizes are FontScale × the intended size and `Gfx.Text` draws at 1/FontScale, so text is sharp at full scale. Measure text with `Gfx.Measure`, not `SpriteFont.MeasureString`. If you change FontScale, adjust the font sizes too.
  - `Sfx` (splash, explosion, "blub blub blub" bubbles when a ship sinks, firework) and `Music` are synthesised as PCM at startup. `Music` is a sea-shanty waltz in G major (3/4, 16 bars, ~27 s; the score is in `Music.Melody`/`Progression`): Karplus-Strong guitar plays oom-pah-pah, an additive accordion plays the tune, and waves and a Schroeder reverb are added. Note tails wrap around the end of the buffer and the reverb runs over two passes, so the loop is seamless. Both are silently disabled when there is no audio device.
  - The warship on the menu comes from `ShipArt`: polygons and circles in a 400Ã170 design box (waterline y=140), rasterised once into `Gfx.Ship` with 3Ã3 supersampling. `MenuScene.ShipPoint` maps design coordinates to the screen, including the rocking (used for the funnel smoke and the bow wave).
  - Use `Gfx.Inflate(rect, dx, dy)`: MonoGame's `Rectangle.Inflate` is a void instance method.
  - `Gfx.FillRoundedRect` draws overlapping pieces, so use opaque colours only. Semi-transparent colours are premultiplied (`Color.X * alpha`).
  - Inside namespace `Battleship.Game`, `Game` refers to the namespace. Write the MonoGame base class out in full as `Microsoft.Xna.Framework.Game`.
