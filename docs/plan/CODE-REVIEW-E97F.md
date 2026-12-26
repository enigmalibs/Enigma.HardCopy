# CODE-REVIEW-E97F — [Low] Named spacing resources

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e97f-spacing-resources`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The rhythm of both apps' pages is changed in one place per app.

## Finding

**XAML-05 — [Low] Magic spacing literals** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `Spacing="8"`, `"10"` and `"12"` are written out 21 times here, on top of the twelve `8`s of the XAML-01 rows; a change of rhythm means finding each one.

*Rule* — review-standards `reference/xaml.md` §Resources (*Magic spacing*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:87`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:36`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:75`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:79`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:98`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:130`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:26`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:67`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:100`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:48`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:64`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:113`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:120`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:32`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:106`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:136`
- `src/Enigma.HardCopy.Desktop/Views/ProgressOverlayCard.axaml:24`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:85`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:43`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:32`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:45`

## Context & constraints

- `StackPanel.Spacing` takes an `x:Double`.

## Steps

1. Name the three spacings by role (row, card, section) as `x:Double` resources in each `App.axaml`.
2. Use them at the 21 locations and in the XAML-01 styles.

## Acceptance criteria

- None of the 21 locations holds a literal spacing.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Margins and paddings, which the finding does not list.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
