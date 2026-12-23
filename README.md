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

![Hero walking to the Old Well](Documentation/images/village-square.png)
![Looking at the Cottage](Documentation/images/village-square-look.png)

## Code Metrics

| Project | Size | LOC |
| --- | ---: | ---: |
| LlmQuest | 35,233 B | 946 |
| LlmQuest.Tests | 22,650 B | 628 |
| **Total** | **57,883 B** | **1,574** |

Counts source/data files in project directories (`.cs`, `.csproj`, `.xmmp`, `.xmms`, `.json`; excludes `bin/`, `obj/`, and binary assets); LOC counts non-blank lines.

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
