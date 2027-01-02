# FEATURE-E7C3-PHASE04 — Shell settings, stored and applied

**Item:** FEATURE-E7C3 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

What the window has around the page is in `settings.json`, under `shell`, and the window follows it at start and while it runs: the icon, the title and each of the three buttons of the title bar, the side and the look of the navigation bar, and the radius of the corners.

- `CurrentSettings` holds the settings in use. Each part of the app changes its own value there, and the whole is written. Before, choosing a theme wrote a new file with the theme alone.
- A radius out of range is brought to the nearest on offer, 0 to 16. An unknown side or look gives the defaults and a warning, as an unknown theme does.
- The format version stays 1: a file of 1.7.0 keeps its theme, and 1.7.0 ignores the new keys.

## Files/modules touched

- Created:
  - `src/Enigma.HardCopy.Desktop/Settings/`: `ShellSettings.cs`, `NavigationSide.cs`, `NavigationDisplay.cs`, `CurrentSettings.cs`
  - `src/Enigma.HardCopy.Desktop/ViewModels/ShellSettingsViewModel.cs`
  - `tests/Enigma.HardCopy.Desktop.UnitTests/`: `ShellSettingsViewModelTests.cs`, `Settings/CurrentSettingsTests.cs`
  - `docs/done/FEATURE-E7C3-PHASE04.md`
- Modified:
  - `src/Enigma.HardCopy.Desktop/Settings/AppSettings.cs`, `AppSettingsStore.cs`
  - `src/Enigma.HardCopy.Desktop/App.axaml.cs`, `Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.HardCopy.Desktop/ViewModels/SettingsViewModel.cs`, `MainWindowViewModel.cs`
  - `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml`, `MainWindow.axaml.cs`
  - `tests/Enigma.HardCopy.Desktop.UnitTests/`: `SettingsViewModelTests.cs`, `MainWindowViewModelTests.cs`, `Settings/AppSettingsStoreTests.cs`, `Hosting/ServiceCollectionExtensionsTests.cs`, `Views/PageViewTests.cs`, `Views/ShellViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-E7C3.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Settings as classes or records | Records | A change is a copy with one value replaced, and two equal settings need no write |
| The icon when it is hidden | Its place goes too, by a style | The shell gives the place a margin of its own, which would push the title |

## Deviations & follow-ups

- 1.7.0 reads the new file, but choosing a theme in it writes the file without the `shell` part.
- Fix cycles used: 2 of 3: two missing `using` lines, then a test that looked for the hidden icon where it is not.

## Documentation sweep

- Nothing became wrong yet. `README.md` tells of the settings in PHASE05, with the page that changes them.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **This dev:** 0 warnings, 0 errors, Android head included; **1241 passed**, 0 failed, 0 skipped.
- 30 tests added: the file (1.7.0's, a round trip, unknown values, the radius), the holder, each setting stored alone, the theme change that keeps the rest, and the real window at start and while it runs.
- The application was started with three files written by hand: a bar at the top without an icon, one on the right without a title, and corners of 16 on a private X11 screen. Each was applied.
