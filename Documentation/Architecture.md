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
- `LoadContent` initializes Myra (`MyraEnvironment.Game = this`, `MyraAssets.DefaultAssetManager`), creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, loads the UI stylesheet into `Stylesheet.Current`, loads locations (`LocationLoader`), items (`ItemLoader`), and quests (`QuestLoader`; the first quest becomes `_quest`), validates that every hotspot's `itemId`/`itemResponses` and the quest's `requiredItemId`/`targetHotspotId` reference known data, loads item icon textures (`item.Icon`), the first location's background, and the hero sprite (`Images/hero.png`) through the asset manager, creates `AdventureState` (with the location name as the initial narration) and `PlayerMovement` (hero feet start at background pixel `(800, 660)`), and sets `GameHud(_state, _itemIcons)` as `Desktop.Root`.
- `Update` first advances `PlayerMovement` by `gameTime.ElapsedGameTime`; when walking finishes, the pending hotspot's `Walk` response is written to narration. It then reads the mouse, maps window coordinates to background pixels through `ViewportFit.TryGetContentPoint` (ignoring letterbox bars and points over the HUD via `GameHud.IsPointOverHud`), and tracks the hovered hotspot (`Location.FindHotspotAt`, first match wins). On a left click over a hotspot: if an inventory item is selected, `Hotspot.GetItemResponse(item)` is written to narration, and if `Quest.Matches(item.Id, hotspot.Id)` the quest completes (`AdventureState.CompleteQuest()`) and `Desktop.Root` switches to a `VictoryScreen`; otherwise a selected verb acts: `Walk` starts moving the hero to the hotspot's bottom-center (Y clamped to 660) and records it as the arrival hotspot; `Take` on a hotspot with `itemId` adds the item once (`AdventureState.TryTakeItem`) and writes the `take` response, or "There is nothing more to take here." if already taken; other verbs write `Hotspot.GetResponse(verb)` without moving. Clicks with no verb/item selected do nothing. While `IsQuestCompleted` is true gameplay input/movement updates are skipped. The hovered hotspot's name is sent to `GameHud.SetHoverName`.
- `VictoryScreen` buttons call `RestartGame` — `AdventureState.Reset()`, restore the location-name narration, reset `PlayerMovement` to `(800, 660)`, clear hover/arrival/mouse state, and set `Desktop.Root` back to `GameHud` — or `Exit()`.
- `Draw` clears to black, scales the background to fit the viewport while preserving aspect ratio (`ViewportFit.Fit`, letterboxed/pillarboxed), draws it with `SpriteBatch`, overlays a gold fill + outline around the hovered hotspot (`ViewportFit.MapContentRectToViewport`), draws the hero sprite anchored at its feet (flipped when walking left), then calls `Desktop.Render()` to draw the HUD on top.
- Window resizing updates the `GraphicsDeviceManager` backbuffer to match `Window.ClientBounds`; the background, hero, and HUD refit/re-lay out on the next frame.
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

- `GameHud` is the bottom bar: verb buttons (`Walk`, `Look`, `Take`, `Use`, `Talk`), six inventory slot buttons, a hovered-hotspot name label (`SetHoverName`), and a narration box. It binds to `AdventureState` (`SelectedVerb`, `SelectedItem`, `Inventory`, `NarrationText`, `Changed`) and highlights the selected verb label in gold. Filled slots show the item icon (Myra `Image` + `TextureRegion` from the item textures) with the item name as tooltip; clicking a slot toggles `AdventureState.SelectItem`, and the selected slot gets a gold 2px border. `IsPointOverHud` uses the bottom panel's `ContainsGlobalPoint` for hit-testing.
- `VictoryScreen` (`UI/VictoryScreen.xmmp`) is a full-desktop Myra panel (background `#1E2235F0`) showing "Victory!", the quest name, its victory text, and Restart / Quit buttons; it is exported with the same `myra-export` workflow.
- See [MyraReference.md](MyraReference.md) for the reference-project patterns behind this setup.

## Data

