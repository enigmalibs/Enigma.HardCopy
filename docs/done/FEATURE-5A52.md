# FEATURE-5A52 — Release 1.8.0

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The repository is at **1.8.0**: the props, the Windows manifest, the notes, and the README's callout and file names. The Android `versionCode` (10800) and the MSI's name follow from the props. Merging, tagging and publishing are left to the maintainer.

## Files/modules touched

- Modified:
  - `Directory.Build.props`, `src/Enigma.HardCopy.Desktop/app.manifest`
  - `RELEASENOTES.md`, `README.md`
  - `docs/roadmap.md`, `docs/plan/FEATURE-5A52.md`
- Created:
  - `docs/done/FEATURE-5A52.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The limitation on `kill`, in the notes since 1.6.0 | Tried again before it was repeated | The window is a new one. It is still so: running 8 s after the signal |
| The APK and the MSI | Not built here | The APK's script cleans the working tree and needs the release key; the MSI needs Windows |

## Deviations & follow-ups

- **Open before the release:** the new window has not been run on Windows. The notes say so under *Known limitations*.
- Still open from 1.7.0: no printed page has been read with a real phone yet (`docs/android.md`, section 8).
- The copyright line says 2026, in the About dialog and in `LICENSE.md`. Left for the maintainer.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md` and `RELEASENOTES.md` are this item's own edits. "Run at 1.7.0" in `docs/android.md` is a record of that release and stays.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **Release configuration:** 0 warnings, 0 errors, Android head included; **1248 passed**, 0 failed, 0 skipped.
- The Android manifest of that build has `versionCode` 10800 and `versionName` 1.8.0.
- No package has a known vulnerability, transitive ones included.
- Published from copies outside the repository with the options of `scripts/publish.sh` (linux-x64, win-x64) and `packaging/windows/publish.ps1`, without a warning. Both `.exe` files carry 1.8.0.0.
- The published Linux app was started on a private X11 screen with a settings file as 1.7.0 writes it: it keeps the dark theme, shows the new window, and logs version 1.8.0.
- Not run: the Windows builds, the MSI build, and the phone app.

## Runbook — for the maintainer

```bash
# 1. Merge and tag
git switch develop && git merge --no-ff feature/2027-01-02-enigma-shell-window
git switch main && git merge --no-ff develop
git tag 1.8.0

# 2. Release artifacts, from main
packaging/android/android-signed-apk.sh # artifacts/Enigma.HardCopy.Recover-1.8.0.apk -- first: it cleans the tree, but keeps artifacts/
scripts/publish.sh                      # artifacts/Enigma.HardCopy-1.8.0-{win,linux}-x64.zip
# Windows, LAST if in the same clone: it runs git clean -dxf, which deletes artifacts\ -- move the zips and the APK out first
packaging\windows\buildmsi.bat          # artifacts\Enigma.HardCopy.1.8.0.msi

# 3. Release gates
#  - Windows: start the app; try the title bar's buttons, each Shell setting, maximize and resize.
#  - Windows: install the MSI over 1.7.0; one entry in Installed apps, at 1.8.0; back up and recover a file.
#  - Phone: install the APK over 1.7.0; scan a printed backup: docs/android.md, section 8.

# 4. Push
git push origin main develop 1.8.0

# 5. GitHub release "1.8.0": notes from RELEASENOTES.md "## 1.8.0"; attach the zips, the MSI and the APK
```
