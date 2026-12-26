# CODE-REVIEW-9DD5 — `field` for the selected theme

**Item:** CODE-REVIEW-9DD5 — MVVM-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-9dd5-field-selected-theme`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`SettingsViewModel.SelectedTheme` has the shape of every other property: `field` and `SetProperty`, no backing field of its own.

Applying and saving a choice moved to a handler that the constructor subscribes last, so showing the stored theme still
neither repaints nor writes.

## Files/modules touched

- Modified: `SettingsViewModel.cs`

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1080 passed**, 0 failed. Fix cycles used: 0.
- No new test: `SettingsViewModelTests` already pins every case (construction, one change, the same choice again, null).

## Documentation sweep

- Nothing stale.
