# CODE-REVIEW-E441 — One monospace font per app

**Item:** CODE-REVIEW-E441 — XAML-03 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-e441-monospace-resource`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Each app declares its fixed-pitch font once, as `MonospaceFontFamily` in `App.axaml`. Hashes, codes and stack traces all use it
through the `mono` class.

This turned out to be more than duplication. **On a Linux system with none of the listed fonts, and on Android, hashes were
drawn in a proportional font.** The lists ended in `monospace`, but in a list Avalonia takes a font only if its own name
contains the name asked for, and `monospace` is an alias for a font with another name. On its own the alias works.

- Desktop: the list gained the fonts of more Linux distributions (Noto Sans Mono, Adwaita Mono, Ubuntu Mono) and lost the alias.
- Phone: `monospace`, and nothing else.

## Files/modules touched

- Modified: `App.axaml`, `UnhandledErrorView.axaml`, `RecoverView.axaml` (Desktop); `App.axaml`, `MainView.axaml` (Recover);
  `PageViewTests.cs`, `MainViewTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Size of the hash on the phone's page | The normal text size instead of 12 | It takes two lines either way, and the save question already shows hashes at that size |
| The *Add codes* button | The normal font, set on the button | It sits inside the code box and inherited the box's font as soon as that one worked |

## Deviations & follow-ups

- On a Linux system with none of the eight fonts, hashes are still proportional.
- Android was read, not run: Avalonia's font lookup is the same code there, but no phone has shown the result yet.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.
- New tests in both apps draw `iiii` and `WWWW` and compare their widths. They are skipped where no such font is installed.
- Every page of both apps drawn before and after: the hashes, IDs and the code box changed, and the button after them on the
  phone moved by 6 pixels.

## Documentation sweep

- Comments in both `App.axaml` files and in `UnhandledErrorView.axaml`.
