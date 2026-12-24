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
- `LlmQuestGame` is a MonoGame `Game`: its constructor loads settings from `SettingsStore` (`<app>/settings.json`) and configures `GraphicsDeviceManager` for borderless mode (`HardwareModeSwitch = false`) with `IsFullScreen` from settings (windowed starts at 1280x720; fullscreen uses the display's resolution as its backbuffer). The window is titled `GameInfo.Title` (`LLM Quest`), resizable, with a visible mouse cursor.
- `LoadContent` initializes Myra (`MyraEnvironment.Game = this`, `MyraAssets.DefaultAssetManager`), creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, loads the UI stylesheet into `Stylesheet.Current`, loads locations (`LocationLoader`, then wraps them in `LocationCatalog`), items (`ItemLoader`), quests (`QuestLoader`; the first quest becomes `_quest`), and archetypes (`ArchetypeLoader` into `_archetypes`), monsters (`MonsterLoader` into `_monsters`), spells (`SpellLoader` into `_spells`), loads dialogues (`DialogueLoader` into `_dialogues` by id), scans the Music/Sounds assets into an `AudioCatalog`, creates `AudioManager` over `MonoGameAudioBackend(_assets)` (XNAssets-backed), validates cross-references via `GameDataValidator.Validate(locations, items, quests, dialogues, audioCatalog, monsters, spells, archetypes)`, loads item icon textures (`item.Icon`), every location's background into `_backgrounds` keyed by location id, and the hero sprite (`Images/hero.png`) through the asset manager, selects the starting location (`village-square`), creates `AdventureState` (empty until New Game), `PlayerMovement` (placed at the location's `GetStartPosition`), `InteractionEngine(_items, playSound: PlaySound, goToLocation: TravelToLocation, startDialogue: StartDialogue, startCombat: StartCombat, learnSpell: LearnSpell)`, and `GameHud(_state, _itemIcons, ShowSaveNameScreen, ShowJournalScreen, ShowSpellScreen)`, creates the `SaveStore` rooted at `<app>/Saves`, and shows the `TitleScreen` as `Desktop.Root`; `GameFlow` starts in `GameMode.Title`.
- `Update` only runs gameplay while `GameFlow.Mode == GameMode.Playing` and no modal screen is open (`IsModalOpen`: dialogue, save-name, save-select, confirm, settings, journal, character-creation, spell, or combat overlay): it advances `PlayerMovement` by `gameTime.ElapsedGameTime` (finishing a walk runs the hotspot's rules with verb `Walk`), then reads the mouse, maps window coordinates to background pixels through `ViewportFit.TryGetContentPoint` (ignoring letterbox bars and points over the HUD via `GameHud.IsPointOverHud`), and tracks the hovered hotspot (`Location.FindHotspotAt`, first match wins). On a left click over a hotspot: if an inventory item is selected, or a non-`Walk` verb is selected, `ExecuteInteraction(hotspot, verb, selectedItem)` calls `InteractionEngine.TryExecute(hotspot.Interactions, ...)`; if no rule matches it writes `InteractionEngine.GetFallbackNarration(...)`; if effects set `AdventureState.CompletedQuestId`, `GameFlow.CompleteQuest()` and `ShowVictory()` run. Selecting `Walk` and clicking a hotspot starts moving the hero to the hotspot's bottom-center (Y clamped to 660) and records it as the arrival hotspot. Clicks with no verb/item selected do nothing. The hovered hotspot's name is sent to `GameHud.SetHoverName`. `goToLocation` effects call `TravelToLocation(locationId)`, which looks up the destination in `_catalog`, swaps `_location`/`_background` (from `_backgrounds`), resets `PlayerMovement` to the destination's start position, and clears hover/arrival state; `AdventureState` (inventory, flags, completed quest) persists across locations.
- Dialogue: a `startDialogue` rule effect calls `StartDialogue(dialogueId)`, which clears hover/arrival state, creates a `DialogueRunner(dialogue, _state, _interactions)` (entering the start node and applying its effects), and sets `Desktop.Root` to a `DialogueScreen`. The screen shows the speaker/text and one button per available choice (filtered by conditions) or Continue/Leave for linear nodes; choosing applies effects and navigates via the runner, while finishing calls `CloseDialogue` to restore `GameHud` (and trigger `GameFlow.CompleteQuest()`/`ShowVictory()` if the dialogue completed the quest). Gameplay `Update` is skipped while `_dialogueScreen` is active.
- Save/load: the HUD `Save` button (not reachable while a dialogue screen is shown) opens `SaveNameScreen` via `ShowSaveNameScreen`; saving captures a `SaveGame` from the current session (`CaptureSave`: version, timestamp, character, health, mana, experience, coins, location id, hero position, inventory, known spell ids, flags, completed quest, mode, narration, selected verb/item). Existing names trigger a `ConfirmScreen` before overwriting; confirming writes atomically through `SaveStore` and restores the HUD. The title screen's Continue loads the most recent readable slot (`SaveStore.GetLatestReadable`), Load opens `SaveSelectScreen` (readable slots with location/time summary, unreadable markers, Load enabled only for a selected readable slot, Back), and `LoadSave` validates references (including the character's archetype), starts the session via `GameFlow.StartNewGame()`, applies state with `SaveRestorer.ApplyState` (including the character, resources, experience, coins, and known spells), restores location/background/hero position, and shows `VictoryScreen` when the saved mode is Victory. Saves live in `<app>/Saves/<name>.json`; all save modal screens pause gameplay updates.
- Settings: the title screen's Options entry calls `ShowSettingsScreen`, which sets `Desktop.Root` to `SettingsScreen`. The display toggle and volume +/- buttons call `ApplySettings`, which updates `_settings`, applies fullscreen/windowed via `ApplyDisplayMode` (preferred backbuffer = current display mode in fullscreen or 1280x720 in windowed mode; toggles `GraphicsDeviceManager.IsFullScreen` with borderless `HardwareModeSwitch = false`; calls `ApplyChanges()`), and persists immediately with `SettingsStore.Save`. Back and Esc return to the title. The constructor reads the same settings file before graphics initialization, so a saved fullscreen mode and matching backbuffer size apply at startup; volume changes also flow to the audio system via `AudioManager.ApplySettings`.
- Audio: `AudioCatalog.Scan` lists `Music/*.wav` and `Sounds/*.wav`; `AudioManager` wraps `MonoGameAudioBackend(AssetManager)` and exposes `PlayMusic(path)`, `StopMusic()`, `PlaySound(soundId)`, `ApplySettings(settings)`, and `Dispose()`. The title screen plays `Music/title.wav`; `StartNewGame`, `TravelToLocation`, and `LoadSave` play the current location's optional `music` path (switching tracks cleanly); `ShowVictory` stops music; exiting disposes audio and stops music. `playSound` rule effects call `PlaySound(soundId)` → `Sounds/<soundId>.wav` at the SFX volume; `ApplySettings` adjusts the currently playing music instance's volume live and affects subsequent SFX. `Program.Main` parses `--audio-log <file>` and passes an append-only auto-flushing `TextWriter` to the backend for debugging music/SFX events.
- Journal: while `Playing`, the HUD `Journal` button or edge-detected `J` key calls `ShowJournalScreen`, which builds `QuestStatus` entries via `QuestLog.Build(_quests.Values.OrderBy(name), _state)` and shows `JournalScreen` as `Desktop.Root` (gameplay pauses via `IsModalOpen`). Back or Esc calls `CloseJournalScreen` to restore `GameHud`; `StartNewGame`, load, title, victory, and `ClearModals` clear it.
- Character creation: Title New Game and Victory Restart call `ShowCharacterCreationScreen` (allowed in Title/Victory when no modal is open), showing `CharacterCreationScreen` with sorted archetypes and initial name "Adventurer". Start validates the name (trimmed non-empty up to `CharacterValidator.MaxNameLength`) and calls `StartNewGame(Character.Create(name, selectedArchetype))`; Back/Esc calls `CloseCharacterCreationScreen` (back to Title, or back to Victory in Victory mode).
- `StartNewGame(character)` (from character creation) calls `GameFlow.StartNewGame()`, resets `AdventureState`, stores `AdventureState.SetCharacter(character)` (initializing Health/Mana to derived maxima), grants a `healing-herb` item when present, learns every spell id listed by the character's archetype (from `_spells`), returns to the starting location (`village-square`) and its background, restores the location-name narration, resets `PlayerMovement` to the location's start position, clears hover/arrival/mouse state, starts the location music, and sets `Desktop.Root` back to `GameHud`.
- Combat: a `startCombat` rule effect calls `StartCombat(monsterId)` while `Playing` and no modal is open: it looks up `_monsters` (case-insensitive), clears hover/arrival state, creates `CombatEncounter(monster, _state)`, and shows `CombatScreen` as `Desktop.Root` (gameplay pauses via `IsModalOpen`; Esc is ignored during combat). `CombatScreen` renders the monster/player HP/MP, a rolling 8-line log, and Attack/Spell/Item/Flee buttons: Attack rolls d4 attack damage plus monster retaliation; Spell opens a picker of known combat spells (disabled when no combat spell is affordable): Damage spells spend their mana cost and roll `SpellDamage` using the spell's `combatPower` plus d6, Heal restores `combatPower` HP (clamped), and Defend sets `PlayerGuard` to absorb up to `combatPower` of the next monster blow (then resets); Item uses the first inventory item with `combatHeal > 0` when damaged (disabled at full health or no item); Flee uses a `SkillCheckResolver` d100 + Stealth + Agility check against `30 + Monster.Speed`, ending combat on success or allowing a monster turn on failure. Victory applies the monster's `rewardXp`/`rewardCoins` to `AdventureState`; Victory/Fled Continue calls `CloseCombatScreen` to restore `GameHud`, while Defeat shows Return to Title and calls `DefeatCombat` → `ReturnToTitle()`. Shipped: `Assets/Json/Monsters/moss-golem.json` (`Moss Golem`: 26 HP, attack 8, defense 2, speed 6, 30 XP, 12 coins), started by the `forest-path` Mossy Rocks Talk rule; title/load keep the active combat modal closed. A `learnSpell` rule effect calls the `InteractionEngine` learn hook → `LearnSpell`, which looks up `_spells` and calls `AdventureState.LearnSpell`; the `village-square` Old Well Use rule grants `glow` and `firebolt` once (`village-square.well.spells` flag). Shipped location encounter tables also start combat: `TryTriggerEncounter(trigger)` runs while `Playing` with no modal open, on `StartNewGame` and at the end of `TravelToLocation` with `EncounterTrigger.Enter`, and after movement arrival with `EncounterTrigger.Walk` once the arrival hotspot's rules have run and only if the location did not change (travel, dialogue, combat, or victory skip the walk roll). It resolves `EncounterResolver.TryTrigger(_location, trigger, Random.Shared.Next)` and calls `StartCombat` with the selected monster id; `forest-path` ships a 50% enter table (forest-wolf weight 2, cave-rat weight 1) and a 25% walk table (cave-rat weight 1, forest-wolf weight 1).
- `Esc` is edge-detected: cancels a `ConfirmScreen`, closes a `SaveNameScreen` or `JournalScreen` back to the HUD, returns from `SaveSelectScreen` or `SettingsScreen` to the title, closes an active dialogue, closes an open `SpellScreen`, or closes `CharacterCreationScreen` (back to Title or Victory); during active combat Esc is ignored; in `Title` it exits the game; in `Playing` or `Victory` it calls `ReturnToTitle()`, which clears modal/hover/arrival state and shows a fresh `TitleScreen`. `TitleScreen`'s Quit and `VictoryScreen`'s Quit call `Exit()`.
- `Draw` clears to black, scales the background to fit the viewport while preserving aspect ratio (`ViewportFit.Fit`), draws it with `SpriteBatch`, and only while `Mode == Playing` overlays a gold fill + outline around the hovered hotspot (`ViewportFit.MapContentRectToViewport`) and draws the hero sprite anchored at its feet (flipped when walking left); it then calls `Desktop.Render()` to draw the active screen (title, HUD, dialogue, journal, character creation, spell screen, combat, victory, save screens, or settings) on top.
- Window resizing updates the `GraphicsDeviceManager` backbuffer to match `Window.ClientBounds`; the background, hero, and UI refit/re-lay out on the next frame.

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

