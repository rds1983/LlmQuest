# Asset Licenses & Attribution

Every asset used in LLM Quest (art, audio, fonts, etc.) must have an entry in the table below. See [README.md](../README.md) for conventions.

- **Generated** assets: state who/what generated them; default license is the project's MIT License.
- **Downloaded** assets: include the author/source URL, license, and attribution text. Save any required license text under `Licenses/Texts/`.
- Asset paths are relative to `Source/LlmQuest/Assets/` unless stated otherwise.

## Inventory

| Asset | Type | Source | Attribution | License | Notes |
| --- | --- | --- | --- | --- | --- |
| `Binary/Images/village-square.png` | Image | Generated | LLM Quest contributors | MIT | 1600×900 village square background generated for task 101. |
| `Binary/Images/forest-path.png` | Image | Generated | LLM Quest contributors | MIT | 1600×900 forest path background generated for task 203. |
| `Binary/Images/cottage-interior.png` | Image | Generated | LLM Quest contributors | MIT | 1600×900 cottage interior background generated for task 203. |
| `Binary/Images/hero.png` | Image | Generated | LLM Quest contributors | MIT | 96×140 transparent player sprite generated for task 104. |
| `Binary/Images/cursor.png` | Image | Generated | LLM Quest contributors | MIT | 24×24 transparent gold-arrow custom cursor generated procedurally with System.Drawing for task 403; applied with `Mouse.SetCursor`. |
| `Binary/Images/Items/brass-key.png` | Image | Generated | LLM Quest contributors | MIT | 40×40 transparent inventory icon for the Brass Key generated for task 105. |
| `Binary/Images/Items/healing-herb.png` | Image | Generated | LLM Quest contributors | MIT | 40×40 transparent inventory icon for the Healing Herb generated procedurally with System.Drawing for task 402. |
| `Binary/Images/Items/trail-ration.png` | Image | Generated | LLM Quest contributors | MIT | 40×40 transparent inventory icon for the Trail Ration generated procedurally with System.Drawing for task 402. |
| `Binary/Images/Items/lucky-charm.png` | Image | Generated | LLM Quest contributors | MIT | 40×40 transparent inventory icon for the Lucky Charm generated procedurally with System.Drawing for task 402. |
| `Binary/Music/title.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | 8 s looping title theme synthesized procedurally for task 207 (22050 Hz mono 16-bit PCM). |
| `Binary/Music/village-square.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | 8 s looping Village Square music synthesized procedurally for task 207 (22050 Hz mono 16-bit PCM). |
| `Binary/Music/forest-path.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | 8 s looping Forest Path ambient music synthesized procedurally for task 207 (22050 Hz mono 16-bit PCM). |
| `Binary/Music/cottage-interior.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | 8 s looping cottage music synthesized procedurally for task 207 (22050 Hz mono 16-bit PCM). |
| `Binary/Sounds/pickup.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | Short item-pickup chime synthesized procedurally for task 207. |
| `Binary/Sounds/door-unlock.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | Short door-unlock thunk/click/chime synthesized procedurally for task 207. |
| `Binary/Sounds/fire-pop.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | Short fireplace crackle/pop synthesized procedurally for task 207. |
| `Binary/Sounds/coin.wav` | Audio (WAV) | Generated | LLM Quest contributors | MIT | Short coin-clink transaction SFX synthesized procedurally (22050 Hz mono 16-bit PCM) for task 402; played on successful shop buy/sell. |
| `Documentation/images/title.png` | Screenshot | Generated | LLM Quest contributors | MIT | Title screen screenshot captured from the running build for `README.md`; refresh after notable visual changes. |
| `Documentation/images/gameplay.png` | Screenshot | Generated | LLM Quest contributors | MIT | Gameplay HUD screenshot with generated item icons captured from the running build for `README.md`; refresh after notable visual changes. |
| `Binary/Fonts/VT323-Regular.ttf` | Font | Downloaded | VT323 Project Authors (Peter Hull) | SIL Open Font License 1.1 | Pixel-style UI font from Google Fonts (`https://github.com/google/fonts/tree/main/ofl/vt323`). Full license text: `Licenses/Texts/VT323-OFL.txt`. |
| `Source/Images/UI/*.png` | Image (atlas source) | Generated | Pathfinder Quest contributors | MIT | Ten pixel-art UI source images (9-slice button/panel/textfield/select, checkbox, cursor, selection) copied from the PathfinderQuest reference project. |
| `Binary/Atlases/UI/ui-atlas.png` + `.xmat` | Image (generated atlas) | Generated | LLM Quest contributors | MIT | Packed from `Source/Images/UI/*.png` with `myratexpack` (256×128, padding 1) for the Myra stylesheet. |
| `Binary/UI/styles.xmms` | Stylesheet | Generated | Pathfinder Quest / LLM Quest contributors | MIT | Myra UI stylesheet (colors, fonts, and 9-slice regions), adapted from the PathfinderQuest reference project. |
