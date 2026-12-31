# CODE-REVIEW-AD01 — [Medium] Decode what is printed

**Status:** IN PROGRESS
**Type:** CODE-REVIEW (2 phases)
**Branch:** `review/code-review-ad01-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-31-packages-review-rail

## Objective

No backup is reported as finished unless its codes were read back, and a test recovers a file from the PDF.

## Finding

**TEST-02 — [Medium] Nothing decodes what is printed: the composed PDF is never read back, and every fixture is a perfect render** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — What a user prints is the PDF, and neither a test nor the application at generation time ever decodes a symbol out of it. `PdfComposerTests` assert the `%PDF-` header, the page count and the absence of `DCTDecode`. The round-trip tests draw their own page from freshly rendered PNGs at 4 pixels per module, upright and free of noise, and read a multi-symbol page at the default density only. A change in how QuestPDF places, scales or resamples the image (QuestPDF and QRCoder were both updated for 1.6.0), or a density whose page no longer reads as a whole, would pass all 1,093 tests, and `BackupPdfBuilder` would still report a finished backup. A paper backup is read on the day something else has failed; one that cannot be read is found out too late.

*Rule* — review-standards `reference/tests.md` §Presence (behaviour without a test; happy path only).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `tests/Enigma.HardCopy.Core.UnitTests/PdfComposerTests.cs:16-79`
- `tests/Enigma.HardCopy.Core.UnitTests/RecoveryRoundTripTests.cs:93-119`
- `tests/Enigma.HardCopy.Core.UnitTests/RecoveryFixtures.cs:132-180`
- `tests/Enigma.HardCopy.Core.UnitTests/ImageDecoderTests.cs:33-67`
- `src/Enigma.HardCopy.Desktop/Services/BackupPdfBuilder.cs:47-65`
- `src/Enigma.HardCopy.Core/PdfComposer.cs:269-273`

## PHASE01 — Read each symbol back

**Status:** DONE
**Branch:** `review/code-review-ad01-phase01-read-symbols-back`

### Steps

1. Before composing, read every rendered symbol with `ImageDecoder` and compare it with its code; a difference fails the backup.
2. A message the user can act on.
3. Measure the time it adds, and that no good symbol is refused: thousands of random symbols per density.

### Acceptance criteria

- A symbol that does not read as its code produces no PDF.
- No false alarm in the measurement.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE02 — Recover a file from the PDF

**Status:** DONE
**Branch:** `review/code-review-ad01-phase02-recover-from-pdf`

### Steps

1. A test-only PDF renderer; the composed PDF at 300 dpi for the three densities, and the file recovered from those pages.
2. Degraded pages: moved to PHASE03, which makes them readable.

### Acceptance criteria

- A file is recovered from the rendered PDF at every density.
- The renderer is in no published artifact.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE03 — Read a page at any resolution

**Status:** TODO
**Branch:** `review/code-review-ad01-phase03-any-resolution`

Added while building PHASE02, whose renderer showed what the finding feared: a page that is printed and scanned perfectly does
not always read. *Large* at 600 dpi gives 3 codes of 9, *Medium* at 450 dpi 2 of 9, and an ordinary 300 dpi scan, a little
soft, about two thirds of a *Large* page.

*Cause* — ZXing derives how many modules a symbol has from the measured width of one. A code of ours has up to 153, so an
error of one per cent in that width gives an impossible number (151 instead of 153), and ZXing gives the symbol up.

### Steps

1. Take the symbols ZXing's detector locates, and try the legal sizes nearest to the measured one; the code's own error
   correction tells which is right.
2. Use it for imported images and for camera frames; measure the time a frame takes.
3. Tests: perfect pages from 200 to 600 dpi; degraded pages: a few degrees of rotation, blur, noise, JPEG at ordinary quality,
   2.5 to 3 pixels per module.

### Acceptance criteria

- Every code of a perfect page reads at 200, 250, 300, 350, 450 and 600 dpi, at every density.
- Nothing that reads today stops reading, and no wrong text is returned, over the measured sheets and frames.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Reading back the finished PDF inside the app: it would ship a PDF renderer.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| PDF renderer | PDFtoImage (PDFium), tests only | MIT, renders with the Skia the solution has, and runs on Linux and Windows | `pdftoppm`, which a machine may not have; Ghostscript, for its licence |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
