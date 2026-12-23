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

![Village Square](Documentation/images/village-square.png)

## Code Metrics

| Project | Size | LOC |
| --- | ---: | ---: |
| LlmQuest | 8,699 B | 261 |
| LlmQuest.Tests | 6,477 B | 170 |
| **Total** | **15,176 B** | **431** |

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
