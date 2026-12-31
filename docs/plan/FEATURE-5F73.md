# FEATURE-5F73 — Android packaging folder

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-5f73-android-packaging`
**Run:** feature/2026-12-31-android-packaging

## Objective

Each platform has its folder under `packaging/`: `windows`, `linux`, and now `android`, as in Enigma.Tasks. One command
there, `packaging/android/android-signed-apk.sh`, builds the signed APK of HardCopy Recover into `artifacts/`.

## Context & constraints

- **Reference:** `Enigma.Tasks/packaging/android/android-signed-apk.{sh,ps1,bat}` (its FEATURE-BF89).
- **Where it is done today:** `scripts/publish-android.{sh,ps1}`. They sign with the release key and write
  `artifacts/Enigma.HardCopy.Recover-X.Y.Z.apk`, but have no batch twin, ask for no password, know no debug key, and
  build on top of what earlier builds left.
- **Windows and Linux were checked against Enigma.Tasks:** publish, install, uninstall and MSI scripts are all there and
  differ only in names, but for one line of `buildmsi.ps1` (BUG-B4C8).
- `scripts/publish.{sh,ps1}` build the release zips, another artifact. They stay.
- The script runs `git clean -dxf`: it is only ever tried in a scratch clone, never in this working tree.
- `.ps1` files are ASCII (Windows PowerShell 5.1 reads them in the ANSI code page), `.bat` files CRLF, `.sh` mode 100755.
- The Android build makes an `.aab` too in Release unless `AndroidPackageFormat=apk` is given: it stays on the command.

## Steps

1. `git mv` the two scripts to `packaging/android/android-signed-apk.{sh,ps1}` and bring them to Enigma.Tasks' behaviour:
   checks before anything is deleted, the clean (keystores and `artifacts/` kept), the password prompt, `--force` and
   `--debug-key` (`-Force`, `-DebugKey`), SDK chosen by this repository's `global.json`.
2. `android-signed-apk.bat`, which runs the `.ps1` past the execution policy and passes its arguments on.
3. Tests beside `WindowsInstallerTests`: what the clean keeps, the APK's name, the signing properties, ASCII, the batch twin.
4. `README.md` (*Publishing the release artifacts*, *Project layout*), `docs/android.md`, and the 1.7.0 notes, not yet tagged.

## Acceptance criteria

- In a scratch clone, the `.sh` run from another directory with a throwaway keystore leaves one APK in `artifacts/`, which
  `apksigner` verifies with that keystore's certificate. With `--debug-key` it leaves the `-debug-key` one.
- What was in `artifacts/` is still there; an APK of the same name is replaced. A keystore in the tree survives.
- Without a keystore, without a password and a terminal, or with an untracked file, the script stops and nothing was deleted.
- The `.ps1` does the same.
- No file outside `docs/plan/`, `docs/done/`, `docs/review/` and the notes of earlier releases names `publish-android`.
- No warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- `scripts/publish.{sh,ps1}` and the behaviour of `packaging/linux`.
- A release keystore, which is the maintainer's to create. Publishing, tagging or a version bump.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security | The password goes by `env:` reference, never on a command line; no silent fall-back to the debug key |
| Input validation | Unknown argument, `<Version>` not `X.Y.Z`, missing keystore, untracked files: refused before the clean |
| Error handling | Exit code 1 and the reason; a failed build leaves no APK of that name |
| Deployment & operations | The subject of the item |
| Testing | File-based tests, and real builds in a scratch clone |
| Documentation | Step 4 |
| Performance · concurrency · UX states · accessibility · observability · data migration · licensing | Not applicable: a build script, no application code and no new dependency |

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The scripts in `scripts/` | Moved, no copy left | Two ways to build one APK would drift; only the documentation names them | Forwarding scripts; keeping both |
| Name | `android-signed-apk.*` | The name in Enigma.Tasks, which the request points to | `publish.*`, as the other two folders |
| Environment variables | `HARDCOPY_ANDROID_*` kept | Documented since 1.2.0, and in the maintainer's shell | Enigma.Tasks' shorter pattern |
| Default keystore | `~/keystores/hardcopy-recover.keystore` | As Enigma.Tasks: the usual build needs no variable | None, as today |
| APK name | `Enigma.HardCopy.Recover-X.Y.Z.apk` kept | The name of every release so far | Enigma.Tasks' pattern without *Recover* |
| `git clean -dxf` | Adopted, with Enigma.Tasks' guards | A failed signing leaves an unsigned `-Signed.apk` the next build takes as up to date | Deleting only the Android `bin/` and `obj/` |
| Release notes | One line under 1.7.0 | 1.7.0 is neither tagged nor on `main`, so this ships in it | A new version |
