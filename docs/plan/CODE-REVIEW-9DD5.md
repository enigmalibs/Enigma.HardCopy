# CODE-REVIEW-9DD5 — [Low] Field-based SelectedTheme

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-9dd5-field-selected-theme`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

`SettingsViewModel` has no hand-written backing field.

## Finding

**MVVM-02 — [Low] `SettingsViewModel` declares a manual backing field** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `_selectedTheme` exists so the constructor can set the stored theme without triggering the setter's apply-and-save; the reason is documented, but it is the one property in the solution that leaves the `field`-based shape.

*Rule* — communitytoolkit-mvvm *Observable properties* ("No manually declared backing fields").

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/SettingsViewModel.cs:37`
- `src/Enigma.HardCopy.Desktop/ViewModels/SettingsViewModel.cs:78-83`

## Context & constraints

- The field exists so that setting the stored theme does not apply and save it again.

## Steps

1. `SelectedTheme` uses `field` and `SetProperty`, and ignores `null`.
2. Apply and save move to a handler subscribed at the end of the constructor.

## Acceptance criteria

- Constructing the ViewModel saves nothing; changing the theme applies and saves once.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
