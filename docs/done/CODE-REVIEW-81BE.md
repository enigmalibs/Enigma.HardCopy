# CODE-REVIEW-81BE — Log levels that match the event

**Item:** CODE-REVIEW-81BE — LOG-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-81be-log-levels`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

An estimate that fails because of the chosen density is logged as a warning: the page says so, and the user picks another one.

The other half of the finding, the exception that ends the process, has been logged at `Critical` since CODE-REVIEW-320C, with
a test (`AnAppDomainError_IsLoggedAsCritical_ButNoDialogComes`).

## Files/modules touched

- Modified: `BackupViewModel.cs`, `ChunkSizeOption.cs` (its constructor is internal, for the test), `BackupViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Provoking a failure that no density on offer causes | A density only the test has | It takes the same path without a hook in the ViewModel |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1063 passed**, 0 failed. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
