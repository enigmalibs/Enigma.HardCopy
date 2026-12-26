# CODE-REVIEW-E867 — [Low] Drop unused xmlns declarations

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e867-unused-xmlns`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The four Desktop views declare only the namespaces they use.

## Finding

**XAML-04 — [Low] Unused `xmlns:d` and `xmlns:mc` in four Desktop views** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the two prefixes and `mc:Ignorable="d"` are template leftovers: no `d:` attribute is used in these files.

*Rule* — review-standards `reference/xaml.md` §Resources (*Unused namespaces*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml:3-4`
- `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml:10`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:3-4`
- `src/Enigma.HardCopy.Desktop/Views/BackupView.axaml:9`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:3-4`
- `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml:9`
- `src/Enigma.HardCopy.Desktop/Views/SettingsView.axaml:3-4`
- `src/Enigma.HardCopy.Desktop/Views/SettingsView.axaml:9`

## Context & constraints

- Recover's `MainView` uses `d:DesignWidth` and keeps its own.

## Steps

1. Delete `xmlns:d`, `xmlns:mc` and `mc:Ignorable` from the four files.

## Acceptance criteria

- None of the four files mentions `mc:` or `d:`, and the build has no warning.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
