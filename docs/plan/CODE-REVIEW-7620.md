# CODE-REVIEW-7620 — [Low] One test-support project

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7620-test-support`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Fixtures and test doubles the test projects share exist once.

## Finding

**TEST-04 — [Low] Fixtures and test doubles are duplicated across the test projects** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the test side mirrors SOLID-02: the same fixture and the same fakes are maintained two or three times, and TEST-03 is the same omission made twice.

*Rule* — review-standards `reference/tests.md` §Test code quality; `reference/solid.md` §Open/closed (*Copy-pasted variants*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `tests/Enigma.HardCopy.Desktop.UnitTests/BackupFixtures.cs:19`
- `tests/Enigma.HardCopy.Recover.UnitTests/BackupFixtures.cs:18`
- `tests/Enigma.HardCopy.Desktop.UnitTests/TestDoubles/FakeConfirmationService.cs:11`
- `tests/Enigma.HardCopy.Recover.UnitTests/TestDoubles/FakeConfirmationService.cs:7`
- `tests/Enigma.HardCopy.Desktop.UnitTests/TestDoubles/FakeNotificationService.cs:11`
- `tests/Enigma.HardCopy.Recover.UnitTests/TestDoubles/FakeNotificationService.cs:9`
- `tests/Enigma.HardCopy.Desktop.UnitTests/TestDoubles/FakeSaveTarget.cs:11`
- `tests/Enigma.HardCopy.Recover.UnitTests/TestDoubles/FakeSaveTarget.cs:11`
- `tests/Enigma.HardCopy.Core.UnitTests/TestDoubles/FixedBackupIdGenerator.cs:4`
- `tests/Enigma.HardCopy.Desktop.UnitTests/TestDoubles/FixedBackupIdGenerator.cs:9`
- `tests/Enigma.HardCopy.Recover.UnitTests/TestDoubles/FixedBackupIdGenerator.cs:9`

## Context & constraints

- SOLID-02 gave the apps shared types, so their fakes can be shared too.
- xunit.v3 test projects are executables, so the shared code goes in a plain library beside them.

## Steps

1. `tests/Enigma.HardCopy.TestSupport`, or the project TEST-01 created for the headless fixture: `BackupFixtures`, `FixedBackupIdGenerator`, `FakeSaveTarget`, and the notification and confirmation fakes.
2. Merge the differences: optional arguments in one `EncodeAsync`; one fake that covers both apps' use.
3. Remove the copies from the three test projects.

## Acceptance criteria

- None of the eleven locations declares its own copy any more.
- The same number of tests pass.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Doubles only one project uses.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
