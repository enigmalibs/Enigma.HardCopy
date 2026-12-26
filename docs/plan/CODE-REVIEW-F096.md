# CODE-REVIEW-F096 — [Low] Assert.All fails on empty

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-f096-assert-all-empty`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A test that checks every item fails when there is none.

## Finding

**TEST-02 — [Low] `Assert.All` without `throwIfEmpty` on collections the code under test produced** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — each of these passes vacuously if the encoder, the codec or the reader returns nothing, which is one of the failures they are there to catch; no test in the solution uses `throwIfEmpty`.

*Rule* — review-standards `reference/tests.md` §Assertions (*Vacuous collection assertion*); xunit-v3 *New in 4.0*.

Locations, at `174706b`; earlier items of the run may have moved them:

- `tests/Enigma.HardCopy.Core.UnitTests/QrRendererTests.cs:90-92`
- `tests/Enigma.HardCopy.Core.UnitTests/BackupEncoderTests.cs:60`
- `tests/Enigma.HardCopy.Core.UnitTests/BackupEncoderTests.cs:77-82`
- `tests/Enigma.HardCopy.Core.UnitTests/BackupEncoderTests.cs:90-94`
- `tests/Enigma.HardCopy.Core.UnitTests/Base32Tests.cs:42`
- `tests/Enigma.HardCopy.Core.UnitTests/HeaderCodecTests.cs:41-43`
- `tests/Enigma.HardCopy.Core.UnitTests/RecoveryRoundTripTests.cs:48`
- `tests/Enigma.HardCopy.Core.UnitTests/ImageDecoderTests.cs:140`

## Steps

1. Add `throwIfEmpty: true` at the finding's locations, and at any `Assert.All` this run added over produced data.

## Acceptance criteria

- Every `Assert.All` over what the code under test produced passes `throwIfEmpty: true`.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
