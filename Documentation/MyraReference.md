# Myra & UI Reference Notes (from PathfinderQuest)

Findings from `D:\Projects\PathfinderQuest`, our reference project for working with Myra and especially for main-menu and save/load UI. Adapt names/types to LLM Quest when building our UI (tasks 102+).

## Myra lifecycle

- In `Game.LoadContent`: set `MyraEnvironment.Game = this;` (reference also sets `MyraEnvironment.EnableModalDarkening = true` and `DarkeningColor = new Color(0, 0, 0, 160)`).
- Keep one `Desktop` instance and render it every frame in `Draw` via `Desktop.Render()`.
- Screens are `Widget`s assigned to `Desktop.Root` (e.g. `ShowScreen(new MainMenu())`). The reference keeps a static holder (`PQ`) for the game, desktop, assets, data, saves, and screen navigation.
- Modal dialogs are added to `Desktop.Widgets` with `IsModal = true` and stretched alignment, then removed from `Desktop.Widgets` to close.

## Asset loading (XNAssets / Myra)

- Create the file-based asset manager with `AssetManager.CreateFileAssetManager(Path.Combine(AppContext.BaseDirectory, "Assets", "Binary"))` (namespace `AssetManagementBase`).
- XNAssets extension methods (`LoadTexture2D`, `LoadStylesheet`, `LoadTextureRegionAtlas`, `LoadSoundEffect`, ...) come from `XNAssets.MonoGame`; paths are relative to the manager's root (`Assets/Binary`).
- Assign the manager to Myra: `MyraAssets.DefaultAssetManager = assets;`.
- Load the UI stylesheet with `Stylesheet.Current = assets.LoadStylesheet("UI/styles.xmms");`.
- Binary assets live under `Assets/Binary/{Images,Audio,Fonts,UI,Atlases,...}` and are copied to the output directory; JSON lives under `Assets/Json/<Type>/*.json`.

## UI forms: .xmmp + myra-export

- Forms are authored as `.xmmp` files next to their code, e.g. `UI/Screens/MainMenu.xmmp`.
- Header example: `<Project.ExportOptions Namespace="PathfinderQuest.UI" Class="MainMenu" OutputPath="PathfinderQuest/UI/Screens" FieldsVisibility="Private" />`.
- Global tools are installed on this machine: `myra-export` and `myratexpack`. The reference's `Tools\export-ui.bat` exports every form.
- `myra-export` writes `Form.Generated.cs` (`BuildUI()` + private field declarations) and creates the handwritten partial `Form.cs` if missing. Do not edit `*.Generated.cs` by hand — change the `.xmmp` and re-export.
- Simple panels/dialogs can also be built directly in C# (the reference does this for confirmation overlays).

## Main menu pattern

- `MainMenu` is a `Panel` with a background color (e.g. `#1E2235`), holding a centered `VerticalStackPanel` (Spacing 16): title `Label` (gold), subtitle, `VerticalMenu` with `MenuItem`s (Start New Game, Load, Options, Quit), and a version `Label`.
- `MenuItem.Selected` handlers switch screens or exit. "Load" is disabled when no saves exist, checked via a small static helper with a unit test (`MainMenuTests`).

## Save/load menu patterns

- **Storage:** `SaveStore` keeps named JSON files under `Saves/` next to the executable. API includes `ListSaveNames()`, `LoadData(name, data)`, `Save(name, data)`, `Delete(name)`, `NormalizeName(name)`, and `TryValidateName(name, out error)`.
- **Load screen (`SaveSelectScreen`):**
  - Lists saves from `SaveStore.ListSaveNames()` as full-width `Button` rows whose content is a summary `Label` (name, hero summary, save time); unreadable saves show "Unreadable save".
  - Click selects (prefix `"> "`, gold text); `TouchDoubleClick` loads; Load/Delete buttons are enabled only when something is selected.
  - Delete asks for confirmation via an overlay: a stretched `Panel` with `Background = new SolidBrush("#000000AA")` and a centered `VerticalStackPanel` card (background `#1E2235`, padding, title, wrapped label, button row).
  - Back returns to `MainMenu`.
- **Save-name dialog (`SaveNameScreen`):**
  - Constructor takes title, initial name, `onSave`, `onCancel`; shown as a modal widget via `Desktop.Widgets.Add`.
  - Lists existing saves to overwrite; "New Save" clears selection and enables a `TextBox`; names are validated; overwriting asks for confirmation with another overlay card; the dialog removes itself and invokes callbacks when closed.
- **Implemented in LLM Quest (task 205):** `SaveStore` writes `<app>/Saves/<name>.json` with atomic temp-file replacement and the same name-normalization/validation idea; `SaveSelectScreen` and `SaveNameScreen` are full-screen `Desktop.Root` overlays (rather than `Desktop.Widgets.Add` modals) so gameplay updates pause whenever a save modal is open; overwrite confirmation uses a reusable `ConfirmScreen`; the title screen's `VerticalMenu` has Continue / New Game / Load / Options / Quit with Continue/Load disabled when no readable save exists; the HUD has a `Save` button. See `Architecture.md` "Save Games".
- **Implemented in LLM Quest (task 206):** the title screen's `Options` entry opens `SettingsScreen` (Windowed/Fullscreen toggle, Music/SFX volume rows with `-`/`+` buttons and percentage labels, Back). Changes persist to `<app>/settings.json` via `SettingsStore`; fullscreen uses borderless `HardwareModeSwitch = false` with a display-sized backbuffer and restores 1280x720 when windowed.

## Styling, fonts, atlases

- Reference uses a pixel-art stylesheet `Assets/Binary/UI/styles.xmms`: fonts VT323 at 32 px / 24 px, 9-slice button/panel/textfield images from a UI texture atlas, custom colors (`#F0EAD6` text, `#1E2235` panels, `#000000AA` modal backdrop).
- UI atlases are packed with global `myratexpack` from images under `Assets/Source/` into `Assets/Binary/Atlases/...` (`.png` + `.xmat`).
- Font used: `VT323-Regular.ttf`, SIL Open Font License 1.1, recorded in the reference's `Licenses/Assets.md`. If we reuse it (or the UI art), record it in our `Licenses/Assets.md` and include the license text.

## Other reference conventions worth borrowing

- Command-line options parsed by a small `GameLaunchOptions.Parse(args)` class.
- Logging via NLog to console and `logs/`.
- JSON data loading with dedicated loaders + validation and unit tests (`JsonDataLoader`, `GameDataLoader`, `SaveStore`).
- XNAssets `AssetManager.LoadSoundEffect(path)` loads and caches MonoGame `SoundEffect`s (WAV) from the same rooted asset manager used for textures/fonts; LLM Quest's audio backend uses it for music loops (`SoundEffectInstance`, `IsLooped`) and SFX (`SoundEffect.Play`).
- Startup flow: `Game1`/`Game` loads JSON + assets, initializes Myra, and picks the initial screen (menu or direct-to-save via `--save NAME`).
