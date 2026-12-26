# CODE-REVIEW-F096 — `Assert.All` that fails on nothing

**Item:** CODE-REVIEW-F096 — TEST-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-f096-assert-all-empty`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every `Assert.All` over something the code under test produced now fails when there is nothing to look at, instead of passing.
That is the finding's eight places and the eight others of the same kind.

## Files/modules touched

- Modified: test files of `Enigma.HardCopy.Core.UnitTests`

## Deviations & follow-ups

- One `Assert.All` stays as it was: it runs over a literal in the test itself.


## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
