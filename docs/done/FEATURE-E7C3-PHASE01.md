# FEATURE-E7C3-PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Item:** FEATURE-E7C3 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The app uses Enigma.Avalonia.Desktop 1.6.0. Its rail draws small icons with tooltips itself, so the window's own theme for the entries and its tooltip style are gone. What stays is the accessible name of each entry, which the library does not set.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml`
  - `tests/Enigma.HardCopy.Desktop.UnitTests/Views/ShellViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-E7C3.md`
- Created:
  - `docs/done/FEATURE-E7C3-PHASE01.md`

## Deviations & follow-ups

- The selected entry has an accent bar and a tint now, and the icons are 18 px instead of 20: the library's look.
- For Enigma.Avalonia.Desktop: an entry whose title is only a tooltip has no accessible name.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong: *Getting around* in `README.md` still describes the rail.

## Build/test evidence

- **Baseline of the run:** full build with the Android head, 0 warnings, 0 errors; **1201 passed**, 0 failed, 0 skipped.
- **This dev:** 0 warnings, 0 errors, Android head included; **1201 passed**, 0 failed, 0 skipped.
- The test of the rail now looks for labels that are visible: the library keeps the hidden ones in the tree.
- The window was looked at in the light theme, from a headless run of the real application.
