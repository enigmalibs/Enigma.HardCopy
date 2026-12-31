# CODE-REVIEW-AED4 — [Low] A token for AssembleAsync

**Item:** CODE-REVIEW-AED4 — [Low] A token for AssembleAsync (ASYNC-01)
**Branch:** `review/code-review-aed4-assemble-token`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

`RecoveryProgress.AssembleAsync` takes a `CancellationToken`. A cancelled call does not start the rebuild and changes nothing.

## Files/modules touched

- Modified: `src/Enigma.HardCopy.UI/Recovery/RecoveryProgress.cs` and the tests that call it

## Deviations & follow-ups

- The pages' commands pass no token: they have none, and neither page offers a way to cancel a rebuild.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Give the pages' commands a token too | No | Nothing would ever cancel it |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1180 passed**, 0 failed. Fix cycles used: 0. 1 test added.

## Documentation sweep

- Nothing stale.
