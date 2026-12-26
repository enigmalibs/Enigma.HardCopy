# CODE-REVIEW-605D — [Low] Pass the test token in fixtures

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-605d-fixture-test-token`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A cancelled or timed-out test run stops encoding.

## Finding

**TEST-03 — [Low] Two test fixtures drop the test's cancellation token** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `EncodeAsync` is awaited without `TestContext.Current.CancellationToken`, so a cancelled or timed-out run keeps encoding; the Core fixture passes it (`tests/Enigma.HardCopy.Core.UnitTests/RecoveryFixtures.cs:42`).

*Rule* — review-standards `reference/tests.md` §Isolation and determinism (*Cancellation ignored*); xunit-v3 *Writing tests*.

Locations, at `174706b`; earlier items of the run may have moved them:

- `tests/Enigma.HardCopy.Desktop.UnitTests/BackupFixtures.cs:42`
- `tests/Enigma.HardCopy.Recover.UnitTests/BackupFixtures.cs:42`

## Context & constraints

- The Core fixture passes the token already.

## Steps

1. Pass `TestContext.Current.CancellationToken` in both `BackupFixtures.EncodeAsync`.

## Acceptance criteria

- No `EncodeAsync` call in the test projects leaves the token at its default.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
