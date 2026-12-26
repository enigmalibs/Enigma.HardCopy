# CODE-REVIEW-FFAB — Long test files split

**Item:** CODE-REVIEW-FFAB — TEST-05 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-ffab-split-test-files`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The three test files of more than 500 lines are split by behaviour. The longest one left has under 400.

| Before | After | Shared by them |
|---|---|---|
| `RecoverySessionTests` | the same, `RecoverySessionConflictTests`, `RecoverySessionAssemblyTests` | `RecoverySessionFixtures` |
| `ScanSessionViewModelTests` | the same, `ScanSessionSaveTests`, `ScanSessionCheckTests` | `ScanSessionTestBase` |
| `RecoverViewModelTests` | the same, `RecoverViewModelAssemblyTests`, `RecoverViewModelImportTests`, `RecoverViewModelConflictTests` | `RecoverViewModelFixtures` |

The tests moved as they were: same names, same bodies, same number.

## Files/modules touched

- Created: the ten new files of the table
- Modified: `RecoverySessionTests.cs`, `ScanSessionViewModelTests.cs`, `RecoverViewModelTests.cs`; `PageViewTests.cs` and
  `RecoverViewModelShellTests.cs`, which borrow one of the helpers

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What the scan session's tests share | A public abstract base class, not an internal type | They work on five doubles kept in fields; xUnit wants test classes public, and so their base |

## Deviations & follow-ups

- The section banners inside the old files are gone: the file names say it now.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed, as many as before. Fix cycles used: 0.
- Old and new files compared line by line: nothing is missing, added or changed but the headers, the banners and the visibility
  of the shared helpers.

## Documentation sweep

- Nothing stale.
