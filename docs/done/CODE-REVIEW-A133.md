# CODE-REVIEW-A133 — Batched activity entries

**Item:** CODE-REVIEW-A133 — PERF-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-a133-batch-activity`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

One imported image, or one paste, changes the recovery page's activity list once instead of once per code. Newest first and the
limit of 500 entries are as before.

## Files/modules touched

- Created: `ActivityLog.cs`, `ActivityLogTests.cs`
- Modified: `RecoverViewModel.cs`, `RecoverViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The one change | An insertion of all entries; a reset once old entries fall off the end | An insertion keeps the reader's place in the list, but one event cannot tell of both |
| A page whose codes change the total | A second change, for the warning about it | It is found out when the page is refreshed, after the codes are in |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1089 passed**, 0 failed. Fix cycles used: 0.
- One test shows the list in a real `ListBox` and checks the rows after an insertion and after a reset.

## Documentation sweep

- Nothing stale.
