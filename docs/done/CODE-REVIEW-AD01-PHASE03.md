# CODE-REVIEW-AD01-PHASE03 — Read a page at any resolution

**Item:** CODE-REVIEW-AD01 — [Medium] Decode what is printed (TEST-02)
**Branch:** `review/code-review-ad01-phase03-any-resolution`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

Imported pages and camera frames are read by a reader of our own, `SymbolReader`. It keeps ZXing's search for the corner marks
and tries the three legal sizes nearest to the measured one, where ZXing tries one or gives up. A perfect page now reads at
every resolution tried, and ordinary scans and camera frames give far more of their codes.

## Files/modules touched

- Created: `SymbolReader.cs`, `PrintedSheetTests.cs`
- Modified: `ImageDecoder.cs`; `PaperScanner.cs`, `PrintedBackupTests.cs`, `RecoveryFixtures.cs`,
  `ImageDecoderFrameTests.cs`; `docs/android.md`

## Deviations & follow-ups

- The phase was not planned at first; PHASE02's renderer showed the need.
- The pictures are computed. Paper, printers, scanners and phones remain to be tried (`docs/android.md`, section 8).
- What still fails among the scans is mostly 200 dpi with the stronger blur.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How many sizes | 3 | 5 and 9 gave 3 codes more in 279 pictures, and take longer |
| Marks of a symbol already read | Not tried again | Same codes, 40 % less time |
| A second try without the alignment mark | Not added | 22 codes more of 1,166, for up to half as much time again |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1164 passed**, 0 failed. Fix cycles used: 0 (one compile error, before
  any suite ran). 21 tests added; 12 of them fail with ZXing's own reader. Six cases of the frame test were made harder.
- Before and after, on stored pictures:

| Pictures | Codes before | Codes now | Lost | Wrong | Time each |
|---|---|---|---|---|---|
| 135 scanned sheets: 200 to 600 dpi, crooked, soft, noisy, JPEG | 801 of 1,166 | 1,074 | 0 | 0 | 143 → 140 ms |
| 144 camera frames, 2.5 to 6 pixels per module | 250 | 401 | 0 | 0 | 24 → 27 ms |

- Android 16 emulator, Release build: a backup of two codes is scanned with the new reader.

## Documentation sweep

- `docs/android.md`: the smallest module the decoder reads.
