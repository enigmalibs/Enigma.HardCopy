# CODE-REVIEW-D28D — [Medium] Read a close-up photograph

**Item:** CODE-REVIEW-D28D — [Medium] Read a close-up photograph (TEST-03)
**Branch:** `review/code-review-d28d-close-up-photograph`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

An imported image is now read at its own size, at a half and at a quarter, and all codes found are taken together. When a size
gives nothing, the search for a single symbol gets a turn, for camera frames too. A phone's photograph of one code, or of four,
now gives its codes in most cases where it gave none or some.

## Files/modules touched

- Modified: `ImageDecoder.cs`, `SymbolReader.cs`
- Tests: `CloseUpTests.cs` (created), `RecoveryFixtures.cs`

## Deviations & follow-ups

- The plan's step 1, ZXing's detector-based read of a single symbol, was measured first and helps little by itself. The cause
  is another one: ZXing tells black from white by some 40 pixels around, and in a close-up that is fewer than three modules.
  Hence the smaller sizes. The single search is there as well, with the sizes of `SymbolReader`.
- Still unread among the simulated close-ups: strongly tilted ones, and some with a code cut off beside the one meant.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Smaller sizes: always, or when nothing was found | Always | Photographs of four codes: the full size finds something in 33 of 36, but 102 codes of 144; all sizes find 141 |
| Camera frames | Their own size only | Halving found nothing more in 144 frames, and a frame has to be read quickly |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1174 passed**, 0 failed. Fix cycles used: 0. 10 tests added; 4 fail
  without this change, the others hold what CODE-REVIEW-AD01-PHASE03 gained.
- On stored, computed pictures, against ZXing's own reader as the application used it before the run:

| Pictures | Codes before | Codes now | Lost | Wrong | Time each |
|---|---|---|---|---|---|
| 120 close-ups of one code, 3 to 16 pixels per module | 43 | 98 | 0 | 0 | 34 → 34 ms |
| 36 photographs of four codes | 88 of 144 | 141 | 0 | 0 | 179 → 206 ms |
| 135 scanned sheets | 801 of 1,166 | 1,075 | 0 | 0 | 130 → 156 ms |
| 144 camera frames | 250 | 401 | 0 | 0 | 25 → 28 ms |

- Reading back a new backup's symbols (CODE-REVIEW-AD01-PHASE01) uses the same reader: 12,647 symbols, still no false alarm;
  1 MB takes 2.2 s of 6.6 s instead of 1.5 s of 5.9 s.
- Android 16 emulator, Release build: a code is scanned.

## Documentation sweep

- Nothing stale.
