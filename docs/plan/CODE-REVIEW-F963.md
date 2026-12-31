# CODE-REVIEW-F963 — [Low] Metadata code in the estimate

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-f963-metadata-in-estimate`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The estimate never promises fewer pages than the document needs, whatever the file is called.

## Finding

**TEST-04 — [Low] `PageLayout.Estimate` leaves the metadata code out of its "worst case"** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `Estimate` documents itself as the worst case that "never promises fewer pages than the real document needs", but sizes the cell from a full data chunk only. The metadata code grows with the file name. At the Small density a name of a few hundred UTF-8 bytes (about 440 by arithmetic, not executed: a long CJK name, or one full of escaped characters) makes the metadata code the longest one; the real layout moves to a larger symbol with fewer codes per page, and the page count shown before generating is too low. The test that pins the promise uses a nine-character name.

*Rule* — review-standards `reference/tests.md` §Presence (happy path only).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/PageLayout.cs:233-240`
- `src/Enigma.HardCopy.Core/PageLayout.cs:267-274`
- `tests/Enigma.HardCopy.Core.UnitTests/PageLayoutTests.cs:215`

## Steps

1. `PageLayout.Estimate` takes the file name, and sizes the cell for the longer of the chunk code and the metadata code, measured through the real codecs.
2. The backup page passes the name.
3. A long-name row per density in the test that pins the promise.

## Acceptance criteria

- The estimate holds for a long CJK name at the Small density, where it fails today.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
