# CODE-REVIEW-2E5A — [Medium] Log a failed clean-up

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2e5a-log-failed-cleanup`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A leftover partial file is in the application log.

## Finding

**LOG-01 — [Medium] A failed clean-up of a partly written file goes to `Trace`, not to the log** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — When a write fails and the partial file cannot be deleted either, half a key file stays under the name the user chose. The only record is a `Trace` line that no listener collects in a Release build, so the application's log says nothing about the leftover. The message is also built by interpolation. The other `Trace` call, `UnhandledExceptionHooks.cs:143`, runs before any logger exists and replays the exception to the reporter later; it is not part of this finding.

*Rule* — review-standards `reference/logging.md` §Obtaining a logger (`Trace` in production code), §Message templates.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.UI/Services/StorageProviderSaveTarget.cs:79`

## Steps

1. `StorageProviderSaveTarget` takes an `ILogger<StorageProviderSaveTarget>`, through the two services that create it.
2. `LogWarning` with the exception's type only: a message may name the file.
3. A test with `RecordingLogger`.

## Acceptance criteria

- No `Trace` call is left in `StorageProviderSaveTarget`.
- The log line names neither the file nor its folder.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- `UnhandledExceptionHooks`: it runs before a logger exists, as the finding says.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
