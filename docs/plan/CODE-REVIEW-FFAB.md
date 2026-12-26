# CODE-REVIEW-FFAB — [Low] Split three oversized test files

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-ffab-split-test-files`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The test for a given rule is found by its file's name.

## Finding

**TEST-05 — [Low] Three test files exceed 500 lines** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — 656, 622 and 505 lines, each covering several behaviours of one class (adding codes, assembling, images, threading), which makes the test for a given rule slow to find.

*Rule* — review-standards `reference/tests.md` §Test code quality; `reference/style.md` §Usings and files (*Oversized files*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `tests/Enigma.HardCopy.Core.UnitTests/RecoverySessionTests.cs:15`
- `tests/Enigma.HardCopy.Recover.UnitTests/ScanSessionViewModelTests.cs:21`
- `tests/Enigma.HardCopy.Desktop.UnitTests/RecoverViewModelTests.cs:18`

## Context & constraints

- Last in the run: the earlier items add tests to all three files.

## Steps

1. Split `RecoverySessionTests`, `ScanSessionViewModelTests` and `RecoverViewModelTests` by behaviour, sharing their helpers through one internal type each.
2. Move tests without changing them.

## Acceptance criteria

- None of the resulting files exceeds 500 lines.
- The number of tests is unchanged.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
