# JSON Data

## Data Folder Split

- **`Data/Schemas/*.schema.json`** (repository root) are the canonical **JSON Schema** files (draft 2020-12) that describe the game data formats. They are development-time artifacts used by tests/CI to validate authored content and are **not** copied into the game's build output.
- **`Source/LlmQuest/Assets/Json/<Category>/*.json`** is the canonical **runtime content**. Everything there is copied next to the executable as `<app>/Assets/Json/<Category>/` and loaded at startup. Runtime content is not duplicated under `Data/`.

Schema files are:
`location.schema.json` (includes `hotspots` via `$ref` to `hotspot.schema.json`), `hotspot.schema.json`, `item.schema.json`, `quest.schema.json`.

All schemas are strict (`additionalProperties: false`), require non-empty strings, and enforce bounds (hotspot `x`/`y` ≥ 0, `width`/`height` ≥ 1) and verb names (`walk`, `look`, `take`, `use`, `talk`).

## Categories

- `Assets/Json/Locations/` — one location per file: `id`, `name`, `background` (path relative to `Assets/Binary`), optional `hotspots` array. Each hotspot: `id`, `name`, background-pixel bounds (`x`, `y`, `width`, `height`), `defaultResponse`, optional `responses` (verb → text), optional `itemId`, optional `itemResponses` (item id → text).
- `Assets/Json/Items/` — one item per file: `id`, `name`, optional `description`, optional `icon` (path relative to `Assets/Binary`).
- `Assets/Json/Quests/` — one quest per file: `id`, `name`, `targetHotspotId`, `requiredItemId`, `victoryText`, optional `description`.

See [Architecture.md](Architecture.md) for full field semantics.

## Loading and Validation

1. **Category loaders** (`LocationLoader`, `ItemLoader`, `QuestLoader` in `LlmQuest.Data`) read every `*.json` in a category directory in file-path order, accept comments/trailing commas/case-insensitive names, reject duplicate ids and missing required fields, and throw `InvalidDataException` (with file path context) on failure.
2. **Cross-reference validation** runs through `GameDataValidator.Validate(locations, items, quests)`: hotspot `itemId` / `itemResponses` keys must exist in Items, and each quest's `requiredItemId` and `targetHotspotId` must exist in the loaded Items/Hotspots. `LlmQuestGame.LoadContent` calls it at startup.
3. **Schema validation** is covered by `SchemaValidationTests` using `JsonSchema.Net`: every shipped content file is validated against its category schema (and every hotspot against `hotspot.schema.json`), plus negative schema tests. Test builds copy `Data/Schemas` and `Assets/Json` into `TestData/` via `LlmQuest.Tests.csproj` content links.

## Adding a Data Category

1. Add `Data/Schemas/<name>.schema.json`.
2. Add `Source/LlmQuest/Assets/Json/<Category>/` with content files.
3. Add a model in `Source/LlmQuest/Model/` and a loader in `Source/LlmQuest/Data/`.
4. Add loader/validator tests and include the category in `SchemaValidationTests` (update the test csproj content globs if needed).
5. Update this document and [Architecture.md](Architecture.md).
