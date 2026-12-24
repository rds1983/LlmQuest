# LLM Quest — Roadmap

Task list for LLM Quest. Work the first unchecked task unless the developer directs otherwise. See `AGENTS.md` for the full workflow.

Status: `[ ]` pending · `[x]` done (confirmed by the developer). Completed tasks are marked in place.

## Phase 0 — Bootstrap

Goal: a running game shell.

- [x] **001 — Scaffold solution and projects**
  Create `Source/LlmQuest.slnx`, `Source/LlmQuest` (.NET 10, MonoGame DesktopGL, Myra), `Source/LlmQuest.Tests` (xUnit), and the asset folder skeleton (`Assets/Binary/*`, `Assets/Json/*`). `dotnet build` and `dotnet test` succeed.
- [x] **002 — Game window boots with Myra**
  MonoGame DesktopGL window titled `LLM Quest` (`GameInfo.Title`, 1280x720, resizable) driven by a `Game` subclass, with Myra initialized and rendering a blank/clear screen. Esc closes cleanly.

## Phase 1 — First playable slice

Goal: click through one small scene and win. Playability before breadth.

- [x] **101 — Render a location**
  Add a generated background image for one location, load the location from `Assets/Json/Locations/*.json` (background path resolved against `Assets/Binary/`), and fit the background to the window preserving aspect ratio. Cover the loader and fit math with unit tests. Capture the first README screenshot.
- [x] **102 — Verb bar, inventory bar, and narration box**
  Introduce a Myra stylesheet and font (follow `Documentation/MyraReference.md`; record assets/licenses in `Licenses/Assets.md`), and use `.xmmp` forms via `myra-export` if practical. Build the bottom UI: verb buttons (Walk, Look, Take, Use, Talk), inventory slots, and a Sierra-style narration text box. Clicking a verb selects it; keep selection state unit-tested.
- [x] **103 — Hotspots**
  Extend location JSON with hotspots (`id`, `name`, background-pixel bounds, responses per verb with a fallback). Hover shows a highlight + hotspot name; map mouse coordinates through the background fit transform (including letterbox bars) and cover hit-testing with unit tests. Clicking a hotspot with a selected verb writes its response through the narration box; clicks over the HUD or with no verb selected do not trigger hotspot actions.
- [x] **104 — Player character and walk-to**
  Add a generated player sprite placed in the location (position/state in background pixels so it scales and letterboxes with the view). Selecting `Walk` and clicking a hotspot moves the player toward it at a steady, frame-rate-independent speed; on arrival, write the hotspot's walk response to the narration box. Other verbs leave the player in place. Unit-test the movement and arrival math.
- [x] **105 — Taking and using items**
  Add item definitions under `Assets/Json/Items/*.json` (`ItemLoader`, with tests) and link hotspots to an obtainable item (`itemId`). `Take` adds the item once and shows it in an inventory slot; clicking a slot selects/deselects the item. With an item selected, clicking a hotspot uses it there: show a hotspot-specific item response if defined, otherwise a fallback "doesn't work" narration. Keep inventory and selection state unit-tested.
- [x] **106 — First quest loop**
  Add a minimal data-driven quest (`Assets/Json/Quests/village-key.json` + `QuestLoader`, tested) that completes when the Brass Key is used on the Cottage. On completion show a Myra Victory screen (see `Documentation/MyraReference.md` patterns) with Restart — resetting hero position, inventory, taken hotspots, and narration back into play — and Quit. Unit-test quest matching/completion and the reset state.
- [x] **107 — Game states and title screen**
  Add a testable Title → Playing → Victory state machine (e.g. `GameMode` + `GameFlow`). Boot into a Myra title screen (`UI/TitleScreen.xmmp`, MainMenu pattern from `Documentation/MyraReference.md` with the game title, New Game, Quit). New Game resets the session and enters Playing; quest completion enters Victory; Esc from Playing or Victory returns to Title, and Esc or Quit on Title closes the game. Unit-test the state transitions.

## Phase 2 — Data-driven world and adventure systems

Goal: content grows in JSON without engine changes.

