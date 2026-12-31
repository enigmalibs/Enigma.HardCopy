# CODE-REVIEW-D78C — [Medium] Notice a lost camera

**Item:** CODE-REVIEW-D78C — [Medium] Notice a lost camera (EXC-04)
**Branch:** `review/code-review-d78c-notice-lost-camera`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

A running camera now follows the app: when Android replaces the activity, because the font size or the language changed, the
camera is bound to the new one, with its zoom and light. A camera that fails for good, or stays away for five seconds, ends
the scan with an explanation. The codes stay, and the button to go on works. A permission request ends with the activity that
made it, so the page cannot hang in *Starting*.

## Files/modules touched

- Modified: `ICameraScanner.cs` (`CameraLost`), `UnavailableCameraScanner.cs`, `ScanSessionViewModel.cs`, `Strings.resx`,
  `Strings.cs`; `CameraXScanner.cs`, `ActivityTracker.cs`
- Tests: `FakeCameraScanner.cs`, `ScanSessionViewModelTests.cs`

## Deviations & follow-ups

- The finding said "not reproduced". It is now: on the emulator, a changed font size closed the camera and left the page
  scanning nothing.
- The plan left a camera taken by another app to CameraX. It does come back by itself, but until then the page would say it is
  scanning. Hence the limit of five seconds.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What counts as lost | CameraX's critical errors, and five seconds of *pending* | Two seconds without the camera service recovered unnoticed |
| The state a camera was left in | Ignored | CameraX reports it first; the failure that ended one scan would end the next |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1132 passed**, 0 failed. Fix cycles used: 0. 2 tests added.
- Android 16 emulator, Release build: font size changed while scanning, the camera stays connected and codes are read by the
  new activity; zoom and light stay on; the permission dialog left open during the change, the page is ready again; the
  camera service stopped for 2 s, nothing to see; stopped for longer, the explanation, and *Resume scanning* completes the
  backup.
- Not tried: another app taking the camera, and a critical error of CameraX.

## Documentation sweep

- Nothing stale.
