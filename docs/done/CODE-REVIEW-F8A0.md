# CODE-REVIEW-F8A0 — Names of private static fields

**Item:** CODE-REVIEW-F8A0 — STYLE-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-f8a0-static-field-names`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The four private static fields named in PascalCase are `_seen`, `_gate`, `_early` and `_product` now, as `.editorconfig` asks. No
private field in `src/` breaks the rule any more.

## Files/modules touched

- Modified: `UnhandledErrorPolicy.cs`, `UnhandledExceptionHooks.cs`, `ProductInformation.cs`

## Deviations & follow-ups

- Some test classes name theirs in PascalCase too (`AppIconTests`, `MainWindowViewModelTests`, the packaging tests). The finding is
  about `src/`; they are left as they are.


## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1093 passed**, 0 failed. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
