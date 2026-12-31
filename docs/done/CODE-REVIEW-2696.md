# CODE-REVIEW-2696 — [Low] One file of shared styles

**Item:** CODE-REVIEW-2696 — [Low] One file of shared styles (XAML-01)
**Branch:** `review/code-review-2696-shared-styles`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The style classes both applications use are now in `SharedStyles.axaml` of the shared UI library, which builds dialogs with
them. Each `App.axaml` includes the file and keeps what is its own.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/Styles/SharedStyles.axaml`; `SharedDialogTests.cs` in both applications' tests
- Modified: both `App.axaml`; `Enigma.HardCopy.UI.csproj` (its description)

## Deviations & follow-ups

- None.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The fixed-pitch font | Still defined by each application, looked up when used | Which families exist depends on the system |
| Size of `h2`, width of `field` | In each `App.axaml`, after the include | They differ on purpose |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1176 passed**, 0 failed. Fix cycles used: 0. 2 tests added; the phone's
  fails without the include.
- Looks as before: 16 pictures of the pages and of every class, both applications, light and dark, are identical to the
  pixel before and after.
- Android 16 emulator, Release build, on the emulator's own display: the start page is drawn with the shared styles, like the
  page of 1.6.0.

## Documentation sweep

- Nothing stale.
