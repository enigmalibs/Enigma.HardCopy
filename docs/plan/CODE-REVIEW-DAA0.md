# CODE-REVIEW-DAA0 — [Low] ei:Icon in content slots

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-daa0-ei-icon-slots`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Icons in the apps' own markup share one optical grid and follow the theme.

## Finding

**XAML-02 — [Low] Icons in own markup are `PathIcon` + geometry rather than `<ei:Icon>` (divergence)** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — a geometry carries no view box, so each `PathIcon` zooms its glyph's ink bounds into the 16-pixel slot and the icons do not share one optical grid; the theme-following the comment at `BackupView.axaml:126-132` relies on is something `<ei:Icon>` gives as well.

*Rule* — enigma-icons-avalonia *The one decision in this library* and gotcha 1; review-standards *Severities* (consistent divergence).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:28`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:35`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:69`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:102`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:109`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:139`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:145`
- `src/Enigma.HardCopy.Desktop/Views/ProgressOverlayCard.axaml:59`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:52`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:76`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:88`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:94`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:100`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:33-37`

## Context & constraints

- `IconData` slots need a geometry and keep `{ei:IconGeometry}`.

## Steps

1. Replace the `PathIcon`s of the finding with `<ei:Icon Kind="…"/>`, sized by the XAML-01 style.
2. Adjust that style's icon selector and the comment in `BackupView.axaml`.
3. The view smoke tests cover the result.

## Acceptance criteria

- No `PathIcon` is left in either app's views.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
