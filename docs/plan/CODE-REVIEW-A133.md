# CODE-REVIEW-A133 — [Low] Batch the activity entries

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-a133-batch-activity`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

An import or a paste changes the activity list once, not once per code.

## Finding

**PERF-01 — [Low] The activity list inserts at the front of a bound `ObservableCollection`, once per entry** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — every code of an import or a paste shifts up to 500 items and raises one collection change the list re-lays out; a folder of scans produces thousands of them in a row. Bounded by `MaxActivityEntries`, hence Low.

*Rule* — review-standards `reference/performance.md` §Collections (*`ObservableCollection` bulk mutation*, *Wrong collection*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:533-540`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:349-353`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:377-380`

## Context & constraints

- The list is newest-first and keeps 500 entries.

## Steps

1. Collect one image's or one paste's entries, keep the newest 500, and apply them in one collection change.
2. Test: one paste raises one change, and order and limit are as before.

## Acceptance criteria

- A paste of several codes raises one `CollectionChanged`.
- The order and the 500 limit are unchanged.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Virtualising the list.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Batch size | One image or one paste | The user sees each page's result as it is read | One batch for the whole import, which would show nothing until the end |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
