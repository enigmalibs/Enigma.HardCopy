# CODE-REVIEW-E63A-PHASE01 — What a camera-like frame needs

**Item:** CODE-REVIEW-E63A — [High] Read camera-like frames (TEST-01), phase 1 of 2
**Branch:** `review/code-review-e63a-phase01-soft-frames`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The decoder is now tested on frames like a phone's: a page of nine codes, turned, tilted, blurred, noisy and unevenly lit,
with the neighbours of the middle code cut off by the frame. All three densities are read from 3 pixels per module, or from
4 when the picture is softer. `docs/android.md` records it, with what it means in millimetres.

**No application code changed.** The planned second pass was built, measured, and taken out again.

## Files/modules touched

- Modified: `RecoveryFixtures.cs` (`Photograph`), `ImageDecoderFrameTests.cs`, `docs/android.md`
- `docs/plan/CODE-REVIEW-E63A.md`, `docs/roadmap.md`: the phase's title says what it became

## Deviations & follow-ups

- **The second pass at twice the size is not there.** On single frames it looked good: 5 in 8 instead of 2. A camera delivers
  many frames though, so what counts is how many *views* are never read. Over 24 views of 8 slightly different frames each,
  at 3 to 5 pixels per module, both ways read every view when slightly soft. When softer, 7 of the 288 stayed unread
  without the pass and 5 with it. That is not worth a read that takes several times as long and 9 MB more memory.
- Enlarging adds no detail, and below 3 pixels per module detail is what is missing. PHASE02's zoom adds real pixels.
- **TEST-01 stays open until a phone has read a printed page.** These frames are computed.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When a view counts as read | 2 of 8 frames | A share is enough for a live camera; one could be luck |
| Blur in the fixtures | Computed, not Skia's | Skia rounds small blurs: 0.8 and 1.1 pixels gave the same picture |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors; **1113 passed**, 0 failed. Fix cycles used: 0. 9 test cases added.
- The new test fails in 5 of its 9 cases when the reader loses `TryHarder`.

## Documentation sweep

- `docs/android.md`: "An emulator cannot read printed codes" was wrong. It can, from a picture given to its camera, and this
  run has used it.
