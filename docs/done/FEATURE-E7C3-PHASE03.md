# FEATURE-E7C3-PHASE03 — Title bar buttons

**Item:** FEATURE-E7C3 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Three buttons stand on the right of the title bar, before the window's own:

- **Theme:** the light theme while the dark one is on screen, and the other way round. The choice is saved, and the one on the settings page follows.
- **About:** the About dialog.
- **Settings:** the settings page, as its entry in the navigation bar does.

`IThemeService` says which theme is on screen, and when that changes, the system's theme included.

## Files/modules touched

- Modified:
  - `src/Enigma.HardCopy.Desktop/Services/IThemeService.cs`, `ThemeService.cs`
  - `src/Enigma.HardCopy.Desktop/ViewModels/SettingsViewModel.cs`, `MainWindowViewModel.cs`
  - `src/Enigma.HardCopy.Desktop/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.HardCopy.Desktop/Resources/Strings.cs`, `Strings.resx`
  - `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml`, `SettingsView.axaml` (a comment)
  - `tests/Enigma.HardCopy.Desktop.UnitTests/`: `SettingsViewModelTests.cs`, `MainWindowViewModelTests.cs`, `Services/ThemeServiceTests.cs`, `Views/ShellViewTests.cs`, `TestDoubles/FakeThemeService.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-E7C3.md`
- Created:
  - `docs/done/FEATURE-E7C3-PHASE03.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The icon of the theme button | That of the theme a click brings: a sun in the dark | The tooltip says the same: *Switch to the light theme* |
| Who switches the theme | The settings page's ViewModel, by the property its selector uses | One place applies and saves a choice, so the button and the page cannot disagree |

## Deviations & follow-ups

- The shell disables the three buttons while a dialog or the progress overlay is open.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong. `README.md` tells of the buttons in PHASE05, with the section on the settings.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **This dev:** 0 warnings, 0 errors, Android head included; **1211 passed**, 0 failed, 0 skipped.
- 7 tests added: the buttons' place, names and order; the theme there and back, with the settings page; the settings page; the About dialog, with the buttons waiting; the theme service on the real application; the switch from *System*, and a system that changes its theme.
- Looked at from headless runs of the real application, in both themes. The theme chosen by the button is in `settings.json`.
