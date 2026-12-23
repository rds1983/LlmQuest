# Agentic Workflow

Instructions for agents working on LLM Quest. Follow this loop for every task, one task at a time.

## Before You Start

Read `README.md` for the project overview and stack, `TASKS.md` for the roadmap, and any relevant files in `Documentation/`.

## The Loop

1. **Get the next task from `TASKS.md`.** Take the first unchecked task, unless the developer names a specific task.
2. **Do it.** Read the relevant code and docs first. Follow the existing architecture, conventions, and the required technology stack (.NET 10, MonoGame, Myra, XNAssets). Keep changes scoped to the task.
3. **Test thoroughly.** Run the build and all tests, and verify the change manually where it affects the game or UI. Add unit tests for new logic. Do not consider the task done while anything builds or tests red.
4. **Update documentation.** Record design, architecture, and data-schema decisions in `Documentation/`. Keep `README.md` brief but up to date with the requirements below. Record every downloaded asset (source URL, author, license) in `Licenses/`, and only use assets compatible with the project's MIT license.
5. **Ask the developer whether the task is finished.** Summarize what changed, how it was tested, and any open questions. Then stop and wait. Do not mark the task complete, commit, or push yet.
6. **Only after explicit confirmation:**
   - Mark the task as finished (`- [x]`) in `TASKS.md`.
   - Review `TASKS.md` and reorganize the remaining tasks as you see fit: add, remove, or split tasks to reflect what you learned.
   - Commit and push.

## Rules

- **Never mark a task finished without the developer's explicit confirmation.** Silence, "looks good so far", or a change request is not confirmation. If the developer requests changes, continue working on the same task and ask again after re-testing.
- Do not start the next task until the current one is confirmed and finalized.
- Complete only one task per loop unless the developer instructs otherwise.
- You're free to add whatever command-line options you need (e.g. for debugging, testing, or jumping straight to a scene) to support development and verification. Document them.
- Work that the developer requests outside the task list follows the same confirmation gate before commit/push; update `TASKS.md` to keep the roadmap accurate.

## README Requirements

- **Code metrics:** `README.md` must include a code metrics table with size and lines of code (LOC) separated by project and total (e.g. `LlmQuest`, `LlmQuest.Tests`, `Total`). Count hand-written source/text files only (exclude `bin/`, `obj/`, and binary assets). Recalculate whenever a task changes the numbers.
- **Screenshots:** `README.md` must include 1–2 screenshots of the current version, stored in `Documentation/images/` and referenced from the README. Update them once in a while — whenever the visuals change or the existing screenshots no longer represent the current build.

## Finalizing a Task

- Mark the confirmed task `[x]` in `TASKS.md` (keep it in place).
- Reorganize the remaining tasks freely based on new knowledge. Keep tasks small, testable, and ordered so playable gameplay comes early.
- Commit only task-related changes and a clear message, e.g. `001: Scaffold solution and projects`. End the commit message with:

  ```
  Co-authored-by: CommandCodeBot <noreply@commandcode.ai>
  ```

- Push to the current branch's upstream (`origin`, `master` unless told otherwise). If push fails, report it clearly.

## Testing Commands

```sh
dotnet build Source/LlmQuest.slnx
dotnet test Source/LlmQuest.slnx
dotnet run --project Source/LlmQuest
```

- Build and tests must pass.
- Exercise the full game for gameplay changes; a passing test suite alone does not prove the UI or interaction works.
- Cover new mechanics and data loaders with unit tests in `Source/LlmQuest.Tests` (xUnit).
