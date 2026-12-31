# CODE-REVIEW-1A08 — [Low] Helpers log under their own name

**Item:** CODE-REVIEW-1A08 — [Low] Helpers log under their own name (LOG-02)
**Branch:** `review/code-review-1a08-logger-categories`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

`RecoveryProgress`, `FrameCodeReader` and `CameraFrameHandler` log under their own names. Before, their lines were found under
the page or the scanner that builds them.

## Files/modules touched

- Modified: `RecoveryProgress.cs`, `FrameCodeReader.cs`, `CameraFrameHandler.cs`, `CameraXScanner.cs`, `RecoverViewModel.cs`,
  `ScanSessionViewModel.cs`, both applications' `ServiceCollectionExtensions.cs`, and the tests that build them
- Created: `tests/Enigma.HardCopy.TestSupport/RecordingLoggers.cs`

## Deviations & follow-ups

- `CameraFrameHandler` came with CODE-REVIEW-80B9 and had the same fault, so it is included.
- `DesktopHost.LogStarted`, a static method, still takes an `ILogger`: `App` hands it its own for the one line about the start.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the pages get a recovery with the right logger | The container builds `RecoveryProgress` and injects it | A page would otherwise take a logger that is not its own |
| Its lifetime | Transient | One recovery belongs to one page |
| The camera's two helpers | `CameraXScanner` takes the logger factory | It has to build them itself: they call back into it |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1179 passed**, 0 failed. Fix cycles used: 1 (three compile errors in
  tests). 3 tests added: the category of each helper's lines, in both containers and in the camera's handler.
- No constructor in `src/` takes a non-generic `ILogger` (searched).

## Documentation sweep

- Nothing stale.
