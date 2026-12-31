# CODE-REVIEW-2696 — [Low] One file of shared styles

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2696-shared-styles`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The classes both apps share are declared once, in the library that uses them.

## Finding

**XAML-01 — [Low] The shared style classes are duplicated in both `App.axaml`, and the UI library depends on them by name** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — Both applications declare the same class vocabulary (`h1`, `h2`, `body`, `hint`, `field`, `value`, `mono`, `card`, `notice`, the three severity classes) in their own `App.axaml`, setter for setter but for three sizes. The shared UI library builds dialog content with `field`, `value` and `mono`, so it depends on styles it does not own: a rename in one application, or a third host, silently loses the formatting of the hash comparison in the unverified-save dialog.

*Rule* — review-standards `reference/xaml.md` §Redundancy, §Resources.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/App.axaml:65-170`
- `src/Enigma.HardCopy.Recover/App.axaml:44-115`
- `src/Enigma.HardCopy.UI/Services/ConfirmationService.cs:117`
- `src/Enigma.HardCopy.UI/Services/ConfirmationService.cs:121-122`

## Steps

1. A styles file in `Enigma.HardCopy.UI` with the common classes; a `StyleInclude` in both `App.axaml`.
2. Each `App.axaml` keeps what differs: the page, the `h2` size, `field`'s width, the phone's buttons, the desktop's own classes.
3. A test that the dialog of the shared library is drawn with the classes in both apps.

## Acceptance criteria

- No class is declared twice with the same setters.
- The pages of both apps look as before.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
