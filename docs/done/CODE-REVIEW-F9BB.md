# CODE-REVIEW-F9BB — No null-forgiving operator

**Item:** CODE-REVIEW-F9BB — STYLE-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-f9bb-null-forgiving`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The two `!` in production code are gone rather than explained: one loop takes the inner exception out of the pattern that found
it, and the task continuation captures its source instead of passing it through an untyped state.

## Files/modules touched

- Modified: `UnhandledErrorPolicy.cs`, `TaskExtensions.cs`

## Deviations & follow-ups

- None.


## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.
- Existing tests cover both: the message of a wrapped exception, and the reported source of a failed task.

## Documentation sweep

- Nothing stale.