- `GameHud` is the bottom bar: verb buttons (`Walk`, `Look`, `Take`, `Use`, `Talk`), six inventory slot buttons, a hovered-hotspot name label (`SetHoverName`), a `Save` button wired to an optional `onSave` callback, a `Journal` button wired to an optional `onJournal` callback, a narration box, and a top-right character strip (`_panelCharacter`, hidden until a character exists) showing "{Name} the {Archetype}", HP/Mana, XP/Coins, attributes, skills, and a `Cast Spell` button wired to an optional `onSpells` callback (enabled when an affordable exploration spell is known), refreshed on `AdventureState.Changed`. It binds to `AdventureState` (`SelectedVerb`, `SelectedItem`, `Inventory`, `NarrationText`, `Character`, `Health`, `Mana`, `Experience`, `Coins`, `Changed`) and highlights the selected verb label in gold. Filled slots show the item icon (Myra `Image` + `TextureRegion` from the item textures) with the item name as tooltip; clicking a slot toggles `AdventureState.SelectItem`, and the selected slot gets a gold 2px border. `IsPointOverHud` checks the bottom panel and visible character strip via `ContainsGlobalPoint` for hit-testing.
- `TitleScreen` (`UI/TitleScreen.xmmp`) follows the MainMenu pattern from `MyraReference.md`: a `#1E2235` panel with a centered `VerticalStackPanel` (title, subtitle, a `VerticalMenu` with Continue / New Game / Load / Options / Quit, and a version label). Continue/Load are disabled when no readable save exists (`hasSaves` constructor argument). New Game starts a fresh session, Continue loads the newest readable save, Load opens `SaveSelectScreen`, Options opens `SettingsScreen`, and Quit exits. Exported with `myra-export`.
- `VictoryScreen` (`UI/VictoryScreen.xmmp`) is a full-desktop Myra panel (background `#1E2235F0`) showing "Victory!", the quest name, its victory text, and Restart / Quit buttons; it is exported with the same `myra-export` workflow.
- `DialogueScreen` (`UI/DialogueScreen.xmmp`) is a translucent full-desktop overlay (`#000000AA`) with a centered `#1E2235` card: gold speaker label, wrapped text, and a dynamic `VerticalStackPanel` of choice/Continue/Leave buttons rebuilt per node from `DialogueRunner` (condition-filtered choices).
- `SaveNameScreen` (`UI/SaveNameScreen.xmmp`) is a translucent full-desktop overlay with a centered `#1E2235` card: existing saves as selectable rows (gold prefix when selected), New Save plus a `TextBox` for new names (validated with `SaveStore.TryValidateName`), an error label, and Save/Cancel. Selecting an existing row fills and disables the name field; New Save resets to the next unused `Save N` name and re-enables it. Saving is requested through the game callback; ConfirmScreen handles overwrite.
- `SaveSelectScreen` (`UI/SaveSelectScreen.xmmp`) is an opaque title-style screen (`#1E2235`) listing slots from `SaveStore.ListSlots()` with location display name and local save time (or "Unreadable save" for corrupt files); clicking a row selects it (gold prefix) and enables Load only for readable saves; Back returns to the title. Load calls the game callback and shows load errors inline.
- `ConfirmScreen` (`UI/ConfirmScreen.xmmp`) is a translucent overlay card (title, wrapped message, Overwrite/Cancel) used for save-overwrite confirmation; confirm/cancel invoke callbacks and Esc cancels.
- `SettingsScreen` (`UI/SettingsScreen.xmmp`) is an opaque `#1E2235` screen with an "Options" title, a Display toggle button (text Windowed/Fullscreen), Music Volume and Sound Effects rows (each with `-` / percentage label / `+` buttons stepping by 10 and clamped to 0–100), and Back. Constructor takes the current `GameSettings`, an `onChanged` callback, and an `onBack` callback.
- `JournalScreen` (`UI/JournalScreen.xmmp`) is an opaque `#1E2235` screen with a "Journal" title, a dynamic entry list (Active Quests heading with quest name, description, and `[ ]`/`[x]` objective lines; Completed Quests heading with quest name, victory text, and objectives), an empty-state label, and a Back button.
- `CharacterCreationScreen` (`UI/CharacterCreationScreen.xmmp`) is an opaque `#1E2235` screen with a "Create Your Character" title, a Name `TextBox`, dynamic archetype buttons (gold `> ` prefix for the selected archetype), a description label, Attributes/Skills preview labels, an error label, and Start/Back buttons. Start trims and validates the name, then invokes the callback with `Character.Create(name, selected)`.
- `CombatScreen` (`UI/CombatScreen.xmmp`) is a translucent full-desktop overlay (`#1E2235F2`) with a centered `#1E2235` card showing the title/outcome ("Combat"/"Victory!"/"Defeat"/"Fled"), monster name/HP, player name/HP/MP, a 260px log panel (last 8 log lines), Attack/Spell/Item/Flee buttons (Spell disabled when no known combat spell is affordable; Item disabled at full health or with no healing item), and a Continue (Victory/Fled → `CloseCombatScreen`) or Return to Title (Defeat → `DefeatCombat`) button. Spell opens an inline picker of known combat spells (Spell buttons + Back; log panel shortened to 120px while open; each spell button disabled when unaffordable) and returns to the action row after casting or Back.
- `SpellScreen` (`UI/SpellScreen.xmmp`) is a translucent full-desktop overlay showing "Spells", MP, a dynamic vertical list of known exploration spells (spell name + mana cost, disabled when unaffordable, description tooltip), and Back. Clicking invokes the game callback with the spell id: `CastExplorationSpell` validates the known spell, spends mana, closes the screen, applies its exploration effects through `InteractionEngine.Apply`, and completes the quest/victory when applicable.
- See [MyraReference.md](MyraReference.md) for the reference-project patterns behind this setup.

