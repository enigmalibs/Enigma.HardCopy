# CODE-REVIEW-3159-PHASE02 — Notifications and confirmations

**Item:** CODE-REVIEW-3159 — SOLID-02 of `docs/review/2026-12-26-solution.md`, second phase
**Branch:** `review/code-review-3159-phase02-notifications`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`INotificationService` and `IConfirmationService`, with their implementations, now exist once, in `Enigma.HardCopy.UI`.

- **Strings:** the four notification titles and the six unverified-save texts moved to the library's `UiStrings.resx`.
- **The one difference:** the apps word the question before discarding codes differently. Each registers a
  `DiscardQuestion` with its own title, body and button labels, and `ConfirmDiscardAsync` replaces
  `ConfirmStartOverAsync` and `ConfirmNewSessionAsync`.
- **Icons:** both apps used the same two glyphs, so they moved with the dialogs.

Titles, texts, buttons and icons are the ones each app had before. In the phone app, a notification that fails in an
unexpected way now reaches the safety net's `Forget()` instead of being dropped.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/Resources/{UiStrings.resx,UiStrings.cs,DialogIcons.cs}`,
  `src/Enigma.HardCopy.UI/Services/{INotificationService,NotificationService,IConfirmationService,ConfirmationService,DiscardQuestion}.cs`,
  `tests/Enigma.HardCopy.TestSupport/StringsContract.cs`, `tests/Enigma.HardCopy.UI.UnitTests/UiStringsTests.cs`
- Deleted: the four service files in each app
- Modified: strings, icons and registrations of both apps, both recovery ViewModels, `RecoverView.axaml`, and the
  fakes, strings tests and registration tests of both test projects

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Name of the shared strings class | `UiStrings` | A file that shows both kinds would have to qualify every use of a second `Strings` |
| Icon in `DiscardQuestion` | Left out | Both apps use the same glyph, so there is nothing to vary |
| Strings tests | One `StringsContract` in the test-support library | The third strings class would have needed a third copy of the test |

## Deviations & follow-ups

- The plan listed the icon among what differs between the apps; it does not.
- The two fakes of each service keep their shapes here; CODE-REVIEW-7620 merges them.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **902 passed**, 0 failed. Fix cycles used: 0.
- The count drops by one: six strings tests became three that check the same things, and two new tests pin each app's
  wording of the discard question.

## Documentation sweep

- `README.md`, *Project layout*: what the shared library holds.
