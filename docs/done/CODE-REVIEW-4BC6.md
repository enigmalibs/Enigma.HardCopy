# CODE-REVIEW-4BC6 — [Medium] Styles for repeated setters

**Item:** CODE-REVIEW-4BC6 — XAML-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-4bc6-repeated-setter-styles`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

- `StackPanel.iconLabel` in the desktop's `App.axaml` lays out an icon and its label; thirteen hand-built rows use it.
- `TextBlock.dialogText` gives the error dialog's three texts their wrapping, width, alignment and colour.
- The *Add codes* button, the row that had drifted to a 14-pixel icon, looks like the other twelve.

## Files/modules touched

- Modified: `src/Enigma.HardCopy.Desktop/App.axaml`,
  `src/Enigma.HardCopy.Desktop/Views/{BackupView,RecoverView,ProgressOverlayCard,UnhandledErrorView}.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where `dialogText` lives | In the error view, not in `App.axaml` as planned | The view keeps its styles to itself, and nothing else uses this one |

## Deviations & follow-ups

- A comment in `ProgressOverlayCard.axaml` said an import cannot be cancelled. It can since CODE-REVIEW-3C44; corrected.
- The conflict panel of CODE-REVIEW-3B15, not seen on a screen at the time, was drawn here and looks as intended.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings (no `AVLN`), 0 errors, Android head included; **978 passed**, 0 failed. Fix cycles used: 0.
- Every page of both apps was drawn headless in 22 pictures, light and dark, before and after: they differ in the
  *Add codes* button and nowhere else.

## Documentation sweep

- Nothing stale.
