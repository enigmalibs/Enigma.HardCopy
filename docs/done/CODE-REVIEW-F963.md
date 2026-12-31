# CODE-REVIEW-F963 — [Low] Metadata code in the estimate

**Item:** CODE-REVIEW-F963 — [Low] Metadata code in the estimate (TEST-04)
**Branch:** `review/code-review-f963-metadata-in-estimate`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The page estimate counts in the metadata code, which records the file's name. With a very long name it is the longest code of a
backup at the Small density, and the estimate promised fewer pages than were printed.

## Files/modules touched

- Modified: `PageLayout.cs`, `BackupEncoder.cs`, `BackupViewModel.cs` and their tests

## Deviations & follow-ups

- None.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the metadata code is measured | One method of the encoder writes it, for the backup and for the estimate | A copy of the format could drift |
| The name in `PageLayout.Estimate` | A required argument | A caller that forgets it gets the old fault back |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1185 passed**, 0 failed. Fix cycles used: 1 (one test still used the
  old signature). 5 tests added.
- The review had the fault by arithmetic only. It is real: with 255 characters of three bytes, or 255 bars, the two rows at the
  Small density fail without the change. Medium and Large were right and still are.

## Documentation sweep

- Nothing stale.