- [x] **201 — Game data architecture and schema**
  Settle the `Data/` vs `Source/LlmQuest/Assets/Json/` split and document it (e.g. `Documentation/Data.md`). Formalize JSON schemas for locations, hotspots, items, and quests (schema files + validation, or documented schemas) with unit tests, and move the cross-reference checks currently inside `LlmQuestGame` (hotspot item ids, quest references) into a testable data validation pass.
- [x] **202 — Conditions and effects engine**
  Add a fully unit-tested declarative rules engine: conditions (selected verb, selected item, has item, flag set, and a stat comparison wired once stats exist in Phase 3) and effects (say, give/take item, set flag, clear flag, complete quest, go-to-location placeholder for 203, play-sound hook for 207). Add flags to `AdventureState`, port existing hotspot responses/take/item use and the village-key quest onto rules, update JSON schemas/validation, and keep current gameplay behavior identical.
- [x] **203 — Multiple locations and navigation**
  Load all locations into a catalog keyed by id and wire the `goToLocation` effect through `InteractionEngine` to switch the current location (swap background texture, reset the hero to the location's start position, clear hover/pending). Add optional location `startX`/`startY` (background pixels), 2+ new generated backgrounds and location JSONs (3+ locations total) connected by rule-based exits, and keep shared exploration state (flags, inventory, completed quest) across visits. Validate `goToLocation` references, unit-test catalog loading/exit resolution/state persistence, and verify navigation manually.
- [x] **204 — Dialogue**
  Add data-driven NPC conversations under `Assets/Json/Dialogues/*.json` (`DialogueLoader` + schema + tests): speaker, text pages, choice buttons, conditional branches and effects built on existing rule conditions/effects where possible. Add a `startDialogue` rule effect (with validation) so `Talk` rules open conversations, and build a Myra dialogue form/screen per `Documentation/MyraReference.md` (speaker/name, text, choices, Continue/Leave, Esc closes back to gameplay). Ship at least one NPC hotspot conversation (generate a sprite/portrait if needed) and test dialogue loading, branching/conditions, effects, and navigation.
- [x] **205 — Save and load**
  Versioned JSON saves containing current location, hero position, inventory, flags, taken-hotspot state, and completed quest (plus `GameFlow` progress), with round-trip, version/corrupt-file, and missing-reference tests. Save from gameplay via an in-game Save dialog/action (using the SaveNameScreen pattern from `Documentation/MyraReference.md`; disabled while a dialogue is open), and add Continue (loads the most recent save), New Game, Load, and Quit to the title screen with a SaveSelectScreen-style slot list showing save metadata and handling empty/corrupt saves. Loading restores location/background, hero placement, HUD state, and flow mode correctly; manually verify save → title → Continue/Load and New Game isolation.
- [x] **206 — Settings**
  Add a versioned settings file (`<app>/settings.json` via `SettingsStore` with defaults, validation, atomic writes, and corrupt-file fallback) storing windowed/fullscreen mode and music/SFX volume (0–100; wired to audio in 207). Add an Options entry to the title screen opening a Myra settings screen (fullscreen toggle, music/SFX volume controls with percentage labels, Back/Esc returns to title); changing fullscreen/windowed mode updates `GraphicsDeviceManager` and restores the 1280×720 window size when leaving fullscreen. Unit-test serialization/validation/store round-trip/corrupt fallback, and verify mode/volume changes and persistence manually. Reuse `Documentation/MyraReference.md` settings patterns.
- [x] **207 — Music, sound effects, and ambient audio**
  Generate MIT-compatible WAV assets under `Assets/Binary/Music/` and `Assets/Binary/Sounds/` (record each source/attribution in `Licenses/Assets.md`), and add an `AudioManager` that loops/switches per-location background music and plays SFX from the existing `playSound` rule effect hook (task 202), respecting `GameSettings.MusicVolume`/`SfxVolume` and applying Options volume changes live to playing audio. Add an optional `music` field to location JSON (+ schema/loader/GameDataValidator/tests), ship at least one SFX and a music/ambient loop per location, and ensure music starts/stops/switches correctly on Title/New Game/travel/load/restart/exit. Unit-test mappings/volume calculations/catalogs without requiring audio hardware; manually verify SFX triggers, music switching, and volume changes, and update docs/licensing.
- [x] **208 — Journal / quest log**
  Add optional `objectives` to quest JSON (`QuestObjective`: id, text, conditions using existing rule conditions; schema/loader/GameDataValidator/tests) and a pure `QuestLog` evaluator that marks each objective complete from hasItem/flag conditions (or when the quest is complete) and splits quests into active vs completed, with unit tests. Add a Myra `JournalScreen` accessible from a `Journal` HUD button and `J` key while playing (pauses gameplay; Back/Esc closes), showing active quests with `[ ]`/`[x]` objectives and a completed section with victory text. Populate shipped quest objectives, capture a journal screenshot for README/licensing, and manually verify opening/closing and objective progress.

## Phase 3 — Quest for Glory-style RPG mechanics

- [x] **301 — Character creation**
  Add data-driven archetypes under `Assets/Json/Archetypes/*.json` (Warrior/Mage/Rogue-style: id, name, description, starting attributes Strength/Agility/Intelligence/Vitality/Charisma and skills Combat/Magic/Stealth/Lockpicking) with schema (`archetype.schema.json`), `Archetype` model + `ArchetypeLoader` validation, and tests. Add `Character`/`CharacterAttributes`/`CharacterSkills` models, `Character.Create(name, archetype)`, and `CharacterValidator`; route Title New Game and Victory Restart to a Myra `CharacterCreationScreen` (name TextBox, archetype selection, description/stat preview, Start/Back/Esc) before `StartNewGame(character)`, with cancel returning to Title/Victory. Store the character in `AdventureState` and `SaveGame` (bump save version to 2; structural/reference validation for character/archetype; update existing save tests), restore on load, update docs/metrics, and manually verify creation, save, and load.
- [x] **302 — Stats and skill checks**
  Add derived resources from attributes (MaxHealth from Vitality, MaxMana from Intelligence) and current Health/Mana helpers on the character/session state (damage/heal/mana spend with clamping), persisted in saves and restored on load or reset to full on new characters. Add a pure, testable `SkillCheck` resolver with injectable randomness: roll d100 + attribute/skill bonus + modifier against a difficulty, returning success and margin, with tests for boundaries, modifiers, and determinism. Show a compact HUD character strip (HP/Mana plus key attributes/skills) bound to character/state updates across new game, load, damage, and heal. Update docs/metrics and verify HUD updates and save/load persistence manually.
- [x] **303 — Turn-based combat**
  Add monster data (`Assets/Json/Monsters/*.json`, schema/model/`MonsterLoader`/tests) with id, name, description, max health, attack, defense, speed/initiative, and XP/coin rewards; add XP/coins to session state and saves (character strip shows them) with clamping/validation tests. Add a pure `CombatEncounter` turn-based state machine supporting Attack, Spell (mana cost), Item, and Flee with player/monster turns, damage resolution via stats/skills + injectable rolls, victory/defeat outcomes and reward application. Add a Myra `CombatScreen` (monster/player HP/MP, action buttons, log, outcome) started via a data effect (`startCombat` with monsterId validation) and a shipped test encounter/monster; unit-test combat flow/actions/outcomes/rewards/save roundtrip and manually verify a full fight, flee, defeat/victory rewards, and save/load.
- [x] **304 — Monsters and encounters**
  Add bestiary content (several monster JSON files with varied stats/rewards) and data-driven location encounter triggers (encounter tables with weighted/chance selection on location entry or travel, plus optional walk triggers) that start the existing `startCombat`/`CombatEncounter` flow; validate encounter monster references, add tests for trigger selection/rates/validation and reward continuity, update docs/metrics, and manually verify multiple encounters and rewards.
- [x] **305 — Spells and abilities**
  Add spell data (`Assets/Json/Spells/*.json`, `spell.schema.json`, `Spell` model/`SpellLoader`/tests) with id, name, description, manaCost, combat effects (damage/heal/defend), and exploration effects usable through rules; add known-spell tracking to `AdventureState` and saves (validation/restore, initial spells from archetypes or granted by a shipped hotspot/dialogue via a validated `learnSpell` rule effect). Replace the hardcoded combat spell with data-driven casting of known spells (mana cost, effects, logs) and a Myra spell picker on `CombatScreen`; add an exploration casting path from the HUD for utility spells; unit-test loading/validation/learning/persistence/combat casting/exploration effects and manually verify learning, casting, and save/load.
- [x] **306 — Progression**
  Add experience-based progression: level and XP-to-next thresholds from total XP, level-up detection on `AdventureState` XP gains (with level-up feedback, bonus points, and derived MaxHealth/MaxMana updates), and spending points to improve attributes/skills (clamped ranges, validator rules). Persist level/progress/skill improvements in saves with validation and restore (backward-compatible for older saves). Add a Myra `CharacterSheetScreen` reachable from the HUD character strip showing level, XP progress, HP/MP, attributes, skills, and point-spending controls; unit-test thresholds/level-up/allocation/clamping/save roundtrip and manually verify level-up, attribute/skill improvement, and save/load.
- [x] **307 — Economy**
  Add item/shop economy data (`Assets/Json/Shops/*.json`, `shop.schema.json`, model/`ShopLoader`/`LocationLoader` or hotspot shop references/tests) with stocked item ids and buy/sell prices (or item `price` plus shop buy/sell rules), validated against items and duplicate stock entries. Add a Myra `ShopScreen` opened from a shipped shopkeeper/shop hotspot (e.g. village market) listing stock for buying with prices and owned inventory for selling, with Buy/Sell buttons enabled by coins/inventory, transactions through `AdventureState` coins/inventory (guarding quest/unsellable items, insufficient funds, full/duplicate inventory), and HUD/inventory refresh. Unit-test price/stock validation, buy/sell edge cases, and save roundtrip; update docs/metrics and manually verify buying, selling, insufficient funds, inventory changes, and save/load.

## Phase 4 — Content and polish

- [x] **401 — Mini adventure content pass**
  Turn the prototype into a complete short adventure: expand the quest chain to multiple gated steps (find the key, deal with the forest guardian/defeat the Moss Golem, open the cottage, etc.) with objectives/conditions and quest text; add NPCs/dialogue branches across 3+ locations (Hearth Spirit, Travelling Merchant, forest guardian/guide) and integrate combat, shops, spells, and progression into the path leading to a distinct real ending (epilogue/victory screen with restart/quit). Ensure all content validates (quests/objectives/dialogue/locations/encounters/shops/spells) with content tests, update docs/metrics/screenshots, and manually play a full start-to-ending run including saving/loading along the way.
- [x] **402 — Art and audio polish**
  Audit and polish the shipped assets for consistency: add missing item icons in the existing pixel-art style for `healing-herb`, `trail-ration`, and `lucky-charm` (wire `icon` paths, verify icon files exist and load in tests), add a generated coin/transaction SFX played on successful shop buy/sell through `AudioManager` (and any missing polish audio if warranted), keep all assets MIT-compatible, and record every new/updated asset (path, source/author, license) in `Licenses/Assets.md`. Verify visually via gameplay/shop screenshots and `--audio-log`, refresh README screenshot/metrics and Architecture/Data docs, and run the full test suite.
- [ ] **403 — UX polish**
  Add a generated custom cursor (`Images/cursor.png`, applied with `Mouse.SetCursor`), descriptive HUD/tooltips for verbs/buttons/inventory slots, short black fade-in transitions on title/new game/travel/load/victory, and graceful missing/invalid data handling: wrap startup loading/validation/texture loading in a try/catch that shows a Myra `ErrorScreen` (message + Quit, Esc exits) instead of crashing, with null-safe unload. Verify visually via fade/tooltip/error-screen capture with corrupt output data, update Architecture/Licenses/metrics, and run the full test suite.
- [ ] **404 — Full playtest and bugfix pass**
  Complete walkthrough plus edge cases; fix findings; add regression tests.
- [ ] **405 — CI and packaging**
  GitHub Actions build/test workflow; publishable build; README run instructions verified.

## Phase 5 — Exploratory (optional)

- [ ] **501 — LLM-driven narration spike**
  Evaluate optional LLM integration for dynamic descriptions/dialogue. Off the critical path; only pursue if the developer confirms.
