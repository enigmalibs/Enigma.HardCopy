# CODE-REVIEW-957A — [Low] Information log trail

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-957a-information-trail`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A console log shows what the app had done before something went wrong.

## Finding

**LOG-02 — [Low] Nothing is logged at `Information`: no startup line, no trail of completed operations (divergence)** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the solution logs failures only, so a console log of a session that went wrong shows the error without what the app had done before it.

*Rule* — review-standards `reference/logging.md` §Levels (`Information`) and §Boundaries; *Severities* (consistent divergence).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/App.axaml.cs:50-51`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:336-337`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:470-475`

## Context & constraints

- The log must never hold a file name, a hash or a code.

## Steps

1. One `Information` line at Desktop startup: version and theme.
2. One per completed backup (codes, pages) and per completed recovery (codes, verified or not), in both apps.
3. Tests: the line is written, and holds neither the file name nor the hash.

## Acceptance criteria

- One line per completed operation, counts only.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- A log file: the apps write none by decision.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
