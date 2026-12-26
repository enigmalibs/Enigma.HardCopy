# CODE-REVIEW-E97F — Named spacings

**Item:** CODE-REVIEW-E97F — XAML-05 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-e97f-spacing-resources`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The gaps of 8, 10 and 12 pixels are named after what they separate, once per app in `App.axaml`:

| Name | Desktop | Phone | Separates |
|---|---|---|---|
| `RowSpacing` | 8 | 8 | the parts of a row, a heading and its text; on the phone also the rows of a card |
| `CardSpacing` | 10 | — | the rows of a card |
| `SectionSpacing` | 12 | 12 | blocks and buttons that stand on their own |

## Files/modules touched

- Modified: `App.axaml`, `BackupView.axaml`, `RecoverView.axaml`, `ProgressOverlayCard.axaml`, `UnhandledErrorView.axaml`
  (Desktop); `App.axaml`, `MainView.axaml` (Recover)

## Deviations & follow-ups

- Gaps used in a single place keep their number: 2 on the phone, 3, 5 and 14 in the About dialog, and the page's 16.
  `ConfirmationService` builds its dialog in C# and has its own 12.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.
- Every page of both apps drawn before and after, light and dark: all 22 pictures are identical.

## Documentation sweep

- Nothing stale.
