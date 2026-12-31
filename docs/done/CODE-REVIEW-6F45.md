# CODE-REVIEW-6F45 — [Medium] One bad image, not the import

**Item:** CODE-REVIEW-6F45 — [Medium] One bad image, not the import (EXC-02)
**Branch:** `review/code-review-6f45-one-bad-image`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

Whatever goes wrong with one imported image is now one line in the activity list, with the image's name, and the import goes
on with the next. Before, only four types of exception did that; a fault inside a decoder, or a picture that needs more
memory than there is, ended the import with a general error message.

## Files/modules touched

- Modified: `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs`
- Tests: `RecoverViewModelImportTests.cs`

## Deviations & follow-ups

- The list of three file exceptions is gone rather than followed by another `catch`: both did the same.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Wording for a decoder's fault | The existing "an unexpected error occurred", after the image's name | What the user can do is the same: leave that image out or scan it again |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1125 passed**, 0 failed. Fix cycles used: 0. 2 test cases added.
- Cancelling still ends the import: `ImportImages_Cancelled_KeepsWhatWasRead_AndSkipsTheRest`, unchanged.

## Documentation sweep

- Nothing stale.
