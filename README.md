# LLM Quest

A classic point-and-click adventure game in the spirit of Sierra's *Quest for Glory*.

## Tech Stack

- C# / .NET 10
- MonoGame
- Myra (UI) and XNAssets (transitive dependency, binary asset management)
- xUnit (tests)

## Getting Started

Requires the .NET 10 SDK.

```sh
dotnet build Source/LlmQuest.slnx
dotnet run --project Source/LlmQuest
dotnet test Source/LlmQuest.slnx
```

Record audio events (music playback/volume changes, SFX triggers) for debugging:

```sh
dotnet run --project Source/LlmQuest -- --audio-log audio.log
```

## Screenshots

![Title screen](Documentation/images/title.png)
![Journal / quest log](Documentation/images/journal.png)

## Code Metrics

| Project | Size | LOC |
| --- | ---: | ---: |
| LlmQuest | 189,396 B | 5,972 |
| LlmQuest.Tests | 167,940 B | 4,916 |
| **Total** | **357,336 B** | **10,888** |

Counts source/data files in project directories (`.cs`, `.csproj`, `.xmmp`, `.xmms`, `.json`; excludes `bin/`, `obj/`, and binary assets); LOC counts non-blank lines.

## Project Structure

| Path | Contents |
| --- | --- |
| `Data/` | JSON Schemas for game data (development-time validation) |
| `Documentation/` | Design and engineering documentation |
| `Source/LlmQuest/` | Game code and `.csproj` |
| `Source/LlmQuest/Assets/Binary/` | Binary assets (images, sounds, music, ...), one subfolder per type |
| `Source/LlmQuest/Assets/Json/` | Runtime JSON data (quests, mechanics, items, monsters, locations, ...), one subfolder per type |
| `Source/LlmQuest.Tests/` | xUnit unit tests |
| `Source/LlmQuest.slnx` | Solution file |
| `Licenses/` | Third-party asset licenses and attributions |
| `TASKS.md` | Roadmap and task list |
| `AGENTS.md` | Agentic development workflow |

## License

MIT — see [LICENSE](LICENSE).
