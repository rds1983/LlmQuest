# JSON Data

## Data Folder Split

- **`Data/Schemas/*.schema.json`** (repository root) are the canonical **JSON Schema** files (draft 2020-12) that describe the game data formats. They are development-time artifacts used by tests/CI to validate authored content and are **not** copied into the game's build output.
- **`Source/LlmQuest/Assets/Json/<Category>/*.json`** is the canonical **runtime content**. Everything there is copied next to the executable as `<app>/Assets/Json/<Category>/` and loaded at startup. Runtime content is not duplicated under `Data/`.

Schema files: `location.schema.json` (references `hotspot.schema.json` via `$ref`), `hotspot.schema.json` (includes inline `$defs` for interaction conditions, effects, and rules), `item.schema.json`, `quest.schema.json`.

All schemas are strict (`additionalProperties: false`), require non-empty strings, and enforce bounds (hotspot `x`/`y` ≥ 0, `width`/`height` ≥ 1) and enum values for verbs, condition types, and effect types.

## Categories

- `Assets/Json/Locations/` — one location per file: `id`, `name`, `background` (path relative to `Assets/Binary`), optional `startX`/`startY` (hero spawn in background pixels; both or neither, non-negative), optional `hotspots` array. Each hotspot: `id`, `name`, background-pixel bounds (`x`, `y`, `width`, `height`), optional `interactions` rules.
  - A rule has ordered `conditions` (at least one; all must match) and ordered `effects` (at least one; applied in order).
  - Condition types: `verb` (`verb`: `walk`/`look`/`take`/`use`/`talk`), `selectedItem` (`itemId`), `hasItem` (`itemId`), `flag` (`flagId`, optional `value` default `true`).
  - Effect types: `say` (`text`), `giveItem` / `takeItem` (`itemId`), `setFlag` / `clearFlag` (`flagId`), `completeQuest` (`questId`), `goToLocation` (`locationId`, hook for task 203), `playSound` (`soundId`, hook for task 207).
  - Rules are evaluated in order; the first matching rule runs. If none match, the fallback narration is `"Nothing happens."`, or `"The {Item} doesn't work on the {Hotspot}."` when an inventory item is selected.
- `Assets/Json/Items/` — one item per file: `id`, `name`, optional `description`, optional `icon` (path relative to `Assets/Binary`).
- `Assets/Json/Quests/` — one quest per file: `id`, `name`, `victoryText`, optional `description`. Quest completion happens through a `completeQuest` rule effect.

See [Architecture.md](Architecture.md) for the full model/runtime description.

## Loading and Validation

1. **Category loaders** (`LocationLoader`, `ItemLoader`, `QuestLoader` in `LlmQuest.Data`) read every `*.json` in a category directory in file-path order, accept comments/trailing commas/case-insensitive names, reject duplicate ids and missing required fields, and validate each rule's per-kind condition/effect fields. Failures throw `InvalidDataException` with file path context.
2. **Cross-reference validation** runs through `GameDataValidator.Validate(locations, items, quests)`: condition item ids, `giveItem`/`takeItem` item ids, `completeQuest` quest ids, and `goToLocation` location ids must exist in the loaded data. `LlmQuestGame.LoadContent` calls it at startup.
3. **Schema validation** is covered by `SchemaValidationTests` using `JsonSchema.Net`: every shipped content file is validated against its category schema (and every hotspot against `hotspot.schema.json`), plus negative schema tests. Test builds copy `Data/Schemas` and `Assets/Json` into `TestData/` via `LlmQuest.Tests.csproj` content links.

## Adding a Data Category

1. Add `Data/Schemas/<name>.schema.json`.
2. Add `Source/LlmQuest/Assets/Json/<Category>/` with content files.
3. Add a model in `Source/LlmQuest/Model/` and a loader in `Source/LlmQuest/Data/`.
4. Add loader/validator tests and include the category in `SchemaValidationTests` (update the test csproj content globs if needed).
5. Update this document and [Architecture.md](Architecture.md).
