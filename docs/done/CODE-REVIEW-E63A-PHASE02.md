# CODE-REVIEW-E63A-PHASE02 — Zoom and light on the phone

**Item:** CODE-REVIEW-E63A — [High] Read camera-like frames (TEST-01), phase 2 of 2
**Branch:** `review/code-review-e63a-phase02-zoom-light`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

Two switches under the camera preview: **Zoom 2×** and **Light**. The zoom doubles the pixels per module without going
closer, where many phone cameras lose focus. Each switch is there only when the camera has the function, and both are off
after a pause, a finished scan and a new session. `docs/android.md` has the protocol of the test on real phones.

## Files/modules touched

- Created: `CameraSwitchesViewModel.cs`, `ScanSessionSwitchesTests.cs`
- Modified: `ICameraScanner.cs`, `UnavailableCameraScanner.cs`, `CameraXScanner.cs`, `ScanSessionViewModel.cs`,
  `MainView.axaml`, `App.axaml` (toggle buttons get the finger size of buttons), `Strings.resx`, `Strings.cs`
- Tests: `FakeCameraScanner.cs`, `MainViewTests.cs`; `docs/android.md`

## Deviations & follow-ups

- **Open, for the maintainer: section 8 of `docs/android.md`.** No printed code has been read with a real phone. The finding
  is answered as far as it can be without one, and is not closed by this phase.
- That the zoom's extra pixels are real holds for sensors with at least 3840 pixels across. It was not measured on a phone.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the switches live | A view model of their own | The scan session has enough to do |
| Zoom and light after leaving the app | Nothing to do | An observer was written to restore them, then removed: a build without it showed that CameraX 1.7 does so itself |
| A request the camera refuses | Logged at Debug | CameraX also reports a request that a newer one replaced this way |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1121 passed**, 0 failed. Fix cycles used: 0. 8 test cases added.
- Android 16 emulator, Release build. Camera with both functions: requests go from zoom 1 to 2 and from light off to burning,
  stay so after leaving the app and coming back, and are back at the start after a pause. Camera without: no switches, and a
  code is read.

## Documentation sweep

- `docs/android.md`: the troubleshooting row told the user to go closer; it now says why to zoom instead.
