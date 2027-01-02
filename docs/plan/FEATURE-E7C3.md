# FEATURE-E7C3 — Enigma shell window

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The desktop app runs in the `ShellWindow` of Enigma.Avalonia.Desktop 1.6.0. Its title bar has the icon and the title on the left, and on the right a button for the theme, one for *About* and one for the settings. The navigation is the shell's bar, on the left, with small icons and tooltips. What the window shows, and where, is chosen in a *Shell* section of the settings page and kept.

## Context & constraints

- **No menu bar and no status bar** exist in the app, so neither is added. The shell's right panel is not used: the recovery page keeps its own columns.
- `NavigationService` chooses the whole page, so `AddNavigationBar` can be given the service: the shell then shows the bar and the page.
- The shell draws its hosts in the order dialog, overlay, info bar. This app needs the **dialog over the overlay**: a question asked while a run is in progress would otherwise be under the scrim.
- Rounded corners and the shadow are drawn by Avalonia on Linux (X11) only. Windows and macOS draw their own frame.
- The library is built on Avalonia 12.1.4 and runs here on 12.2.2. Its shell has never been run on Windows or macOS, its own notes say.
- The Android app uses the same package for its theme. It has no window.
- Settings are written by `SettingsViewModel` as a whole new object, which would drop any setting it does not know.

## Decisions

- The shell's settings live in `settings.json` with the theme, each with a default. `FormatVersion` stays 1: a 1.7.0 file loads here, and 1.7.0 ignores the new keys.
- One object holds the settings in use and writes them. The settings page, the title bar and the window all follow it.
- The app's own enums name the sides and the displays in the file, not the library's types.

## PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Status:** DONE

1. `Directory.Packages.props`: 1.4.0 → 1.6.0, and the comment above it.
2. `MainWindow.axaml`: the rail's `SmallIconWithTooltip` in place of the window's own item theme and tooltip style.
3. The tests of the rail follow.

**Acceptance criteria**

- The rail is 44 wide, without labels, each entry with its name as tooltip and for a screen reader.
- The Android app builds with the new package.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE02 — Shell window and navigation bar

**Status:** DONE

1. `MainWindow` is a `ShellWindow`: icon and title in the title bar, corner radius 6.
2. The navigation bar through `AddNavigationBar` with the service, on the left, `SmallIconWithTooltip`.
3. The hosts are the shell's, with the sizes of the dialog kept, and the dialog and the info bar above the overlay.
4. Tests: the title bar, the bar's side and display, the page following the service, no right panel, no menu, no status bar, the order of the hosts.

**Acceptance criteria**

- The three pages are reached as before, and a failed navigation is still logged.
- A dialog opened over the progress overlay is on top of it and answers to a click.
- The window is looked at in both themes.

## PHASE03 — Title bar buttons

**Status:** DONE

1. `IThemeService` says whether the dark theme is on screen, and when that changes.
2. Theme, *About* and *Settings*, in this order, as `ShellTitleBarButton`s with a tooltip and an accessible name.
3. The theme button brings the other theme and stores it. The choice on the settings page follows, and the other way round.
4. Tests for the three buttons, from *System* too.

**Acceptance criteria**

- Each button does what it says, and waits while a dialog is open.
- A theme chosen in one place is the one shown in the other, and after a restart.

## PHASE04 — Shell settings, stored and applied

**Status:** DONE

1. `AppSettings`: icon, title, the three buttons, side and display of the navigation bar, corner radius, with defaults and validation.
2. One holder of the settings in use, which changes one of them without losing the others.
3. The window follows it, at start and while it runs.
4. Tests: the file of 1.7.0, a round trip, a value out of range or unknown, a theme change that keeps the shell's settings.

**Acceptance criteria**

- Each setting written in `settings.json` by hand is applied at the next start.
- A file without them gives the defaults of this plan.

## PHASE05 — Shell section on the settings page

**Status:** TODO

1. A *Shell* card with a row for each setting, applied at once and saved.
2. The row of the corners on Linux only.
3. Tests in the real window. `README.md`, *Getting around* and *Settings*.

**Acceptance criteria**

- Every setting of PHASE04 can be changed on the page, shows its effect at once, and is there after a restart.
- The page is looked at in both themes.

## Out of scope

- The size and the place of the window, which are not remembered today either.
- The Android app's own screen.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The theme button | Brings the opposite of what is on screen, and is saved as *Light* or *Dark* | The spec asks for a light/dark switch; *System* stays on the settings page | A cycle through three choices, whose next step the icon could not show |
| What can be changed | Icon, title, each button, side and display of the navigation bar, corners | "All that" in the spec | The navigation bar only |
| Corner radius | 6, from 0 to 16 | Relatively small, as the spec asks; the library's own default is 8 | 8 |
| The corners' row elsewhere than on Linux | Not shown | It would change nothing there | A row that is disabled |
| A change on the page | Applied and saved at once | As the theme is today | A *Save* button |
| The hosts' order | Put right by a style on the shell's template parts | The parts are named, and the app's rule is tested | The library's order, which hides a question under the scrim |
| *Reset to defaults* | None | Not asked for, and the page has none today | A button on the card |
