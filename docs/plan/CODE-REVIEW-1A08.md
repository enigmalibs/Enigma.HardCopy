# CODE-REVIEW-1A08 — [Low] Helpers log under their own name

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1a08-logger-categories`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A log line carries the name of the class that wrote it.

## Finding

**LOG-02 — [Low] Helper objects log under their owner's category through a non-generic `ILogger`** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `RecoveryProgress` and `FrameCodeReader` take a non-generic `ILogger` and are constructed inline with their owner's logger. "A file was rebuilt…" therefore appears under `RecoverViewModel` or `ScanSessionViewModel`, and "A camera frame could not be read." under `CameraXScanner`: a log line points at a class that does not contain it, and neither helper can be filtered or have its level raised on its own.

*Rule* — review-standards `reference/logging.md` §Obtaining a logger (wrong category); dotnet-di-design.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.UI/Recovery/RecoveryProgress.cs:35`
- `src/Enigma.HardCopy.UI/Recovery/RecoveryProgress.cs:44`
- `src/Enigma.HardCopy.Recover/Camera/FrameCodeReader.cs:43`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:87`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:94`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:84`

## Steps

1. `RecoveryProgress` and `FrameCodeReader` take a typed logger; their three owners get it injected.
2. Tests for the category.

## Acceptance criteria

- No constructor in `src/` takes a non-generic `ILogger`.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
