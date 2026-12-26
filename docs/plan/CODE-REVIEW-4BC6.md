# CODE-REVIEW-4BC6 — [Medium] Styles for repeated setters

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-4bc6-repeated-setter-styles`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The icon-and-label row and the error dialog's texts are each defined once.

## Finding

**XAML-01 — [Medium] Repeated setter groups: the icon-and-label row and the error dialog's texts** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the same horizontal `StackPanel` with `Spacing="8"`, a 16-pixel icon and a `TextBlock` is hand-built thirteen times, and the error dialog repeats `TextWrapping`, `MaxWidth="560"`, `HorizontalAlignment` and `Foreground` on three `TextBlock`s; one of the thirteen rows has already drifted to 14 pixels and `Spacing="6"`.

*Rule* — review-standards `reference/xaml.md` §Redundancy (*Repeated setter groups*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:27-30`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:34-37`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:68-71`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:101-104`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:108-111`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:138-141`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:144-147`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:51-54`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:75-78`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:87-90`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:93-96`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:99-102`
- `src/Enigma.HardCopy.Desktop/Views/ProgressOverlayCard.axaml:58-61`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:45-50`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:52-58`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:60-66`

## Context & constraints

- One of the thirteen rows has drifted to 14 pixels and `Spacing="6"`.

## Steps

1. Desktop `App.axaml`: `StackPanel.iconLabel` with a nested selector for its icon, and `TextBlock.dialogText`.
2. Replace the sixteen groups with `Classes`.

## Acceptance criteria

- None of the sixteen locations sets orientation, spacing, icon size, wrapping or maximum width itself.
- No `AVLN` warning in the build.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Replacing `PathIcon` (XAML-02).
- Other spacing (XAML-05).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The row that drifted | Aligned with the other twelve | Nothing explains the difference | A second style for one row |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
