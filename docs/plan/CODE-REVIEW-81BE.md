# CODE-REVIEW-81BE — [Low] Log levels that match the event

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-81be-log-levels`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

What ends the process is `Critical`; what the app recovers from is not an `Error`.

## Finding

**LOG-01 — [Low] Two log levels do not match what happened** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the exception that ends the process (`UnhandledErrorSource.AppDomain`) is logged at `Error` like any recoverable one, and an estimate that fails because of the density the user picked is logged at `Error` although the app recovers and tells the user.

*Rule* — review-standards `reference/logging.md` §Levels; `reference/exceptions.md` §Global handlers ("log at `Critical`").

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/UnhandledErrorReporter.cs:82`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:416`

## Context & constraints

- EXC-02 may have covered the first half when it wired the shared reporter.

## Steps

1. `UnhandledErrorReporter`: `LogCritical` for `UnhandledErrorSource.AppDomain`.
2. `BackupViewModel.UpdateEstimate`: `LogWarning`.
3. Tests for both levels; the reporter test that expects `Error` changes.

## Acceptance criteria

- Both levels are pinned by tests.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