- `Assets/Json/Locations/*.json` describe locations. Required fields: `id`, `name`, `background` (a path relative to `Assets/Binary`), plus an optional `hotspots` array. `LocationLoader.LoadDirectory` loads them in file-path order, rejects missing fields and duplicate ids, and validates JSON at startup.
- Each hotspot has `id`, `name`, background-pixel bounds (`x`, `y`, `width`, `height`), a required `defaultResponse`, and optional `responses` keyed by verb (`walk`, `look`, `take`, `use`, `talk`). `Hotspot.GetResponse(verb)` returns the verb-specific text or falls back to `defaultResponse`. Validation rejects missing/empty text, duplicate hotspot ids, non-positive bounds, and unknown verbs.
- Hotspots may also have `itemId` (the item granted the first time `Take` is used on it) and `itemResponses` mapping an item id to narration for using that item on the hotspot. `Hotspot.GetItemResponse(item)` returns the specific text or `"The {Item} doesn't work on the {Hotspot}."`; validation rejects empty values, and the game rejects references to unknown items at startup.
- `Assets/Json/Items/*.json` describe items: required `id`, `name`; optional `description` and `icon` (a path relative to `Assets/Binary`). `ItemLoader.LoadDirectory` loads them in file-path order and rejects missing fields and duplicate ids. Example:

  ```json
  {
    "id": "brass-key",
    "name": "Brass Key",
    "description": "A small brass key, green with age.",
    "icon": "Images/Items/brass-key.png"
  }
  ```

- Location example:

  ```json
  {
    "id": "village-square",
    "name": "Village Square",
    "background": "Images/village-square.png",
    "hotspots": [
      {
        "id": "well",
        "name": "Old Well",
        "x": 300,
        "y": 430,
        "width": 300,
        "height": 280,
        "defaultResponse": "Nothing happens.",
        "itemId": "brass-key",
        "responses": {
          "look": "The old stone well. Dark water glints far below.",
          "take": "You reach into the bucket and fish out a small brass key."
        }
      },
      {
        "id": "cottage",
        "name": "Cottage",
        "x": 1060,
        "y": 255,
        "width": 480,
        "height": 420,
        "defaultResponse": "Nothing happens.",
        "itemResponses": {
          "brass-key": "The brass key turns in the cottage lock with a soft click."
        }
      }
    ]
  }
  ```

- `Assets/Json/Quests/*.json` describe quests: required `id`, `name`, `targetHotspotId`, `requiredItemId`, and `victoryText`; optional `description`. `QuestLoader.LoadDirectory` loads them in file-path order and rejects missing fields and duplicate ids; the game validates their item/hotspot references at startup. Example:

  ```json
  {
    "id": "village-key",
    "name": "The Cottage Key",
    "description": "Find the key to the cottage and open its door.",
    "targetHotspotId": "cottage",
    "requiredItemId": "brass-key",
    "victoryText": "The cottage door swings open. ..."
  }
  ```

- `Model/Quest.cs` holds a quest; `Matches(itemId, hotspotId)` compares `RequiredItemId`/`TargetHotspotId` case-insensitively.
- `Model/AdventureState.cs` holds transient interaction state: `SelectedVerb` (null until a verb is clicked), `SelectedItem` (set via `SelectItem`, which toggles the same item off and clears `SelectedVerb`; `SelectVerb` clears `SelectedItem`), `Inventory`, `TryTakeItem`/`IsHotspotTaken` (items are added once per hotspot, never duplicated by id), `NarrationText`, and `IsQuestCompleted` (`CompleteQuest()`); `Changed` is raised on changes. `Reset()` clears all of that state for Restart.
- `Model/PlayerMovement.cs` holds the hero position in background pixels and an optional destination. `Update(elapsedSeconds)` advances toward the destination at `DefaultSpeed` (400 background px/s), clamps overshoot on arrival, clears the destination, and returns `true` exactly on the arrival step; non-positive/NaN elapsed time does nothing.
- `Rendering/ViewportFit.cs` owns the background-to-window math: `Fit` (scale/letterbox), `TryGetContentPoint` (window pixel → background pixel, false in bars), and `MapContentRectToViewport` (background rect → window rect for drawing).

## Assets

- `Source/LlmQuest/Assets/Binary/**/*` and `Assets/Json/**/*` are copied next to the built executable (`CopyToOutputDirectory=PreserveNewest`); runtime paths are resolved relative to the output directory.
- `Assets/Binary/<Type>/` holds binary assets loaded through XNAssets' `AssetManager` (root `Assets/Binary`), one subfolder per type (currently `Images` — backgrounds, `hero.png`, `Items/brass-key.png`, `Fonts`, `Atlases/UI`, `UI`, `Sounds`, `Music`).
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
