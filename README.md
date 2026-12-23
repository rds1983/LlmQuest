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

## Screenshots

Screenshots of the current version will be added once the game renders its first scene (task 101).

## Code Metrics

| Project | Size | LOC |
| --- | ---: | ---: |
| LlmQuest | 2,826 B | 99 |
| LlmQuest.Tests | 898 B | 29 |
| **Total** | **3,724 B** | **128** |

Counts hand-written source/text files only (excludes `bin/`, `obj/`, and binary assets); LOC counts non-blank lines.

## Project Structure

| Path | Contents |
| --- | --- |
| `Data/` | Game data in JSON format |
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
