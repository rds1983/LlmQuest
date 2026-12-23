# Architecture

## Solution Layout

- `Source/LlmQuest` — the game executable (`net10.0`, MonoGame DesktopGL, `WinExe`).
- `Source/LlmQuest.Tests` — xUnit test project referencing the game project.
- `Source/LlmQuest.slnx` — solution file.

## Technology Stack

- .NET 10 / C#.
- MonoGame.Framework.DesktopGL 3.8.6.1 — rendering, input, audio.
- Myra 1.6.8 — UI. Pulls in XNAssets 0.8.9 (asset loading, also used directly via `AssetManager`) and FontStashSharp 1.6.2 (font rendering) as transitive dependencies.

## Runtime

- `Program.Main` creates `LlmQuestGame` and calls `Run()`.
- `LlmQuestGame` is a MonoGame `Game`: it opens a 1280x720 resizable window titled `GameInfo.Title` (`LLM Quest`) with a visible mouse cursor.
- `LoadContent` initializes Myra (`MyraEnvironment.Game = this`, `MyraAssets.DefaultAssetManager`), creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, loads the UI stylesheet into `Stylesheet.Current`, loads the first location from `<app>/Assets/Json/Locations/*.json`, loads its background texture through the asset manager, creates `AdventureState` (with the location name as the initial narration), and creates the root `Desktop` with `GameHud` as `Desktop.Root`.
- `Draw` clears to black, scales the background to fit the viewport while preserving aspect ratio (`ViewportFit.Fit`, letterboxed/pillarboxed), draws it with `SpriteBatch`, then calls `Desktop.Render()` to draw the HUD on top.
- Window resizing updates the `GraphicsDeviceManager` backbuffer to match `Window.ClientBounds`; the background refits and the HUD re-lays out on the next frame.
- `Esc` exits the game.

## UI

- Myra forms are authored as `.xmmp` files under `Source/LlmQuest/UI` and exported with the global `myra-export` tool:

  ```sh
  myra-export Source\LlmQuest\UI\GameHud.xmmp
  ```

  It writes `<Form>.Generated.cs` (`BuildUI()` + private fields). Handlers and logic live in the handwritten `<Form>.cs` partial. Never edit `*.Generated.cs` by hand — edit the `.xmmp` and re-export.
- Styling comes from `Assets/Binary/UI/styles.xmms` (loaded into `Stylesheet.Current`), which uses `Fonts/VT323-Regular.ttf` (SIL OFL 1.1) and `Atlases/UI/ui-atlas.xmat`. UI atlas sources live in `Assets/Source/Images/UI/` (not copied to the output) and are packed with the global `myratexpack` tool:

  ```sh
  myratexpack Source\LlmQuest\Assets\Source\Images\UI Source\LlmQuest\Assets\Binary\Atlases\UI\ui-atlas.png 256 128 1
  ```

- `GameHud` is the bottom bar: verb buttons (`Walk`, `Look`, `Take`, `Use`, `Talk`), six inventory slots, and a narration box. It binds to `AdventureState` (`SelectedVerb`, `NarrationText`, `Changed`) and highlights the selected verb label in gold.
- See [MyraReference.md](MyraReference.md) for the reference-project patterns behind this setup.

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

- `Model/AdventureState.cs` holds transient interaction state: the selected `Verb?` (null until a verb is clicked) and `NarrationText`, raising `Changed` when either changes.

## Assets

- `Source/LlmQuest/Assets/Binary/**/*` and `Assets/Json/**/*` are copied next to the built executable (`CopyToOutputDirectory=PreserveNewest`); runtime paths are resolved relative to the output directory.
- `Assets/Binary/<Type>/` holds binary assets loaded through XNAssets' `AssetManager` (root `Assets/Binary`), one subfolder per type (currently `Images`, `Fonts`, `Atlases/UI`, `UI`, `Sounds`, `Music`).
- `Assets/Json/<Type>/` holds JSON game data, one subfolder per type (currently `Locations`, `Items`, `Quests`, `Mechanics`, `Monsters`).
- `Assets/Source/Images/UI/` holds UI atlas source images; they are only used to regenerate the atlas and are not copied to the output.
- Asset licenses and attributions are tracked in `Licenses/Assets.md`.

## Testing

- xUnit tests live in `Source/LlmQuest.Tests`.

```sh
dotnet build Source/LlmQuest.slnx
dotnet test Source/LlmQuest.slnx
dotnet run --project Source/LlmQuest
```
