# CODE-REVIEW-E867 — Unused design-time namespaces

**Item:** CODE-REVIEW-E867 — XAML-04 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-e867-unused-xmlns`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`MainWindow`, `BackupView`, `RecoverView` and `SettingsView` no longer declare the `d:` and `mc:` namespaces that nothing in them
used. The phone's `MainView` sets a design size with `d:` and keeps them.

## Files/modules touched

- Modified: `MainWindow.axaml`, `BackupView.axaml`, `RecoverView.axaml`, `SettingsView.axaml`

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
