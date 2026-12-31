# FEATURE-A80A-PHASE02 — Avalonia 12.2.2 and SkiaSharp 4

**Item:** FEATURE-A80A — All other packages to latest
**Branch:** `feature/feature-a80a-phase02-avalonia-skiasharp`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

| Package | From | To |
|---|---|---|
| `Avalonia`, `.Android`, `.Desktop`, `.Themes.Fluent`, `.Fonts.Inter`, `.Headless`, `.Skia` | 12.1.4 | 12.2.2 |
| `SkiaSharp`, `SkiaSharp.NativeAssets.Linux` | 3.119.4 | 4.159.0 |
| `ZXing.Net.Bindings.SkiaSharp` | 0.16.22 | 0.16.25 |

**The versions alone gave a desktop app that did not start on Linux, with every test green.** SkiaSharp brings its natives
for Windows and macOS; the Linux ones came through Avalonia, in 3.119.4, and SkiaSharp 4 refuses those. The tests did not
see it, because they bring the natives themselves. The app now names the package, and a test reads the app's own
dependency file.

**Avalonia 12.2.2 is built on SkiaSharp 3.119.4 and runs on 4.159.0 here.** The spec asks for the latest of both. All 362
SkiaSharp members `Avalonia.Skia` refers to exist in 4.159.0 with the same signature.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.HardCopy.Desktop/Enigma.HardCopy.Desktop.csproj`
- Tests: `PublishedDependenciesTests.cs` (new), `RecoveryFixtures.cs` (a Skia overload that 4.x marks obsolete)

## Deviations & follow-ups

- The combination is ours, not one Avalonia tests. When an Avalonia built on SkiaSharp 4 is out, move to it.
- Not run: the app on Windows, and the phone app on a phone.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Linux natives for the app | An explicit reference in the desktop project | Pinning every transitive package for the solution would touch far more than one package |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1097 passed**, 0 failed. Fix cycles used: 1 (the obsolete overload,
  the natives).
- The app on a private virtual screen: aborted at start before the natives were named, and afterwards starts and draws its
  three pages.
- 203 symbols from 15 fixed backups: byte for byte the same with 1.6.0's packages.
- 324 fixed pictures of a symbol (three densities and sizes, rotated, tilted, PNG and JPEG): the same answer for each with
  both sets, 187 read, none wrong.

## Documentation sweep

- Nothing stale.
