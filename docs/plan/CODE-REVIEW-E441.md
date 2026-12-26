# CODE-REVIEW-E441 — [Low] One monospace font resource

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e441-monospace-resource`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Hashes, codes and stack traces use one font stack per app.

## Finding

**XAML-03 — [Low] The monospace font stack is declared four times, in two variants** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — three setters repeat one family list and the error view declares a different one, so hashes and stack traces can render in different fonts on the same machine; two elements also re-state `FontSize="12"` next to it.

*Rule* — review-standards `reference/xaml.md` §Resources.

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/App.axaml:89`
- `src/Enigma.HardCopy.Desktop/App.axaml:95`
- `src/Enigma.HardCopy.Recover/App.axaml:69`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:14`
- `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml:83-84`
- `src/Enigma.HardCopy.Recover/Views/MainView.axaml:125`

## Steps

1. One `FontFamily` resource in each `App.axaml`, used by the `.mono` styles and the error view.
2. The font size goes in the style, and the two literals go.

## Acceptance criteria

- Each app declares the family list once.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
