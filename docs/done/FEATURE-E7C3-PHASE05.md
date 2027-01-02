# FEATURE-E7C3-PHASE05 — Shell section on the settings page

**Item:** FEATURE-E7C3 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The settings page has a *Shell* card between *Appearance* and *About*, with a row for each of the eight shell settings: the side and the entries of the navigation bar, the icon, the title and the three buttons of the title bar, and the rounded corners. Each applies and is saved at once.

The corners' row is there on Linux only. Elsewhere the system draws the window's frame, and the setting would change nothing.

## Files/modules touched

- Created:
  - `src/Enigma.HardCopy.Desktop/ViewModels/SettingOption.cs`
  - `docs/done/FEATURE-E7C3-PHASE05.md`
- Modified:
  - `README.md`
  - `src/Enigma.HardCopy.Desktop/ViewModels/ShellSettingsViewModel.cs`
  - `src/Enigma.HardCopy.Desktop/Views/SettingsView.axaml`
  - `src/Enigma.HardCopy.Desktop/Resources/Strings.cs`, `Strings.resx`
  - `tests/Enigma.HardCopy.Desktop.UnitTests/ShellSettingsViewModelTests.cs`, `Views/ShellViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-E7C3.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The field of the corners | `NumericUpDown`, not the library's `IntEditor` | The editor has no limits and no steps |
| All three buttons can be hidden | Yes | The navigation bar, which cannot be hidden, always leads to the settings |

## Deviations & follow-ups

- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`: *Getting around* (the title bar's buttons), *Settings* (the new section, the theme button, what deleting the file does), and "navigation bar" for "rail", the name the settings page uses.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **This dev:** 0 warnings, 0 errors, Android head included; **1245 passed**, 0 failed, 0 skipped.
- 4 tests added: every control of the card in the real window, with its effect and what is stored; the selectors offer every value; an empty control is not a choice; the corners' row.
- The real application, headless: two switches and the corners changed with the mouse were in `settings.json`, and were as changed after a restart. The page was looked at in both themes.
