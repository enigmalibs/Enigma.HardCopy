# FEATURE-A80A-PHASE01 — Icons and Microsoft.Extensions

**Item:** FEATURE-A80A — All other packages to latest
**Branch:** `feature/feature-a80a-phase01-icons-extensions`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

| Package | From | To |
|---|---|---|
| `Enigma.Icons`, `.Phosphor`, `.Avalonia` | 1.0.0 | 1.1.1 |
| `Microsoft.Extensions.Hosting`, `.Logging.Abstractions`, `.Logging.Console`, `.Logging.Debug` | 10.0.14 | 11.0.1 |

The apps still target .NET 10: Microsoft.Extensions 11 has a build for it. No code changed.

## Files/modules touched

- Modified: `Directory.Packages.props`

## Deviations & follow-ups

- Microsoft.Extensions 11 belongs to .NET 11, which has a shorter support period than .NET 10. Its updates arrive on NuGet
  like any other package's; the next `dotnet list package --outdated` shows them.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to look at the app | Started from its published folder on a private virtual screen, with a throwaway home | The user's own screen and settings stay untouched |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1096 passed**, 0 failed. Fix cycles used: 0.
- The artwork of all 9,072 glyphs (1,512 icons, 6 weights) is identical in both versions of the icon pack.
- Published app (linux-x64, self-contained, ReadyToRun): 75 MB for 1.6.0, 67 MB now. The difference is
  `BouncyCastle.Cryptography`, which FEATURE-4825 removed. It starts and draws the backup page.

## Documentation sweep

- Nothing stale.
