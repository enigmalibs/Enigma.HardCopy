# CODE-REVIEW-80B9 — [Medium] Read a frame before showing it

**Item:** CODE-REVIEW-80B9 — [Medium] Read a frame before showing it (EXC-03)
**Branch:** `review/code-review-80b9-read-before-preview`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

Each camera frame is read first and shown second. A phone whose picture the preview cannot draw still recovers a backup. What
fails for one frame fails for all of them, so each kind of failure is logged once per scan instead of thirty times a second.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Recover/Camera/CameraFrameHandler.cs`, with `CameraFrameHandlerTests.cs`
- Modified: `FrameCodeReader.cs` (logs once per scan), `CameraXScanner.cs` (hands the planes over)

## Deviations & follow-ups

- Beyond the plan: the colour planes were copied before the read as well, so an odd one would still have cost the code. They
  are now copied for the picture only.
- Beyond the plan: a frame the decoder cannot read, and one the camera does not hand over, are logged once per scan too.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the handler gets the picture | It asks for it, after the reading has begun | Making the picture is part of what can fail |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1130 passed**, 0 failed. Fix cycles used: 0. 5 tests added.
- On the Android 16 emulator, Release build: a code is read from the camera.

## Documentation sweep

- Nothing stale.
