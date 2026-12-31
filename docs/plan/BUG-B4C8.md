# BUG-B4C8 — MSI build deletes signing keys

**Status:** TODO
**Type:** BUG
**Branch:** `bugfix/bug-b4c8-msi-keeps-keystores`
**Run:** feature/2026-12-31-android-packaging

## Objective

`packaging/windows/buildmsi.ps1` never deletes an Android signing key.

## Context & constraints

- It starts with `git clean -dxf`, which deletes ignored files too. `*.keystore` and `*.jks` are ignored here, so a key kept
  in the working tree is deleted without a word. A lost key cannot be replaced: no later APK could update the installed app.
- `docs/android.md` says to keep the key outside the repository; the ignore rule exists because a copy may be in it.
- Enigma.Tasks' `buildmsi.ps1` keeps them (`-e '*.keystore' -e '*.jks'`). It is the one difference in behaviour found when
  the Windows and Linux scripts of the two repositories were compared.

## Steps

1. The two exclusions on the `git clean` line, and the script's help.
2. A test in `WindowsInstallerTests`, and one that both `.ps1` files of the folder are ASCII, as in Enigma.Tasks.
3. `README.md`, *Building the Windows installer*, step 1.

## Acceptance criteria

- The script's own `git clean` line, run in a scratch clone, deletes `bin/` and `artifacts/` and keeps both kinds of key.
- No warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- `artifacts\`, which the script still empties, as in Enigma.Tasks and the sibling applications.
- Building the MSI, which needs Windows and the WiX CLI.

## Beyond the draft

Security and deployment are the subject of the item; testing and documentation are steps 2 and 3. The other dimensions do
not apply to one line of a build script.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix it in this run | Yes, as its own item | The request asks to check the Windows scripts, and the loss cannot be undone | Only reporting it |
| Keep `artifacts\` too | No, documented | The same script in every sibling application | The Android script's exception |
