# BUG-B4C8 — MSI build deletes signing keys

**Branch:** `bugfix/bug-b4c8-msi-keeps-keystores`
**Run:** feature/2026-12-31-android-packaging

## Summary

`buildmsi.ps1` cleans the repository with `git clean -dxf`, which also deleted an Android keystore kept in the working tree:
keystores are ignored by git, so nothing warned. It now keeps `*.keystore` and `*.jks`, as in Enigma.Tasks.

## Files/modules touched

- Modified: `packaging/windows/buildmsi.ps1`, `tests/Enigma.HardCopy.Desktop.UnitTests/WindowsInstallerTests.cs`, `README.md`,
  `RELEASENOTES.md`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- The script still empties `artifacts\`, APKs included, as in the sibling applications.
- Enigma.GitClient has the same MSI script. It was not checked, and has no Android key to lose as far as this run knows.
- The MSI itself was not built: that needs Windows and the WiX CLI.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-5F73.md`.
- After: 0 warnings, 0 errors, Android head included; **1201 passed**, 0 failed. Fix cycles used: 0.
- 3 tests added: the clean's exclusions, and that `buildmsi.ps1` and `publish.ps1` are ASCII.
- The script's own `git clean` line, run by PowerShell 7.6 in a scratch clone with a `.keystore` and a `.jks` in it: the old
  line deletes both, the new one keeps both and deletes `bin/` and `artifacts/`. The script parses without an error.

## Documentation sweep

- `README.md`, *Building the Windows installer*; `RELEASENOTES.md`, 1.7.0: the fix and the number of tests.
