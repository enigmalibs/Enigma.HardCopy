# CODE-REVIEW-AD01-PHASE02 — Recover a file from the PDF

**Item:** CODE-REVIEW-AD01 — [Medium] Decode what is printed (TEST-02)
**Branch:** `review/code-review-ad01-phase02-recover-from-pdf`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The tests now turn the composed PDF into pictures at 300 dpi, as printing and scanning would, and recover the file from them,
at every density.

## Files/modules touched

- Created: `PaperScanner.cs`, `PrintedBackupTests.cs`
- Modified: `Directory.Packages.props`, `Enigma.HardCopy.Core.UnitTests.csproj`; `docs/plan/CODE-REVIEW-AD01.md` (PHASE03),
  `docs/roadmap.md`

## Deviations & follow-ups

- The renderer found a defect: at other resolutions even a perfect page does not always read, and neither does an ordinary
  scan at 300 dpi. It gets a phase of its own, PHASE03, and takes this phase's second step, the degraded pages, with it.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The renderer | PDFtoImage 6.1.0 (MIT) over PDFium (Apache-2.0), test project only | Built for the SkiaSharp the application uses; runs on every desktop |
| Two builds of Skia's Linux library, under one name | The one PDFtoImage asks for is excluded | The tests run on the one the application ships |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1143 passed**, 0 failed. Fix cycles used: 0 (one compile error in the
  new test, before any suite ran). 4 tests added.
- Neither PDFtoImage nor PDFium is in the build output of any project under `src/`.

## Documentation sweep

- Nothing stale.
