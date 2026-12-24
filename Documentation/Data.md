# JSON Data

## Data Folder Split

- **`Data/Schemas/*.schema.json`** (repository root) are the canonical **JSON Schema** files (draft 2020-12) that describe the game data formats. They are development-time artifacts used by tests/CI to validate authored content and are **not** copied into the game's build output.
- **`Source/LlmQuest/Assets/Json/<Category>/*.json`** is the canonical **runtime content**. Everything there is copied next to the executable as `<app>/Assets/Json/<Category>/` and loaded at startup. Runtime content is not duplicated under `Data/`.

Schema files: `rule.schema.json` (shared `$defs` for interaction conditions, effects, and rules), `location.schema.json` (references `hotspot.schema.json`), `hotspot.schema.json` (references `rule.schema.json` for `interactions`), `dialogue.schema.json` (references `rule.schema.json` for node/choice conditions and effects), `item.schema.json`, `quest.schema.json`, `archetype.schema.json`, `monster.schema.json`.

All schemas are strict (`additionalProperties: false`), require non-empty strings, and enforce bounds (hotspot `x`/`y` ≥ 0, `width`/`height` ≥ 1) and enum values for verbs, condition types, and effect types.

## Categories

- `Assets/Json/Locations/` — one location per file: `id`, `name`, `background` (path relative to `Assets/Binary`), optional `music` (WAV path relative to `Assets/Binary`), optional `startX`/`startY` (hero spawn in background pixels; both or neither, non-negative), optional `hotspots` array, optional `encounters` array. Each hotspot: `id`, `name`, background-pixel bounds (`x`, `y`, `width`, `height`), optional `interactions` rules.
  - A rule has ordered `conditions` (at least one; all must match) and ordered `effects` (at least one; applied in order).
  - Condition types: `verb` (`verb`: `walk`/`look`/`take`/`use`/`talk`), `selectedItem` (`itemId`), `hasItem` (`itemId`), `flag` (`flagId`, optional `value` default `true`).
  - Effect types: `say` (`text`), `giveItem` / `takeItem` (`itemId`), `setFlag` / `clearFlag` (`flagId`), `completeQuest` (`questId`), `goToLocation` (`locationId`), `playSound` (`soundId`, mapped to `Sounds/<soundId>.wav`), `startDialogue` (`dialogueId`), `startCombat` (`monsterId`).
  - Rules are evaluated in order; the first matching rule runs. If none match, the fallback narration is `"Nothing happens."`, or `"The {Item} doesn't work on the {Hotspot}."` when an inventory item is selected.
  - Encounter tables: each entry has `trigger` (`enter` or `walk`), `chance` (integer 0–100), and non-empty `monsters` entries `{ monsterId, weight }` (weight ≥ 1). On `enter` (new game and location travel) or `walk` (hero arrival, after the arrival hotspot's walk rule when staying in the same location), matching groups are scanned in order; a group with `chance > 0` rolls 0–99 (chance 100 skips the roll), triggers on `roll < chance`, and picks a monster by weighted range; the selected monster starts combat. Shipped `forest-path`: 50% enter (forest-wolf weight 2, cave-rat weight 1) and 25% walk (cave-rat and forest-wolf weight 1 each).
- `Assets/Json/Dialogues/` — one conversation per file: `id`, `start` (entry node id), and `nodes` array. Each node has `id`, `speaker`, `text`, optional `next`, optional `effects` (applied when the node is entered), and optional `choices`. A node must define `next` or at least one choice. Each choice has `text`, optional `next` (null = end), optional `conditions` (using the same rule conditions), and optional `effects` (applied before navigating). Node ids and all `start`/`next` references are validated; `startDialogue` and `startCombat` effects are not allowed inside dialogues. At runtime, choices whose conditions fail are hidden, linear nodes show Continue/Leave, and node/choice effects apply through the same `InteractionEngine` (`AdventureState` flags/items/quests).
- `Assets/Json/Items/` — one item per file: `id`, `name`, optional `description`, optional `icon` (path relative to `Assets/Binary`), optional positive `combatHeal` (HP restored when used in combat). Shipped: `brass-key`, `healing-herb` (combatHeal 15; granted at new game).
- `Assets/Json/Quests/` — one quest per file: `id`, `name`, `victoryText`, optional `description`, optional `objectives` array. Each objective has `id`, `text`, and non-empty `conditions` using `hasItem` or `flag` (objective ids are unique per quest). Quest completion happens through a `completeQuest` rule effect; the journal marks objectives complete from their conditions or when the quest itself is complete.
- `Assets/Json/Archetypes/` — one character archetype per file: `id`, `name`, `description`, `attributes` (`strength`, `agility`, `intelligence`, `vitality`, `charisma`), and `skills` (`combat`, `magic`, `stealth`, `lockpicking`); every stat is an integer 1–20. Shipped: `warrior`, `mage`, `rogue`.
- `Assets/Json/Monsters/` — one monster per file: `id`, `name`, `description`, `maxHealth` (≥1), `attack` (≥1), `defense` (≥0), `speed` (≥1), `rewardXp` (≥0), `rewardCoins` (≥0). Shipped: `cave-rat` (10 HP, attack 4, defense 0, speed 8, 8 XP, 2 coins), `forest-wolf` (16 HP, attack 6, defense 1, speed 9, 15 XP, 4 coins), and `moss-golem` (26 HP, attack 8, defense 2, speed 6, 30 XP, 12 coins). `cave-rat` and `forest-wolf` appear in the `forest-path` encounter tables; `moss-golem` is started by the `forest-path` Mossy Rocks Talk rule (`startCombat`).

Runtime user state lives outside `Assets/Json`: save files go under `<app>/Saves/`, settings in `<app>/settings.json`, and audio assets in `<app>/Assets/Binary/Music` and `Sounds` (see [Architecture.md](Architecture.md) sections "Save Games", "Settings", and "Audio").

See [Architecture.md](Architecture.md) for the full model/runtime description.

## Loading and Validation

1. **Category loaders** (`LocationLoader`, `ItemLoader`, `QuestLoader`, `DialogueLoader`, `ArchetypeLoader`, `MonsterLoader` in `LlmQuest.Data`) read every `*.json` in a category directory in file-path order, accept comments/trailing commas/case-insensitive names, reject duplicate ids and missing required fields, and validate each rule's per-kind condition/effect fields via the shared `RuleValidator`. Failures throw `InvalidDataException` with file path context.
2. **Cross-reference validation** runs through `GameDataValidator.Validate(locations, items, quests, dialogues, audioCatalog, monsters)`: condition item ids, `giveItem`/`takeItem` item ids, `completeQuest` quest ids, `goToLocation` location ids, `startDialogue` dialogue ids, `startCombat` monster ids (when monsters are supplied), location encounter monster ids, and quest objective `hasItem` item ids (and dialogue node/choice effect/condition references) must exist in the loaded data; when an `AudioCatalog` is supplied, location `music` paths and `playSound` sound ids must exist too. `LlmQuestGame.LoadContent` calls it at startup.
3. **Schema validation** is covered by `SchemaValidationTests` using `JsonSchema.Net`: every shipped content file is validated against its category schema (and every hotspot against `hotspot.schema.json`), plus negative schema tests. Test builds copy `Data/Schemas`, `Assets/Json`, and WAV audio into `TestData/` via `LlmQuest.Tests.csproj` content links.

## Adding a Data Category

1. Add `Data/Schemas/<name>.schema.json`.
2. Add `Source/LlmQuest/Assets/Json/<Category>/` with content files.
3. Add a model in `Source/LlmQuest/Model/` and a loader in `Source/LlmQuest/Data/`.
4. Add loader/validator tests and include the category in `SchemaValidationTests` (update the test csproj content globs if needed).
5. Update this document and [Architecture.md](Architecture.md).
