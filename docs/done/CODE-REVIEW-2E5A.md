# CODE-REVIEW-2E5A — [Medium] Log a failed clean-up

**Item:** CODE-REVIEW-2E5A — [Medium] Log a failed clean-up (LOG-01)
**Branch:** `review/code-review-2e5a-log-failed-cleanup`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

A partly written file that cannot be deleted is now a warning in the application's log, with the type of the failure and
without the file's name. It went to `Trace`, which nothing collects in a Release build.

## Files/modules touched

- Modified: `StorageProviderSaveTarget.cs`, `StorageProviderFileDialogService.cs`, `StorageProviderRecoveredFileSaver.cs`,
  the desktop's `ServiceCollectionExtensions.cs`
- Tests: `StorageProviderSaveTargetTests.cs`, and the callers of the changed constructors

## Deviations & follow-ups

- None. The other `Trace` call, in `UnhandledExceptionHooks.cs`, runs before a logger exists and stays, as the review says.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Whose logger | `ILogger<StorageProviderSaveTarget>`, handed through by the two services | The entry names the class it comes from |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1123 passed**, 0 failed. 2 tests added.
- Fix cycles used: 2. A test's constructor call that was missed, then a test container without logging.

## Documentation sweep

- Nothing stale.
