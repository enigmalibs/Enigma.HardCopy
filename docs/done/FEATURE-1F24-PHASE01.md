# FEATURE-1F24-PHASE01 — Refresh the packages

**Item:** FEATURE-1F24 — Release 1.6.0
**Branch:** `feature/feature-1f24-phase01-refresh-packages`
**Run:** feature/2026-12-26-release-1-6-0

## Summary

The three updates that depend on nothing else are in; every coupled set stays where it is.

| Package | From | To |
|---|---|---|
| QuestPDF | 2026.9.1 | 2026.9.2 |
| QRCoder | 1.8.1 | 1.10.0 |
| `xunit.v3`, `xunit.v3.assert`, `xunit.v3.extensibility.core` | 4.0.2 | 4.0.4 |

**What is printed does not change.** QRCoder packs its image files differently, and the picture in them is the same.

| Held | At | Newest | Why |
|---|---|---|---|
| Avalonia set | 12.1.4 | 12.2.2 | `Enigma.Avalonia.Desktop` 1.3.0, the newest, is built on 12.1.4 |
| SkiaSharp, `.NativeAssets.Linux` | 3.119.4 | 4.159.0 | Avalonia is built on 3.119.4, 12.2.2 included |
| `ZXing.Net.Bindings.SkiaSharp` | 0.16.22 | 0.16.25 | Needs SkiaSharp 4 |
| CameraX | 1.6.1 | 1.7.0 | Needs AndroidX Lifecycle 2.11; `Avalonia.Android` 12.1.4 pins 2.10 |
| `Microsoft.Extensions.*` | 10.0.14 | 11.0.1 | Belongs to .NET 11; the apps run on .NET 10, the long-term support version |

## Files/modules touched

- Modified: `Directory.Packages.props` (versions, and two comments that called Avalonia 12.1.4 the newest)

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to tell whether the print changed | Fixed backups printed with the old and the new packages, compared by pixel | A changed image file says nothing: all of them changed, and no picture did |

## Deviations & follow-ups

- Follow-ups, unchanged from FEATURE-DA65: the Avalonia set with the next `Enigma.Avalonia.Desktop`; SkiaSharp 4 and the ZXing
  binding with the first Avalonia built on it; CameraX with the first `Avalonia.Android` on Lifecycle 2.11.

## Build/test evidence

- **Baseline** on the run branch, Release configuration: 0 warnings, 0 errors, Android head included; 1093 passed, 0 failed.
- After: 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.
- 15 backups (five sizes from 0 to 45,000 bytes, three densities), printed with both sets of packages:
  - 759 codes at all four error-correction levels: no other QR version, no different pixel, and each one read back as its own text;
  - 23 pages drawn at 100 dpi: no different pixel.
- `dotnet list package --vulnerable --include-transitive`, before and after: none in any project.

## Documentation sweep

- Nothing stale: no document names a package version outside the release notes, which PHASE02 writes.
