# FEATURE-4825 — Enigma.Avalonia.Desktop 1.4.0

**Item:** FEATURE-4825 — Enigma.Avalonia.Desktop 1.4.0
**Branch:** `feature/feature-4825-enigma-avalonia-desktop`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

`Enigma.Avalonia.Desktop` 1.3.0 → 1.4.0 in both apps, and one defect avoided that the update would have brought.

**A cancelled question could have closed another one.** Dialogs now take turns on their one host. `ContentDialogExtensions`
counted a dialog as open from the moment it was asked for, so cancelling one that was still waiting closed the one on
screen, and then showed the cancelled one. A dialog now counts as open once its turn has come, and one cancelled before that
is never shown.

**Enter answers a dialog now.** The library focuses the main button when a dialog opens. For both questions that is the
answer that loses nothing, which a test pins by pressing Enter.

`Enigma.Core` and `BouncyCastle.Cryptography` are no longer in the output: only the library used them.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.HardCopy.UI/Services/ContentDialogExtensions.cs`,
  `src/Enigma.HardCopy.UI/Services/ConfirmationService.cs` (a comment)
- Tests: `tests/Enigma.HardCopy.UI.UnitTests/Services/ConfirmationServiceTests.cs`

## Deviations & follow-ups

- A dialog cancelled while it waits reports the cancellation when its turn comes, not at once: the library has no way to
  leave its queue. No caller cancels a question while another is open today.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where to fix the cancellation | In the shared extension | Every dialog of both apps goes through it |

## Build/test evidence

- **Baseline of the run**, on the run branch at `ad4f031`, Debug, full rebuild: 0 warnings, 0 errors, Android head included;
  1093 passed, 0 failed (Core 569, UI 123, Desktop 288, Recover 113).
- After: 0 warnings, 0 errors, Android head included; **1096 passed**, 0 failed. Fix cycles used: 0.
- 3 tests added. The one for the waiting question failed before the fix.

## Documentation sweep

- Nothing stale: no document outside the release notes names the library's version or its behaviour.
