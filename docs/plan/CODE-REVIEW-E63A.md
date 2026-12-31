# CODE-REVIEW-E63A — [High] Read camera-like frames

**Status:** IN PROGRESS
**Type:** CODE-REVIEW (2 phases)
**Branch:** `review/code-review-e63a-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The phone app reads a default-density code at the distance a phone focuses at, and tests hold it to that.

## Finding

**TEST-01 — [High] The phone camera has never read a printed code, and no test feeds the decoder a camera-like frame** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — The Android app has one way in, the camera: `MainView` offers no typed entry and no image import. `docs/android.md` records that decoding a printed code with a real phone "has not been observed yet". The frame tests give the decoder a rendered symbol copied pixel for pixel into a white frame: upright, sharp, evenly lit, 3 to 4 pixels per module. A real frame is none of those. The analysis stream is fixed at 1920×1080 and the scanner offers no zoom, focus or torch control. By arithmetic, not measurement: a default-density symbol (version 28, about 0.41 mm per module) gets roughly 4 pixels per module at a 15 cm focus distance, and about 8 only when it fills the frame at 8 to 9 cm, closer than some phone cameras focus. Whether that is enough on a given phone is what has never been tried, and a user whose only device is the phone has no fallback.

*Rule* — review-standards `reference/tests.md` §Presence (behaviour without a test, High for persistence; happy path only).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `docs/android.md:185-188`
- `tests/Enigma.HardCopy.Core.UnitTests/ImageDecoderFrameTests.cs:14-68`
- `tests/Enigma.HardCopy.Core.UnitTests/RecoveryFixtures.cs:260-283`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:57`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:159-175`

## Context & constraints

- **The physical test cannot be done in this run**: it needs a phone and a printer. It stays with the maintainer, as a protocol with an empty result table in `docs/android.md`.
- Measured before planning, on synthetic 1920×1080 frames (rotated, tilted, blurred, noisy, unevenly lit; 8 per case): at 4 pixels per module, what the review computes for 15 cm, slightly blurred frames of the default density read 1 to 2 times in 8; at 6 pixels, 6 to 7 times.
- Reading the middle of the frame again at twice the size raises 4 pixels per module to about 5 in 8. Sharpening makes it worse.

## PHASE01 — What a camera-like frame needs

> Planned as *A second pass for soft frames*. The pass was built, measured and taken out again: see
> `docs/done/CODE-REVIEW-E63A-PHASE01.md`. The fixtures, the tests and the recorded sizes are what is left of it.

**Status:** DONE
**Branch:** `review/code-review-e63a-phase01-soft-frames`

### Steps

1. `ImageDecoder.ReadCodes` for a frame: when nothing was found, read its middle once more at twice the size.
2. Fixtures that degrade a symbol the way a camera does: rotation, perspective, blur, noise, uneven light, a given number of pixels per module.
3. Tests per density at the smallest size that reads, and one that pins what the second pass adds.

### Acceptance criteria

- For each density a degraded frame is read, at a size recorded in `docs/android.md`.
- The time of the second pass is measured and bounded.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE02 — Zoom and light on the phone

**Status:** TODO
**Branch:** `review/code-review-e63a-phase02-zoom-light`

### Steps

1. `ICameraScanner`: a zoom and a light that can be switched, and whether the camera has them. CameraX's `CameraControl` behind them.
2. Two toggle buttons on the scanning page, shown only when the camera has the function. Off for every new start of the camera.
3. `docs/android.md`: the protocol of the physical test, three densities by two printers by two phones, with an empty result table.

### Acceptance criteria

- At 2× the same distance gives twice the pixels per module.
- A camera without a flash or a zoom shows no button.
- The document says that the physical test has not been done.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- A higher analysis resolution: four times the pixels to read per frame, on phones nobody could measure here. The physical test decides.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to win pixels per module | A 2× zoom, plus a software pass | The zoom crops the sensor, so the pixels are real, and it works at a distance the camera focuses at | Analysis at 4K; asking the user to go closer than the camera focuses |
| Zoom gesture | A button | One hand holds the phone over the paper; a button is also reachable by a screen reader | Pinch |
| The physical test | A protocol for the maintainer | No phone and no printer here | Calling the finding closed without it |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