## Data

- See [Data.md](Data.md) for the data folder split, schema files, validation pipeline, and rule format: `Data/Schemas/*.schema.json` holds the development-time JSON Schemas (validated in tests), while `Source/LlmQuest/Assets/Json/<Category>/` holds the shipped runtime content.
- `Data/GameDataValidator.cs` performs cross-reference checks at startup: condition item ids (`selectedItem`/`hasItem`), `giveItem`/`takeItem` item ids, `completeQuest` quest ids, `goToLocation` location ids, `startDialogue` dialogue ids, `startCombat` monster ids (in hotspot rules and in dialogue node/choice conditions/effects), and location encounter `monsterId`s, `learnSpell` spell ids, spell exploration effect references, and archetype starting spell ids must exist in the loaded data (monster ids when a monsters collection is supplied; spell ids when spells are supplied, which also checks archetype `spells` lists when archetypes are supplied); quest objective `hasItem` item ids are checked too, and when an `AudioCatalog` is supplied it also checks location `music` paths and `playSound` sound ids.
- `Assets/Json/Locations/*.json` describe locations. Required fields: `id`, `name`, `background` (a path relative to `Assets/Binary`), plus optional `music` (a WAV path relative to `Assets/Binary`), optional `startX`/`startY` (hero spawn in background pixels; both or neither, non-negative), optional `hotspots`, and optional `encounters` (each with `trigger` `enter`/`walk`, `chance` 0–100, and a non-empty `monsters` list of `{ monsterId, weight ≥ 1 }`). `LocationLoader.LoadDirectory` loads them in file-path order, rejects missing fields, empty music, invalid start positions, duplicate ids, null/invalid encounters (missing trigger, out-of-range chance, empty monsters, missing monsterId, weight < 1), and validates JSON at startup.
- `Data/LocationCatalog.cs` keys all loaded locations by id (case-insensitive) and rejects empty/duplicate ids. `Location.GetStartPosition(backgroundWidth, backgroundHeight)` returns the explicit `startX`/`startY`, or defaults to horizontal center and 240 background pixels above the bottom. `LlmQuestGame` switches locations via `TravelToLocation` when a rule emits `goToLocation`. Shipped content: `village-square` ↔ `forest-path`, `forest-path` → `cottage-interior` (open when `cottage-unlocked` is set or the Brass Key is held), and `cottage-interior` → `forest-path`; the `forest-path` Mossy Rocks Talk rule starts combat with the shipped Moss Golem; `forest-path` also ships encounter tables (50% enter: `forest-wolf` weight 2, `cave-rat` weight 1; 25% walk: `cave-rat` and `forest-wolf` weight 1 each); the `village-square` Old Well Use rule teaches `glow` and `firebolt` once (`village-square.well.spells` flag).
- Each hotspot has `id`, `name`, background-pixel bounds (`x`, `y`, `width`, `height`), and optional `interactions` rules. A rule has ordered `conditions` (ANDed, at least one) and ordered `effects` (at least one). Condition types: `verb`, `selectedItem` (item id), `hasItem` (item id), `flag` (flag id + optional `value`, default `true`). Effect types: `say`, `giveItem`/`takeItem`, `setFlag`/`clearFlag`, `completeQuest`, `goToLocation`, `playSound` (sound id), `startDialogue` (dialogue id), `startCombat` (`monsterId`), `learnSpell` (`spellId`). `RuleValidator` rejects missing per-kind fields and unknown verbs/types; `LocationLoader` also rejects duplicate hotspot ids and non-positive bounds. The first matching rule runs and its effects apply in order; with no match, fallback narration is `"Nothing happens."`, or `"The {Item} doesn't work on the {Hotspot}."` when an item is selected.
- `Assets/Json/Dialogues/*.json` describe conversations: required `id`, `start` (entry node id), and `nodes`. Each node requires `id`, `speaker`, `text` and must define either `next` or at least one choice; optional node `effects` apply on entering. Each choice requires `text` plus optional `conditions`, `effects`, and `next` (null ends the dialogue). `DialogueLoader` validates unique node ids, all `start`/`next` references, and node/choice condition/effect fields via `RuleValidator` (`startDialogue` and `startCombat` are disallowed inside dialogues; `learnSpell` is allowed), and rejects duplicate dialogue ids. Shipped: `hearth-spirit` (Hearth Spirit in the cottage fireplace) with flag- and item-gated branches.
- `Model/DialogueRunner.cs` + `Dialogue*.cs` run conversations: constructed with `(dialogue, state, InteractionEngine)`, entering the start node and applying its effects; `GetAvailableChoices()` filters choices by conditions; `Choose(choice)` applies effects and navigates (or ends when `next` is null); `Advance()` moves linear pages; `Leave()` ends. `DialogueScreen` renders the runner and calls `CloseDialogue` when finished.
- `Assets/Json/Items/*.json` describe items: required `id`, `name`; optional `description`, `icon` (a path relative to `Assets/Binary`), and positive `combatHeal` (health restored when used in combat; `healing-herb` has 15 and is granted at new game). `ItemLoader.LoadDirectory` loads them in file-path order and rejects missing fields, negative `combatHeal`, and duplicate ids. Example:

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
    "music": "Music/village-square.wav",
    "hotspots": [
      {
        "id": "well",
        "name": "Old Well",
        "x": 300,
        "y": 430,
        "width": 300,
        "height": 280,
        "interactions": [
          {
            "conditions": [
              { "type": "verb", "verb": "take" },
              { "type": "flag", "flagId": "village-square.well.taken", "value": false }
            ],
            "effects": [
              { "type": "say", "text": "You reach into the bucket and fish out a small brass key." },
              { "type": "playSound", "soundId": "pickup" },
              { "type": "giveItem", "itemId": "brass-key" },
              { "type": "setFlag", "flagId": "village-square.well.taken" }
            ]
          },
          {
            "conditions": [ { "type": "verb", "verb": "look" } ],
            "effects": [ { "type": "say", "text": "The old stone well. Dark water glints far below." } ]
          }
        ]
      },
      {
        "id": "cottage",
        "name": "Cottage",
        "x": 1060,
        "y": 255,
        "width": 480,
        "height": 420,
        "interactions": [
          {
            "conditions": [ { "type": "selectedItem", "itemId": "brass-key" } ],
            "effects": [
              { "type": "say", "text": "The brass key turns in the cottage lock with a soft click." },
              { "type": "completeQuest", "questId": "village-key" }
            ]
          }
        ]
      }
    ]
  }
  ```

- `Assets/Json/Quests/*.json` describe quests: required `id`, `name`, and `victoryText`; optional `description` and `objectives`. Objectives require `id`, `text`, and at least one condition using `hasItem` or `flag`; objective ids are unique per quest. `QuestLoader.LoadDirectory` loads them in file-path order and rejects missing fields, duplicate ids, and unsupported objective condition types. Quest completion is driven by `completeQuest` rule effects. Example:

  ```json
  {
    "id": "village-key",
    "name": "The Cottage Key",
    "description": "Find the key to the cottage and open its door.",
    "victoryText": "The cottage door swings open. ...",
    "objectives": [
      {
        "id": "find-brass-key",
        "text": "Find the brass key.",
        "conditions": [ { "type": "hasItem", "itemId": "brass-key" } ]
      }
    ]
  }
  ```

- `Model/QuestLog.cs` + `Model/QuestObjective.cs` build the journal view: `QuestLog.Build(quests, state)` returns `QuestStatus` entries (a quest is complete when `state.CompletedQuestId` matches its id case-insensitively) with `QuestObjectiveStatus` per objective; an objective is complete when the quest is complete or all its conditions match (`hasItem`/`flag`, evaluated via `InteractionEngine.Matches` with no verb/item). `JournalScreen` renders active and completed sections from these entries.
- `Model/InteractionEngine.cs` evaluates rules: `Matches(condition/rule, state, verb, selectedItem)` checks verb/selected-item/has-item/flag conditions (all must hold); `TryExecute(rules, state, verb, selectedItem)` runs the first matching rule's effects in order (`say`, `giveItem`/`takeItem`, `setFlag`/`clearFlag`, `completeQuest`, plus `goToLocation`/`playSound`/`startDialogue`/`startCombat`/`learnSpell` hooks) and returns `false` when none match so the caller applies `GetFallbackNarration`.
- `Model/AdventureState.cs` holds transient interaction state: `SelectedVerb` (null until a verb is clicked), `SelectedItem` (set via `SelectItem`, which toggles the same item off and clears `SelectedVerb`; `SelectVerb` clears `SelectedItem`), `Inventory` (`AddItem`/`RemoveItem`/`HasItem`, no duplicate item ids), known spells (`Spells`, `LearnSpell`/`HasSpell`, requiring a character and ignoring duplicates), flags (`SetFlag`/`HasFlag`), `NarrationText`, `CompletedQuestId`/`IsQuestCompleted` (`CompleteQuest(questId)`), `Experience`/`Coins` (`AddExperience`, `AddCoins`, `SpendCoins`, requiring a character, non-negative amounts, clamped spending), and `Changed` is raised on changes. `Reset()` clears all of that state for Restart.
- `Model/GameFlow.cs` + `Model/GameMode.cs` implement the testable Title → Playing → Victory state machine: `StartNewGame()` (Title/Victory → Playing), `CompleteQuest()` (Playing → Victory), and `ReturnToTitle()` (Playing/Victory → Title); invalid transitions return `false` without raising `Changed`.
- `Model/PlayerMovement.cs` holds the hero position in background pixels and an optional destination. `Update(elapsedSeconds)` advances toward the destination at `DefaultSpeed` (400 background px/s), clamps overshoot on arrival, clears the destination, and returns `true` exactly on the arrival step; non-positive/NaN elapsed time does nothing.
- `Rendering/ViewportFit.cs` owns the background-to-window math: `Fit` (scale/letterbox), `TryGetContentPoint` (window pixel → background pixel, false in bars), and `MapContentRectToViewport` (background rect → window rect for drawing).

## Characters

- `Assets/Json/Archetypes/*.json` define playable archetypes (shipped `warrior`, `mage`, `rogue`): required `id`, `name`, `description`, `attributes` (`strength`, `agility`, `intelligence`, `vitality`, `charisma`), and `skills` (`combat`, `magic`, `stealth`, `lockpicking`), plus optional `spells` (unique non-empty spell ids; shipped starters: mage `["spark", "mend", "ward"]`, rogue `["spark"]`, warrior `[]`); every stat is an integer 1–20. `ArchetypeLoader` validates files (required fields, duplicate ids, null stats, ranges, empty/duplicate spell entries) and `Data/Schemas/archetype.schema.json` enforces the structure.
- `Model/Archetype.cs`, `Model/Character.cs`, `Model/CharacterAttributes.cs`, and `Model/CharacterSkills.cs`: `Character.Create(name, archetype)` trims the name and copies the archetype id/attributes/skills into an independent character. `Data/CharacterValidator.cs` enforces trimmed name 1–`MaxNameLength` (30), non-empty `archetypeId`, non-null attributes/skills, and stat range 1–20.
- `Model/CharacterResources.cs` derives `MaxHealth = Vitality × 5` and `MaxMana = Intelligence × 3`. `AdventureState` exposes `Character`, `Health`, `Mana`, derived `MaxHealth`/`MaxMana`, and clamped `SetResources(health, mana)` plus non-negative `ApplyDamage`, `Heal`, `SpendMana` (returns false if insufficient), and `RestoreMana`; `SetCharacter` initializes Health/Mana to their maxima, `Reset` clears the character and zeroes resources, and changes raise `Changed`.
- `Model/AttributeKind.cs` / `Model/SkillKind.cs` with `CharacterAttributes.Get` / `CharacterSkills.Get` map kinds to values. `Model/SkillCheckResolver.cs` resolves checks with an injectable d100 roll (`Func<int,int>`, default `Random.Shared`): `Total = Roll + bonus + modifier`, `Margin = Total - difficulty`, `Success = Margin >= 0`, returning `SkillCheckOutcome`; overloads take a `Character` and attribute/skill kind, and rolls outside 1–100 throw `InvalidOperationException`.
- `AdventureState.Character` holds the active character (`SetCharacter` raises `Changed`; `Reset` clears it). Title New Game and Victory Restart open `CharacterCreationScreen`; Start builds a `Character` and calls `StartNewGame(character)`. Saves persist the character, health/mana, experience, coins, and known spells and restore them into state.

## Spells

- `Model/Spell.cs` + `SpellCombatEffect` enum + `Data/SpellLoader.cs` + `Data/Schemas/spell.schema.json`: spells have required `id`, `name`, `description`, `manaCost` (≥1); optional `combatEffect` (`damage`/`heal`/`defend`) with `combatPower` (≥1; required with a combat effect, must be absent when there is none); and optional `explorationEffects` (rule-effect list validated via `RuleValidator`; `startDialogue`/`startCombat` are disallowed). A spell must define a combat effect or at least one exploration effect; duplicate ids and malformed fields are rejected. Shipped spells: `spark` (damage 1, 10 MP), `mend` (heal 12, 10 MP), `ward` (defend 6, 8 MP), `firebolt` (damage 5, 15 MP), `glow` (5 MP; exploration `say` + set `spell.glow.cast` flag).
- Known spells live on `AdventureState` (`Spells`, `LearnSpell`, `HasSpell`, cleared by `Reset`) and are persisted as `knownSpells` ids in saves. `StartNewGame` learns the selected archetype's starter spells from `_spells`; `learnSpell` rule effects invoke the `InteractionEngine` hook → game `LearnSpell` → `AdventureState.LearnSpell`; `GameDataValidator` validates `learnSpell` references, spell exploration effect references (items/quests/locations/sounds/monsters), and archetype starter spell ids when spells/archetypes are supplied.
- Exploration casting: the HUD character-strip `Cast Spell` button opens `SpellScreen`, listing known spells with exploration effects; `CastExplorationSpell` spends the spell's mana, closes the screen, applies its exploration effects through `InteractionEngine.Apply` (say/setFlag/giveItem/playSound/goToLocation/etc.), and triggers quest victory if effects completed the quest. Combat casting uses the same known-spell list through `CombatEncounter.CastSpell(spellId)` and `CombatScreen`'s inline spell picker.

## Combat

- `Model/Monster.cs` + `Data/MonsterLoader.cs` + `Data/Schemas/monster.schema.json`: monsters have required `id`, `name`, `description`, `maxHealth`, `attack`, `defense`, `speed`, `rewardXp`, and `rewardCoins`; `MonsterLoader` validates required fields, positive health/attack/speed, non-negative defense/rewards, and duplicate ids; shipped `cave-rat.json` (10 HP, attack 4, defense 0, speed 8, 8 XP, 2 coins), `forest-wolf.json` (16 HP, attack 6, defense 1, speed 9, 15 XP, 4 coins), and `moss-golem.json` (26 HP, attack 8, defense 2, speed 6, 30 XP, 12 coins).
- `Model/CombatRules.cs` holds the pure damage/defense math: `PlayerAttackDamage = max(1, Strength / 2 + Combat + d4 − Monster.Defense)`, `SpellDamage = max(1, SpellPower + Intelligence / 2 + Magic + d6 − Monster.Defense)` (mana cost comes from spell data), `PlayerDefense = Agility / 3`, `MonsterDamage = max(1, Monster.Attack + d4 − PlayerDefense)`, and `FleeDifficulty = 30 + Monster.Speed`.
- `Model/CombatEncounter.cs` is the turn-based state machine over `(Monster, AdventureState, Func<int,int>? roll)`: initializes `MonsterHealth` to the monster's max, logs "{Name} appears!", and exposes `Outcome` (`Ongoing`, `Victory`, `Defeat`, `Fled`), `IsFinished`, `PlayerHealth`/`PlayerMana`, `KnownSpells`, `CanCastSpell(spell)`, `CanCastAnySpell`, `PlayerGuard`, `CanUseItem`, `FindUsableItem`, and `Log`. `Attack()` deals d4 attack damage then runs `MonsterTurn()` unless the monster dies; `CastSpell(spellId)`/`CastSpell(spell)` requires a known spell with a combat effect and affordable `manaCost` (returns false without a turn otherwise), spends the mana, then resolves the effect: Damage deals `CombatRules.SpellDamage` with the spell's `combatPower` and d6, Heal restores `combatPower` HP (logging actual healing), and Defend raises `PlayerGuard` to `max(PlayerGuard, combatPower)`; non-lethal casts then run `MonsterTurn()`. `UseItem()`/`UseItem(itemId)` consumes an inventory item with `CombatHeal > 0` when damaged, heals with clamping, then `MonsterTurn()`; `TryFlee()` resolves a `SkillCheckResolver` check (d100 + Stealth + Agility vs `FleeDifficulty`), setting `Fled` on success or allowing a monster turn on failure. `MonsterTurn()` rolls `MonsterDamage`, lets `PlayerGuard` absorb up to that damage (logging `Your ward absorbs X damage.` and resetting the guard), applies the remainder to state health (logging dealt damage), and sets `Defeat` at 0 HP; `Win()` sets `Victory` and applies `RewardXp`/`RewardCoins` to state. Injected rolls are validated against 1..sides and the same roll source feeds `SkillCheckResolver`.
- `Model/EncounterTrigger.cs`, `EncounterEntry.cs`, `LocationEncounter.cs`, and `EncounterResolver.cs` model location encounter tables: `TryTrigger(location, trigger, nextInt)` scans matching groups in order, skips `chance <= 0`, rolls `nextInt(0, 100)` when `chance < 100` and skips the group when `roll >= chance` (chance 100 skips the d100 roll), then picks via `PickMonster(entries, nextInt)` over positive-weight cumulative ranges using `nextInt(0, totalWeight)`. `nextInt(minInclusive, maxExclusive)` is injectable (runtime `Random.Shared.Next`) with bounds validated (`InvalidOperationException` on out-of-range rolls), enabling deterministic trigger/weighted-selection tests and resolver-through-combat reward-continuity tests.
- Combat state changes flow through `AdventureState` (`Health`, `Mana`, `Experience`, `Coins`, inventory), so the HUD character strip and saves reflect results automatically; `CombatEncounterTests` use queued rolls for attack/spell/item/flee/victory/defeat/reward/determinism coverage, and `CombatRulesTests` cover formula boundaries.

## Save Games

- `Model/SaveGame.cs` is the versioned save payload (`CurrentVersion = 2`): `version`, `savedAt`, `character`, optional `health`/`mana` (0..derived maximums; absent restores full for older saves), optional `experience`/`coins` (non-negative; absent restores 0), `locationId`, `heroX`/`heroY`, `inventory` (item ids in slot order), `knownSpells` (spell ids in learned order), `flags` (includes taken-hotspot state such as `village-square.well.taken`), `completedQuestId`, `mode` (`playing` or `victory`), `narration`, optional `selectedVerb` and `selectedItemId`.
- `Data/SaveCodec.cs` serializes camelCase indented JSON with camelCase string enums and deserializes through validation; malformed JSON becomes `InvalidDataException`.
- `Data/SaveGameValidator.cs` enforces structural rules (current version, non-default `savedAt`, required `character` validated by `CharacterValidator`, optional `health`/`mana` range checks against derived maxima, non-negative `experience`/`coins`, `locationId`, finite non-negative hero position, non-empty unique inventory/knownSpells/flags, mode/quest consistency, selection semantics) and `ValidateReferences` checks the character's archetype (when archetypes are supplied), location, inventory/selected items, known spells (when spells are supplied), and completed quest against loaded game data.
- `Data/SaveStore.cs` persists saves as `<directory>/<name>.json` (`<app>/Saves` at runtime): `NormalizeName` trims/collapses whitespace, `TryValidateName` requires non-empty ≤60 chars without path-invalid/control characters or trailing period, writes are atomic (temp file + move), and it exposes `Save`, `Load`/`TryLoad`, `Exists`, `Delete`, `ListSlots` (readable saves newest-first, then unreadable slots with errors), `GetLatestReadable`, and `NextAvailableName`.
- `Data/SaveRestorer.cs` applies a save to `AdventureState` (Reset, character, health/mana clamped or full fallback, experience/coins, inventory in order, known spells from the supplied spell catalog, flags, completed quest, narration, selected item or verb) after reference validation; `Data/SaveSlot.cs` carries a slot's name, saved time, data/error, and `IsReadable`.
- `AdventureState.Flags` exposes the active flag set for capture and tests; taken-hotspot state is represented by flags in the rule data (e.g. `village-square.well.taken`) rather than separate save fields.

## Settings

- `Model/GameSettings.cs` — versioned settings payload (`CurrentVersion = 1`): `version`, `fullscreen`, `musicVolume` (0–100, default 70), `sfxVolume` (0–100, default 80), plus `MinVolume`, `MaxVolume`, `VolumeStep` (10) constants and `CreateDefault()`.
- `Data/SettingsCodec.cs` + `Data/SettingsValidator.cs` — camelCase indented JSON; validates version 1 and volume ranges; malformed/invalid data throws `InvalidDataException`.
- `Data/SettingsStore.cs` — persists to `<app>/settings.json` (path injected for tests): `Load`/`TryLoad` fall back to defaults for missing, corrupt, or unsupported-version files; `Save` validates, creates the parent directory, and writes atomically via temp file + move.
- Fullscreen uses borderless desktop mode (`HardwareModeSwitch = false`) with the backbuffer sized to the display in fullscreen and 1280x720 in windowed mode; the saved mode is applied in the `LlmQuestGame` constructor before graphics initialization and on each Options change. Music/SFX volume values are persisted and applied live via `AudioManager.ApplySettings`.

## Audio

- Assets: generated 16-bit mono PCM WAVs at `Assets/Binary/Music/` (`title.wav`, `village-square.wav`, `forest-path.wav`, `cottage-interior.wav`, each an 8-second loop at 22050 Hz) and `Assets/Binary/Sounds/` (`pickup.wav`, `door-unlock.wav`, `fire-pop.wav`); all MIT and listed in `Licenses/Assets.md`.
- `Data/AudioCatalog.cs` scans `Music/*.wav` as `Music/<file>` and `Sounds/*.wav` as sound ids (case-insensitive; music paths normalized to forward slashes); `LlmQuestGame` builds it from `<app>/Assets/Binary` and passes it to `GameDataValidator`, and `AudioCatalogTests` validates the shipped references.
- `Audio/AudioManager.cs` is a hardware-independent controller over `IAudioBackend`: `ToScale` maps 0–100 percent to 0–1; `PlayMusic(path)` skips re-starting the same path and only reapplies volume, stops on null/whitespace, and switches otherwise; `StopMusic` is idempotent; `PlaySound(soundId)` plays `Sounds/<id>.wav` at SFX volume; `ApplySettings(settings)` updates live music volume via `SetMusicVolume` and future SFX volume; `Dispose` disposes the backend.
- `Audio/MonoGameAudioBackend.cs` loads `SoundEffect`s through XNAssets (`AssetManager.LoadSoundEffect`, which caches effects — no backend cache), loops music with a `SoundEffectInstance` (`IsLooped`, per-instance `Volume`), stops/disposes the instance when switching/stopping or disposing, and plays one-shot SFX through `SoundEffect.Play(volume, 0, 0)`. It accepts an optional `TextWriter` log for `music play/volume/stop` and `sfx` events.
- `Program.Main` accepts `--audio-log <file>` (append, auto-flush) for debugging and verification; `LlmQuestGame` creates the backend in `LoadContent` with `_assets`, plays `Music/title.wav` on the title screen, location music on new game/load/travel, stops music on victory, and disposes audio in `UnloadContent` (including exit). `ApplySettings` forwards Options changes to `AudioManager.ApplySettings`.
- Tests (no audio hardware): `AudioCatalogTests` covers scanning/normalization and shipped audio/reference validation; `AudioManagerTests` uses a fake backend to verify mapping, scaling, switching/idempotence, live settings updates, and disposal; `GameDataValidatorTests` covers known/unknown music and sound references.

## Assets

- `Source/LlmQuest/Assets/Binary/**/*` and `Assets/Json/**/*` are copied next to the built executable (`CopyToOutputDirectory=PreserveNewest`); runtime paths are resolved relative to the output directory.
- `Assets/Binary/<Type>/` holds binary assets loaded through XNAssets' `AssetManager` (root `Assets/Binary`), one subfolder per type (currently `Images` — backgrounds `village-square.png`, `forest-path.png`, `cottage-interior.png`, `hero.png`, `Items/brass-key.png`; `Fonts`; `Atlases/UI`; `UI`; `Sounds` — `pickup.wav`, `door-unlock.wav`, `fire-pop.wav`; `Music` — `title.wav`, `village-square.wav`, `forest-path.wav`, `cottage-interior.wav`).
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
