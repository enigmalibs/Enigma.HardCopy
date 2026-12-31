# CODE-REVIEW-D28D — [Medium] Read a close-up photograph

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d28d-close-up-photograph`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A photograph of one code, taken close up, is read by the desktop app.

## Finding

**TEST-03 — [Medium] An imported close-up photograph of one code gets only the pure-barcode pass** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — For an imported image the decoder runs the multi-symbol detector, then one fallback with `PureBarcode = true`. By the type's own remarks the multi-symbol detector cannot locate a symbol that fills the image, and a pure-barcode read assumes an upright, undistorted symbol: a rendered or exported one. A photograph of one code taken close up is neither. The desktop app is therefore likely to answer "no codes" for exactly the picture a user takes to retry one unreadable code, which leaves about 1,700 characters to type at the default density. The camera path already has the missing step, a detector-based single read (line 163). No test imports a photographed single symbol, so neither behaviour is pinned. Not executed here: the review is read-only.

*Rule* — review-standards `reference/tests.md` §Presence (happy path only).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/ImageDecoder.cs:168-187`
- `src/Enigma.HardCopy.Core/ImageDecoder.cs:163`
- `tests/Enigma.HardCopy.Core.UnitTests/ImageDecoderTests.cs:21-29`

## Steps

1. `ReadCodes(SKBitmap)`: a detector-based single read between the two passes that exist.
2. Tests: one symbol, a few degrees rotated and with perspective, as an image and as a frame.

## Acceptance criteria

- A case that is not read today is read, and pinned.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
