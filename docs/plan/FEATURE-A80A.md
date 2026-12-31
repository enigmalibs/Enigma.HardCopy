# FEATURE-A80A — All other packages to latest

**Status:** IN PROGRESS
**Type:** FEATURE (3 phases)
**Branch:** `feature/feature-a80a-phaseNN-<slug>` (one per phase)
**Run:** feature/2026-12-31-packages-review-rail

## Objective

Every other NuGet package is at its latest stable version.

## Context & constraints

- The coupled sets that 1.6.0 held back move now: the spec asks for the latest versions, without an exception.
- Tried in a scratch copy before planning: the UI suites pass on Avalonia 12.2.2 with Microsoft.Extensions 11.0.1; they also pass with SkiaSharp 4.159.0, and all 362 SkiaSharp members `Avalonia.Skia` 12.2.2 calls exist there with the same signatures.
- CameraX 1.7 needs AndroidX Lifecycle 2.11, and `Avalonia.Android` 12.2.2 still brings parts of 2.10 (NU1608). With the three Lifecycle packages pinned to 2.11.1 the Android head builds.
- QuestPDF, QRCoder, ZXing.Net, CommunityToolkit.Mvvm, DiagnosticsSupport, xunit.v3 and the coverage extension are at their latest already.

## PHASE01 — Icons and Microsoft.Extensions

**Status:** DONE
**Branch:** `feature/feature-a80a-phase01-icons-extensions`

### Steps

1. `Enigma.Icons`, `.Phosphor`, `.Avalonia` 1.0.0 → 1.1.1; `Microsoft.Extensions.*` 10.0.14 → 11.0.1.
2. Check the icons the app draws, and the published size of the desktop app.

### Acceptance criteria

- The apps still target .NET 10, and start.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE02 — Avalonia 12.2.2 and SkiaSharp 4

**Status:** DONE
**Branch:** `feature/feature-a80a-phase02-avalonia-skiasharp`

### Steps

1. The Avalonia set 12.1.4 → 12.2.2; `SkiaSharp` and its Linux natives 3.119.4 → 4.159.0; `ZXing.Net.Bindings.SkiaSharp` 0.16.22 → 0.16.25.
2. Compare the printed codes before and after, and start the desktop app on a virtual screen.
3. Rewrite the comments that explain the old pins.

### Acceptance criteria

- The same backup gives the same symbols.
- The app opens its window and draws every page.
- One Skia runtime in the output of every project.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## PHASE03 — CameraX 1.7

**Status:** TODO
**Branch:** `feature/feature-a80a-phase03-camerax`

### Steps

1. `Xamarin.AndroidX.Camera.Camera2` 1.7.0.1, `.Core` and `.Lifecycle` 1.7.0.
2. Pin the AndroidX Lifecycle packages that would mix 2.10 and 2.11, and say when the pins can go.
3. Build the Release APK, which runs the dexer and the linker.

### Acceptance criteria

- The Android head builds without NU1608, in Debug and as a Release APK.
- The APK asks for the camera permission only.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Previews and release candidates.
- Moving the target framework to .NET 11.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Coupled sets | Move them too | The spec says all packages, latest version; the trial shows it works | Holding them, as in 1.6.0 |
| Microsoft.Extensions 11 on .NET 10 | Take it | It has a `net10.0` build and the spec is explicit | Staying on the LTS line 10.0.x |
| SkiaSharp 4 under an Avalonia built on 3.119.4 | Take it, checked member by member and by drawing | ZXing's newest binding needs it, and one Skia runtime has to serve both | Holding SkiaSharp and the binding until Avalonia is built on 4 |
| Lifecycle conflict | Pin three Lifecycle packages | NuGet then resolves one line for all; the alternative is a mixed set | Suppressing NU1608; holding CameraX |
