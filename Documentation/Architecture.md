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
- `LoadContent` initializes Myra (`MyraEnvironment.Game = this`, `MyraAssets.DefaultAssetManager`), creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, loads the first location from `<app>/Assets/Json/Locations/*.json`, loads its background texture through the asset manager, and creates the root `Desktop`.
- `Draw` clears to black, scales the background to fit the viewport while preserving aspect ratio (`ViewportFit.Fit`, letterboxed/pillarboxed), draws it with `SpriteBatch`, then calls `Desktop.Render()`.
- Window resizing updates the `GraphicsDeviceManager` backbuffer to match `Window.ClientBounds`; the background refits on the next frame.
- `Esc` exits the game.

## Data

- `Assets/Json/Locations/*.json` describe locations. Required fields: `id`, `name`, `background` (a path relative to `Assets/Binary`). `LocationLoader.LoadDirectory` loads them in file-path order, rejects missing fields and duplicate ids, and validates JSON at startup.
- Example:

  ```json
  {
    "id": "village-square",
    "name": "Village Square",
    "background": "Images/village-square.png"
  }
  ```

- See [MyraReference.md](MyraReference.md) for Myra, asset-manager, main-menu, and save/load patterns distilled from the `PathfinderQuest` reference project.

## Assets

- `Source/LlmQuest/Assets/**/*` is copied next to the built executable (`CopyToOutputDirectory=PreserveNewest`); runtime paths are resolved relative to the output directory.
- `Assets/Binary/<Type>/` holds binary assets loaded through XNAssets' `AssetManager` (root `Assets/Binary`), one subfolder per type (currently `Images`, `Sounds`, `Music`, `Fonts`).
- `Assets/Json/<Type>/` holds JSON game data, one subfolder per type (currently `Locations`, `Items`, `Quests`, `Mechanics`, `Monsters`).
- Asset licenses and attributions are tracked in `Licenses/Assets.md`.

## Testing

- xUnit tests live in `Source/LlmQuest.Tests`.

```sh
dotnet build Source/LlmQuest.slnx
dotnet test Source/LlmQuest.slnx
dotnet run --project Source/LlmQuest
```
