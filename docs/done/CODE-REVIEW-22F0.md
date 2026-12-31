# CODE-REVIEW-22F0 — [Low] A limit of printed pages

**Item:** CODE-REVIEW-22F0 — [Low] A limit of printed pages (PERF-01)
**Branch:** `review/code-review-22f0-page-limit`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

A backup is composed on at most 500 pages. A longer one is refused before a symbol is rendered, and the page says how many pages
it would take. The estimate warns when the worst case is above the limit; it does not refuse, because the file may compress.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Core/TooManyPagesException.cs`
- Modified: `InputLimits.cs`, `PdfComposer.cs`, `IPdfComposer.cs`, `IBackupPdfBuilder.cs`, `BackupViewModel.cs`, the desktop
  `Strings`, `README.md`, and tests

## Deviations & follow-ups

- Found while measuring, and older than this run: the README says the *Small* density costs more pages. It takes **fewer** than
  *Medium*: 15 KB fit a page at Small, 12 KB at Medium and 18 KB at Large. Not changed here.
- Above 99,999 codes the refusal still speaks of codes, not of pages: that limit belongs to the format and is met first.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the check is | In `PdfComposer`, on the layout it prints from | Every caller is covered, and the count is the real one |
| Recovery | Has no such limit | A thicker backup made by 1.6.0 stays readable |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1188 passed**, 0 failed. Fix cycles used: 1 (a missing `using` in a
  test). 3 tests added.
- Measured at the limit, on a computer with 16 logical processors:

| Density | File   | Codes  | Time | PDF    | Peak memory |
|---------|--------|--------|------|--------|-------------|
| Small   | 7.7 MB | 14,990 | 52 s | 315 MB | 2.1 GB      |
| Medium  | 6.1 MB | 5,997  | 48 s | 263 MB | 1.5 GB      |
| Large   | 9.2 MB | 5,997  | 62 s | 389 MB | 1.9 GB      |

  Medium and Large ran at the same time, before the check was added; Small ran alone, with it. 501 pages are refused at once.

## Documentation sweep

- `README.md`, *Limitations*: at most 500 sheets per backup.
