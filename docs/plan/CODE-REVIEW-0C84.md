# CODE-REVIEW-0C84 — [High] Cap the claimed chunk count

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-0c84-cap-chunk-count`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

No code, typed, imported or scanned, can make either app allocate or loop in proportion to a chunk count it merely claims.

## Finding

**SEC-01 — [High] The chunk count in a code's header is trusted without an upper bound** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the CRC-32 covers the payload only, so a code such as `EHC1:AAAA:1/2000000000:<crc>:<payload>` with an intact payload is accepted; the session adopts the total, and every `Status` read then allocates a list sized to it and loops over it under the lock. The result is a multi-gigabyte allocation (`OutOfMemoryException`) or a frozen UI thread — on Desktop from one typed or imported code, on the phone from any QR code of this shape the camera sees — and the session is lost. No test feeds a total above a few hundred.

*Rule* — review-standards `reference/security.md` §Deserialisation and parsing (*Unbounded input*), raised from its Medium default: one 40-character input triggers it, and a code can be authored by someone else.

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/HeaderCodec.cs:101-103`
- `src/Enigma.HardCopy.Core/HeaderCodec.cs:175-176`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:81-97`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:267-271`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:273-290`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:567-569`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:570-572`

## Context & constraints

- The CRC-32 covers the payload only, so the total in a header is unauthenticated.
- `PageLayout.Estimate` formats a worst-case header through `HeaderCodec.FormatHeader`, so a cap there also reaches the backup page's estimate.
- Both apps read `RecoveryStatus.MissingIndexes`: the Desktop lists 12 indexes, the phone up to 8 ranges, and both summarise the rest as a count.

## Steps

1. `HardCopyFormat.MaxChunkCount = 99_999`, documented with the reason for the value.
2. `HeaderCodec.TryParseCode` refuses a larger total; `FormatHeader` throws `ArgumentOutOfRangeException` for one.
3. `BackupEncoder` refuses, before formatting any code, a file that needs more chunks, with an exception of its own that carries both counts; the backup page turns it into a sentence. `PageLayout.Estimate` refuses the same way, and the page says so where the estimate goes.
4. `RecoveryStatus` gains `MissingCount`, and `MissingIndexes` is bounded by a documented constant. Both ViewModels and `IndexRanges.Format` take the count from `MissingCount`.
5. Tests: `HeaderCodecTests` (cap, cap + 1, `2000000000`), `RecoverySessionTests` (a claimed total at the cap gives a bounded list and the right count), encoder and estimate refusals, and the overflow text of both apps.

## Acceptance criteria

- `EHC1:AAAA:1/2000000000:<crc>:<payload>` is `Malformed`, and the session is untouched.
- A session whose total is 99,999 reports `MissingCount` 99,998 and a list no longer than its constant.
- Encoding a file that needs more than 99,999 chunks fails before any code is formatted, with a sentence that names the limit.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Limits on file and image size (SEC-02).
- A total that is wrong but plausible (SEC-03).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Value of the cap | 99,999 | Thousands of printed pages at any density; keeps the header at five digits a side and a full list at 400 KB | `int.MaxValue`; 10,000 (a 5 MB file at small density would pass it); a cap derived from the payload |
| How the missing codes are reported | A count plus a bounded list of the first ones | Both UIs list a handful and count the rest | A list of ranges in Core, which changes the API more than the finding needs |
| A file that needs too many chunks | A dedicated exception from the encoder | The page can then say why, instead of showing a generic failure | Letting `FormatHeader` throw half-way through the encoding |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
