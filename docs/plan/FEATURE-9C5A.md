# FEATURE-9C5A — Small icon navigation rail

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-9c5a-small-rail`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The navigation is a narrow rail of small icons, like Enigma.TextEditor's, and the pages get the width.

## Context & constraints

- Enigma.TextEditor: a `NavigationView` with `PaneSize` 44 and a `ControlTheme` for `NavigationItem` in the window's resources: a 20 px icon without a label, whose name is the tooltip and the automation name.
- Today the rail is 90 wide, with a label under each icon.

## Steps

1. The same theme and size in `MainWindow.axaml`.
2. A headless test: the rail is narrow, shows no label, and each item keeps its name as a tooltip and for a screen reader.
3. `README.md`, *Getting around*: how the pages are named now.

## Acceptance criteria

- The rail is 44 wide with 20 px icons, and the three pages are reached as before.
- Every item says its name on hover and to a screen reader.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- The menu bar and the status bar of Enigma.TextEditor.
- The phone app, which has no rail.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How | The control library's rail with a local theme | The same solution as the app the spec names, so both look alike | A `PaneSize` alone, which cuts the labels; a new control |
| Labels | Gone, name in the tooltip | As in Enigma.TextEditor | Small labels under the icons |
