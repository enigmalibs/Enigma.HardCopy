# FEATURE-5F73 — Android packaging folder

**Branch:** `feature/feature-5f73-android-packaging`
**Run:** feature/2026-12-31-android-packaging

## Summary

`packaging/android/android-signed-apk.sh` (`.ps1`, `.bat`) builds the signed APK of HardCopy Recover into `artifacts/`, as in
Enigma.Tasks. It replaces `scripts/publish-android.{sh,ps1}` and adds the clean, the password prompt, the default keystore
and `--debug-key`. The variables and the APK's name are the same as before.

The Windows and Linux scripts were compared with Enigma.Tasks': all are there. One line of `buildmsi.ps1` differs in
behaviour, see BUG-B4C8.

## Files/modules touched

- Moved: `scripts/publish-android.{sh,ps1}` to `packaging/android/android-signed-apk.{sh,ps1}`
- Created: `packaging/android/android-signed-apk.bat`, `tests/Enigma.HardCopy.Desktop.UnitTests/AndroidPackagingTests.cs`
- Modified: `README.md`, `docs/android.md`, `RELEASENOTES.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Enigma.Tasks' plain `dotnet publish` | `-f net10.0-android -p:AndroidPackageFormat=apk` added | They were on this repository's command, and spare the `.aab` |
| Its advice to back up the debug key | Replaced: uninstall first | HardCopy Recover stores nothing, so nothing is lost |

## Deviations & follow-ups

- **A change of behaviour:** the old scripts deleted only their own output. The new ones run `git clean -dxf`, and stop at a new
  file that is not added yet.
- The runbook in `docs/done/FEATURE-DD13.md` names the old script for 1.7.0. The command is now
  `packaging/android/android-signed-apk.sh`.
- `buildmsi.ps1` empties `artifacts\`. On a machine that builds both, build the MSI before the APK.
- Not run: the `.ps1` on Windows, and the `.bat`. It only passes its arguments on.

## Build/test evidence

- **Baseline of the run** (`2f957aa`): 0 warnings, 0 errors, Android head included; 1189 passed, 0 failed.
- After: 0 warnings, 0 errors; **1198 passed**, 0 failed. 9 tests added. Fix cycles used: 0.
- Real builds in scratch clones, from another directory, the `.sh` with bash and the `.ps1` with PowerShell 7.6 on Linux.
  `dotnet build-server shutdown` was skipped, not to stop the servers of other builds.
  - Throwaway keystore, given by a relative path: `Enigma.HardCopy.Recover-1.7.0.apk`, verified by `apksigner` (v2, v3) with that
    certificate, `versionCode` 10700. The password is in neither log.
  - Debug key: `…-1.7.0-debug-key.apk`, `CN=Android Debug`, beside the other one.
  - A stale APK of the same name was replaced; another file in `artifacts/` and two keystores in the tree stayed.
  - Wrong password (`.sh`): exit code 1, and no release APK is left.
- No keystore, no password without a terminal, an untracked file, a version that is not `X.Y.Z`: exit code 1 in both, an unknown
  argument 2 in the `.sh`, and the tree has the same checksum before and after.
- With a `dotnet` that fails on `publish`: the prompt shows no password and refuses an empty one; `--force` and `-Force` delete the
  untracked file and keep the keystore.
- The other platforms' scripts, in the same clones: `linux/publish.sh`, `install.sh --from` and `uninstall.sh` in private XDG
  folders (nothing left behind), and `windows/publish.ps1` under PowerShell on Linux. All exit 0. `buildmsi.ps1` needs Windows.

## Documentation sweep

- `README.md`: *Publishing the release artifacts*, *Project layout* (with `scripts/`, which was missing).
- `docs/android.md`: sections 4 to 7. `RELEASENOTES.md`, 1.7.0, not tagged yet: the new command and the number of tests.
