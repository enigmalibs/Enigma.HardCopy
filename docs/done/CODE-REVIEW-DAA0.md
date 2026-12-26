# CODE-REVIEW-DAA0 — `ei:Icon` in own markup

**Item:** CODE-REVIEW-DAA0 — XAML-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-daa0-ei-icon-slots`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every icon in the two apps' own markup is an `<ei:Icon Kind="…"/>`, so all of them share one optical grid. No `PathIcon` is left.
The icon slots of the library's controls (settings cards, dialogs, navigation) need a geometry and keep it.

## Files/modules touched

- Modified: `BackupView.axaml`, `RecoverView.axaml`, `ProgressOverlayCard.axaml`, `App.axaml`, `AppIcons.cs` (Desktop);
  `MainView.axaml` (Recover)
- Deleted: `AppIcons.cs` (Recover), which had no user left

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Size next to a label | A box of 20 pixels, not 16 | A glyph has air around it in its box; at 16 the icons came out visibly smaller and "PDF" was unreadable |
| The phone's header icon | A box of 48, with a margin that takes the air back | It is a logo on its own: it keeps the size it had and lines up with the cards |

## Deviations & follow-ups

- Labels moved 4 pixels to the right, and the box for typed codes is 3 pixels taller.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1091 passed**, 0 failed. Fix cycles used: 0.
- Every page of both apps drawn before and after, light and dark. Only the icons and what stands next to them changed.

## Documentation sweep

- `AppIcons` and `BackupView.axaml` explained the two routes to an icon; both now describe the one in use.
