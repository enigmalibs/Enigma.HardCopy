# FEATURE-1F24-PHASE02 — Version, notes and README

**Item:** FEATURE-1F24 — Release 1.6.0
**Branch:** `feature/feature-1f24-phase02-version-notes`
**Run:** feature/2026-12-26-release-1-6-0

## Summary

The repository is at **1.6.0**: the props, the Windows manifest, the notes, and the names in the README. The Android
`versionCode` (10600) and the MSI's name follow from the props by themselves.

The notes describe the 30 fixes by what a user notices. They name the one incompatibility: a backup of a file above 256 MiB is
no longer read.

After this phase the run merges its branch into `develop`, `develop` into `main`, and tags that merge `1.6.0`, as the spec
asks. It pushes nothing.

## Files/modules touched

- Modified: `Directory.Build.props`, `src/Enigma.HardCopy.Desktop/app.manifest`, `RELEASENOTES.md`, `README.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Is it enough that the suite passes? | No: the app was also published in the three shapes of a release, and started | QuestPDF 2026.9.2 renamed its native libraries and its font file, and only a packed build shows whether they are found |
| The desktop app ignores a termination signal | A known limitation in the notes, not a fix | 1.5.0 does the same; this item changes no behaviour |

## Deviations & follow-ups

- **Follow-up:** the host catches the termination signal and stops, but the window's loop does not hear of it, so the app stays
  open. The console even invites to *Press Ctrl+C to shut down*. Closing the main window from `ApplicationStopping` would fix it.
- The tag `1.2.0` exists here but not on the remote.
- `SECURITY.md` and `docs/RELEASE.md` were not created, as in earlier releases.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-1F24-PHASE01.md`.
- Release configuration: 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.
- `ApplicationVersion` 10600, `ApplicationDisplayVersion` 1.6.0; the Windows build's `.exe` and `.dll` report 1.6.0.0; the
  version read from the props the way `buildmsi.ps1` does is `1.6.0`.
- Published outside the repository like `scripts/publish.sh` (linux-x64, win-x64) and `packaging/windows/publish.ps1`: the same
  files as 1.5.0, but for the new UI library and QuestPDF's new names.
- The fixed backups of PHASE01, printed by a single-file build: the same codes and pages.
- The published Linux app, started on an invisible screen with settings of its own: it logs *Enigma HardCopy 1.6.0 started*,
  opens its window, and ends with exit code 0 when the window is closed.
- No 1.5.0 is left where the current version is meant.
- Not run: the Windows builds, the MSI build, and the phone app on a device.

## Documentation sweep

- `README.md` and `RELEASENOTES.md` are this phase's own edits. Nothing else is stale.

## Runbook — for the maintainer, after the run's merges and tag

```bash
# 1. Release artifacts, from main
scripts/publish.sh                      # artifacts/Enigma.HardCopy-1.6.0-{win,linux}-x64.zip
export HARDCOPY_ANDROID_KEYSTORE=<path> HARDCOPY_ANDROID_KEYSTORE_PASSWORD=<password>
scripts/publish-android.sh              # artifacts/Enigma.HardCopy.Recover-1.6.0.apk
# Windows, LAST: it runs git clean -dxf, which deletes artifacts\ -- move the zips and the APK out first
packaging\windows\buildmsi.bat          # artifacts\Enigma.HardCopy.1.6.0.msi

# 2. Release gates
#  - Windows: install the MSI over 1.5.0; one entry in Installed apps, at 1.6.0; back up and recover a file.
#  - Phone: install the APK over 1.5.0; refuse the camera once, then allow it; recover a printed backup; look at the hash.

# 3. Push
git push origin main develop 1.6.0

# 4. GitHub release "1.6.0": notes from RELEASENOTES.md "## 1.6.0"; attach the zips, the MSI and the APK
```
