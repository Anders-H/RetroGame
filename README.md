# RetroGame
Support classes for creating retro games using MonoGame.

The library and all demos and tests target .NET Framework 4.8. They use SDK-style projects and MonoGame 3.8.0.1641, whose packages include .NET Framework assemblies.

## Getting started
1. Install Visual Studio 2022 17.8 or newer with .NET desktop development and the .NET Framework 4.8 targeting pack, or use a .NET 8 or newer SDK for command-line builds on Windows.

2. Create an SDK-style project targeting net48. Modern C# syntax is enabled with C# 12; this is a compiler requirement and does not change the application's .NET Framework runtime.

3. Reference RetroGame and MonoGame.Framework.WindowsDX 3.8.0.1641 (used by the demos), or MonoGame.Framework.DesktopGL 3.8.0.1641 (used by the graphics tests). Choose one MonoGame backend per application. NuGet packaging of RetroGame is not yet available.

4. As shown in included examples, your game should inherit the `RetroGame` class in the RetroGame library and override the `LoadContent` method to load content and set startscene.

5. Select a scene by assigning a value to the `CurrentScene` property. Assigning a different instance calls its `BeginScene()` immediately after assignment; reassigning the same instance does nothing. Scene ticks are retained when reselected; use `ResetTicks()` to restart them.

6. Scenes should inherit the `Scene` class and override methods `Update` and `Draw`.

The `Update` method must call its base method for auto updating to occur: `base.Update(gameTime, ticks);`

The `Draw` method must call its base method for auto drawing to occur: `base.Draw(gameTime, ticks, spriteBatch);`

## Rendering and loading

The built-in C64 font, including Swedish characters, is embedded in RetroGame.dll. Text rendering loads it automatically on first use; client projects need no font files, content pipeline entries, or font initialization. One texture is reused per graphics device and disposed with that device.

The logical resolution uses point sampling and scales to fit the back buffer while preserving its aspect ratio. Fullscreen uses the current desktop resolution. Set `Border = true` to reserve a margin of about 5% on each side; `BorderColor` controls the surrounding color.

A `ContentLoaderScene` can display an optional `LoadingTexture`. Load and assign it in the scene constructor, for example `LoadingTexture = parent.Content.Load<Texture2D>("floppy");`. The scene does not load or dispose that texture itself.

## High scores

`HighScoreList` implements `ISceneActor`. Register it with `AddToAutoUpdate(highScores)` for scrolling and blinking, and optionally `AddToAutoDraw(highScores)` for drawing. Existing manual calls to `Draw` still work, but drawing no longer advances animations.

The list retains the best 15 scores. New scores precede existing entries with equal points. `TryAdd(score, name)` returns whether the score qualified; `Add` and `AddNew` remain available. `BeginEdit` edits the new entry and does not start editing if the score fails to qualify. `GetStrings()` returns a copy; rendering uses strings cached when entries change.

## Textures and tilemaps

`RetroTexture.GetCellBounds(index)` resolves cells across every row of an atlas. `PlotCell` requires a bitmap matching the cell size and transfers only that cell; fully transparent pixels preserve existing texture pixels. `CollisionSprite` uses its selected cell for both drawing and collisions and remains a non-animated sprite.

Tilemaps support both scrolling directions and speeds greater than a tile per update, preserving pixel remainders. `Repeat` wraps indices in both directions; without it the map can scroll offscreen. A tileset may have multiple atlas rows; tile size should match texture cell size.

## Tests

Run `dotnet test RetroGame.Tests/RetroGame.Tests.csproj`. The suite includes logic regressions and a graphics integration test that creates a MonoGame DesktopGL device without starting the interactive game loop. The graphics tests require a working OpenGL environment and run sequentially in the shared Graphics test collection to avoid concurrent SDL window/device creation. Shadow copying is disabled in xunit.runner.json so native SDL/OpenAL libraries are resolved beside the test assembly.

## Games

 - [Secret Agent Man](https://github.com/Anders-H/Secret-Agent-Man)

## Robustness and ownership

Actors added to a scene during an update or draw are first called on the next pass of that kind. Batch additions and removals requested during an update or draw are applied in order after the pass; new sprites can be drawn that frame but start updating on the next update. Removing from an empty batch does nothing.

Text append delays and cyclic animation delays must be positive. Unsupported text characters render as question marks. Cyclic sprites copy and validate their animation cells. Tilemaps require a non-null texture, positive display dimensions, tile dimensions matching the atlas cells, and valid tile indices; use null to clear a tile.

Use `game.TryScreenToLogical(mouse.Location, out var logical)` for mouse input with scaling, fullscreen or borders. It returns false for positions outside the rendered game image. MouseDemo shows its use.

Textures returned by `RetroTexture.LoadContent` belong to the caller and must be disposed. The source texture remains owned by the content manager. Texture copies require matching dimensions, and failed content loads dispose their partially created destination.

## Building for .NET Framework 4.8

Run `dotnet build RetroGame.sln -c Release` and `dotnet test RetroGame.Tests/RetroGame.Tests.csproj -c Release` on Windows. The solution includes all 14 projects, including VideoDemo. Build outputs are under each project's `bin/Release/net48` folder. Running the applications requires .NET Framework 4.8.

Content projects use MonoGame.Content.Builder.Task 3.8.0.1641 and explicit .mgcb references. The builder is bundled in that NuGet package, so dotnet-tool manifests are not required. Directory.Build.targets runs the legacy MGCB build tool with major runtime roll-forward on the installed modern .NET runtime; the applications themselves still target net48. To force a fresh content build, use `dotnet build RetroGame.sln -c Release -p:MonoGameMGCBAdditionalArguments=/rebuild`.

VideoDemo uses WindowsDX because MonoGame 3.8.0 DesktopGL does not provide Video or VideoPlayer. Content platform settings match the runtime backend. Legacy packages.config files have been removed; PackageReference is the source of package dependencies.

The hidden startup checks cover demo initialization and the editor's resource loading. VideoDemo playback still needs a visible desktop check; a hidden window does not verify video rendering. The demo starts playback after graphics initialization and uses the existing SpriteBatch, waiting for the first decoded frame.
