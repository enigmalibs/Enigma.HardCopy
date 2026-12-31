# CODE-REVIEW-6F45 — [Medium] One bad image, not the import

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6f45-one-bad-image`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

An image that breaks the decoder costs that image only, and the list names it.

## Finding

**EXC-02 — [Medium] A decoder fault on one imported image ends the whole import** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `ImportOneAsync` turns four exception types into a line in the activity list and goes on to the next file. Anything else thrown while one image is decoded leaves the loop: an exception out of SkiaSharp or ZXing on a malformed picture, or an `OutOfMemoryException` on a scan near the 150-megapixel limit (about 600 MB as a bitmap, before the reader's own buffers). `ImportAsync` catches only cancellation, so the fault reaches the global handler as a generic error dialog, the remaining pages of the batch are not read, and no line says which file stopped it. The comment at line 336 promises the opposite.

*Rule* — review-standards `reference/exceptions.md` §UI command handlers (unhandled command failure), §Catch blocks.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:334`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:341`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:309`
- `src/Enigma.HardCopy.UI/Recovery/RecoveryProgress.cs:159-173`

## Steps

1. `ImportOneAsync`: a last `catch` for everything but cancellation, logged with the file's name, with the same line in the list.
2. Tests: an unexpected exception in the middle of a batch, and cancellation still ending it.

## Acceptance criteria

- The images after the broken one are read.
- Cancelling still stops the import.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `OutOfMemoryException` | Caught like the others | The one large allocation failed, so there is memory to go on with | Letting it end the import |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
