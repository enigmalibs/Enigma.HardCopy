# FEATURE-A80A-PHASE03 — CameraX 1.7

**Item:** FEATURE-A80A — All other packages to latest
**Branch:** `feature/feature-a80a-phase03-camerax`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

| Package | From | To |
|---|---|---|
| `Xamarin.AndroidX.Camera.Camera2` | 1.6.1 | 1.7.0.1 |
| `Xamarin.AndroidX.Camera.Core`, `.Lifecycle` | 1.6.1 | 1.7.0 |
| `Xamarin.AndroidX.Lifecycle.Process`, `.Runtime`, `.ViewModelSavedState` | transitive | 2.11.1 |

CameraX 1.7 needs AndroidX Lifecycle 2.11 while `Avalonia.Android` 12.2.2 pins parts of 2.10. Naming three Lifecycle
packages puts everything on one line; no warning is suppressed. No code changed.

With this, every package of the solution is at its latest stable version.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.HardCopy.Recover.Android/Enigma.HardCopy.Recover.Android.csproj`,
  `docs/android.md` (the size of the APK)

## Deviations & follow-ups

- Follow-up: drop the three Lifecycle packages once an `Avalonia.Android` has moved to 2.11.
- Still not run on a physical phone. CODE-REVIEW-E63A deals with that.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to see it run without a phone | The Release APK on the Android 16 emulator, whose camera can show a picture | It is the real CameraX path, up to the sensor |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included, in Debug and as a Release APK; **1097 passed**, 0 failed. Fix cycles
  used: 0.
- APK: 38 MB (42 before); its `libSkiaSharp.so` is the Android one of 4.159.0 for both processor types, by hash; the only
  permission asked for is the camera's.
- On the emulator the app starts, asks for the camera, and **read the metadata code of a picture shown to the camera**:
  tilted, blurred and noisy, delivered as 1280×960 frames. The data code beside it was outside the part of the picture the
  emulated camera shows. A complete backup in one view was read afterwards, and saved (`docs/done/CODE-REVIEW-7C14.md`).

## Documentation sweep

- `docs/android.md`: the APK's size.
