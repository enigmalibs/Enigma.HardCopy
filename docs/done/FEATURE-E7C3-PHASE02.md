# FEATURE-E7C3-PHASE02 — Shell window and navigation bar

**Item:** FEATURE-E7C3 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The main window is the library's `ShellWindow`.

- Its title bar shows the application's icon and the title on the left.
- The navigation bar is added with `AddNavigationBar` and the app's navigation service, on the left, with small icons and tooltips. The page is the window's content.
- The hosts are the shell's. A style keeps this app's order: overlay, dialog, banner. The shell's own template draws the overlay over the dialog.
- The corner radius is 6. Avalonia applies it on Linux (X11) only.
- No menu bar, no status bar, and the shell's right panel is not set.

## Files/modules touched

- Created:
  - `src/Enigma.HardCopy.Desktop/Assets/app-40.png`
  - `docs/done/FEATURE-E7C3-PHASE02.md`
- Modified:
  - `src/Enigma.HardCopy.Desktop/App.axaml.cs`
  - `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml`, `MainWindow.axaml.cs`
  - `tests/Enigma.HardCopy.Desktop.UnitTests/AppIconTests.cs`, `Views/ShellViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-E7C3.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The size of the window | 800 high instead of 760, at least 600 instead of 560 | The title bar is inside the window now, and the pages keep their room |
| The icon of the title bar | The 40-pixel frame of `app.ico`, as `app-40.png`, drawn at 20 | As sharp at 200% |
| When the navigation bar is added | As the window gets its ViewModel | The ViewModel holds the navigation service, and the window is made without arguments |

## Deviations & follow-ups

- On X11 the window opens 40 px right of and below the centre of the screen: Avalonia centres it without the room of its shadow. For Enigma.Avalonia.Desktop.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **This dev:** 0 warnings, 0 errors, Android head included; **1204 passed**, 0 failed, 0 skipped.
- 4 tests added, 1 replaced: the title bar's icon and title, the bar's side and display with no other bar or panel, the hosts' order by what answers to a click, and the icon's frame.
- The application was run on a private X11 screen with Avalonia 12.2.2 (the library is built on 12.1.4): it draws its frame and its rounded corners. Both themes were looked at in headless runs.
