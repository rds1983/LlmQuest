# Architecture

## Solution Layout

- `Source/LlmQuest` — the game executable (`net10.0`, MonoGame DesktopGL, `WinExe`).
- `Source/LlmQuest.Tests` — xUnit test project referencing the game project.
- `Source/LlmQuest.slnx` — solution file.

## Technology Stack

- .NET 10 / C#.
- MonoGame.Framework.DesktopGL 3.8.6.1 — rendering, input, audio.
- Myra 1.6.8 — UI. Pulls in XNAssets 0.8.9 (asset loading) and FontStashSharp 1.6.2 (font rendering) as transitive dependencies.

## Runtime

- `Program.Main` creates `LlmQuestGame` and calls `Run()`.
- `LlmQuestGame` is a MonoGame `Game`: it opens a 1280x720 resizable window titled `GameInfo.Title` (`LLM Quest`) with a visible mouse cursor.
- `LoadContent` initializes Myra (`MyraEnvironment.Game = this`) and creates the root `Desktop`; `Draw` clears the screen and calls `Desktop.Render()`.
- Window resizing updates the `GraphicsDeviceManager` backbuffer to match `Window.ClientBounds`.
- `Esc` exits the game.

## Assets

- `Source/LlmQuest/Assets/**/*` is copied next to the built executable (`CopyToOutputDirectory=PreserveNewest`); runtime paths are resolved relative to the output directory.
- `Assets/Binary/<Type>/` holds binary assets, one subfolder per type (currently `Images`, `Sounds`, `Music`, `Fonts`).
- `Assets/Json/<Type>/` holds JSON game data, one subfolder per type (currently `Locations`, `Items`, `Quests`, `Mechanics`, `Monsters`).

## Testing

- xUnit tests live in `Source/LlmQuest.Tests`.

```sh
dotnet build Source/LlmQuest.slnx
dotnet test Source/LlmQuest.slnx
dotnet run --project Source/LlmQuest
```
