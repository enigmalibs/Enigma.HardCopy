# FEATURE-DD13 — Release 1.7.0

**Item:** FEATURE-DD13 — Release 1.7.0
**Branch:** `feature/feature-dd13-release-1-7-0`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The repository is at **1.7.0**: the props, the Windows manifest, the notes, and the README's callout and file names. The Android
`versionCode` (10700) and the MSI's name follow from the props. Merging, tagging and publishing are left to the maintainer.

## Files/modules touched

- Modified: `Directory.Build.props`, `src/Enigma.HardCopy.Desktop/app.manifest`, `RELEASENOTES.md`, `README.md`

## Deviations & follow-ups

- **Open before anyone relies on the phone:** no printed page has been read with a real phone yet. The test is in
  `docs/android.md`, section 8. The notes say so under *Known limitations*.
- The Windows zip holds no `app.ico` beside the executable, the Linux one does. 1.6.0 was the same; the executable has the icon
  inside, and the folder the MSI is made from has the file.
- The README says the *Small* density costs more pages than *Medium*. It costs fewer (CODE-REVIEW-22F0). Older than this run.
- The desktop app still does not end on a termination signal, as in 1.6.0.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Is it enough that the suite passes? | No: the apps were also published as a release is, and started | Skia, QuestPDF and CameraX bring native code, and only a packed build shows whether it is found |
| How the notes speak of the better reading | Without numbers, and with the open phone test | It was measured on computed pictures, not on paper |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- Release configuration: 0 warnings, 0 errors, Android head included; **1189 passed**, 0 failed. Fix cycles used: 0.
- No package has a newer version or a known vulnerability, transitive ones included in the second.
- Published outside the repository with the options of `scripts/publish.sh` (linux-x64, win-x64) and
  `packaging/windows/publish.ps1`, without a warning. The `.exe` reports 1.7.0.0. PDFium, which only the tests use, is in none
  of them.
- The published Linux app, started on an invisible screen, opens its pages and shows version 1.7.0. A console program packed
  the same way prints a backup, and the same 203 symbols as unpacked.
- Release APK on an Android 16 emulator: `versionCode` 10700, `versionName` 1.7.0; a backup on two pages is scanned with a pause
  between them, saved, and has the recorded SHA-256.
- Not run: the Windows builds, the MSI build, and the phone app on a device.

## Documentation sweep

- `README.md` and `RELEASENOTES.md` are this item's own edits. Nothing else is stale.

## Runbook — for the maintainer

```bash
# 1. Merge and tag
git switch develop && git merge --no-ff feature/2026-12-31-packages-review-rail
git switch main && git merge --no-ff develop
git tag 1.7.0

# 2. Release artifacts, from main
scripts/publish.sh                      # artifacts/Enigma.HardCopy-1.7.0-{win,linux}-x64.zip
export HARDCOPY_ANDROID_KEYSTORE=<path> HARDCOPY_ANDROID_KEYSTORE_PASSWORD=<password>
scripts/publish-android.sh              # artifacts/Enigma.HardCopy.Recover-1.7.0.apk
# Windows, LAST: it runs git clean -dxf, which deletes artifacts\ -- move the zips and the APK out first
packaging\windows\buildmsi.bat          # artifacts\Enigma.HardCopy.1.7.0.msi

# 3. Release gates
#  - Phone: install the APK over 1.6.0; print a backup at each density and scan it: docs/android.md, section 8.
#  - Windows: install the MSI over 1.6.0; one entry in Installed apps, at 1.7.0; back up and recover a file.

# 4. Push
git push origin main develop 1.7.0

# 5. GitHub release "1.7.0": notes from RELEASENOTES.md "## 1.7.0"; attach the zips, the MSI and the APK
```
