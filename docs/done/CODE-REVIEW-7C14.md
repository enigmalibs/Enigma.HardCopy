# CODE-REVIEW-7C14 — [High] Check what a save wrote

**Item:** CODE-REVIEW-7C14 — [High] Check what a save wrote (EXC-01)
**Branch:** `review/code-review-7c14-check-saved-file`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

A file is read back once it is written, and compared with what was meant to be written, byte for byte. Both apps save
through this one class, the backup PDF included.

- **It holds something else** (the tail of a longer file, a part missing): it is deleted, and the save has failed.
- **It cannot be read back**: the save has failed too, but the file is kept, because it may be whole. The message says not
  to rely on it.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/Services/SaveCheckException.cs`
- Modified: `StorageProviderSaveTarget.cs`, `ISaveTarget.cs`, `FailureMessages.cs`, `UiStrings.resx`, `UiStrings.cs`
- Tests: `FakeStorageFile.cs` (streams that cannot seek, files that cannot be read), `StorageProviderSaveTargetTests.cs`,
  `FailureMessagesTests.cs`
- `docs/done/FEATURE-A80A-PHASE03.md`: a wrong conclusion corrected. It said that a code was too fine for the emulated
  camera; the code was outside the picture.

## Deviations & follow-ups

- The plan compared length and SHA-256. The content is in memory anyway, so the bytes themselves are compared.
- Avalonia opens a file on Android with mode `wt`, which asks the provider to shorten it. The finding's case therefore needs
  a provider that ignores the mode. None was at hand; the test's stream plays its part.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What to throw | An `IOException` of its own type | Callers that handle a failed write handle this one; only the message differs |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1104 passed**, 0 failed. Fix cycles used: 0. 7 tests added.
- On the Android 16 emulator, with the Release build: a backup of 40 bytes scanned through the camera, and saved to
  *Downloads* over a file of 5,000 bytes and as a new file. Both hold 40 bytes with the recorded SHA-256.

## Documentation sweep

- Nothing stale.
