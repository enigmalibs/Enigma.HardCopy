# CODE-REVIEW-3A19 — [Medium] Size limits on external input

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3a19-input-size-limits`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A file, an image or a metadata block that is too large is refused with a message before anything is allocated for it.

## Finding

**SEC-02 — [Medium] External input is read whole into memory with no size limit** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — a multi-gigabyte file picked or dropped by mistake, an image whose header claims tens of thousands of pixels a side, or a metadata block recording an absurd size (any non-negative `long` is accepted, and it is the decompression limit) all allocate until the process fails with `OutOfMemoryException`, which none of the surrounding filters catch. The missing limit on the file to back up is a recorded decision (`BackupViewModel.cs:44-48`); the image and decompression cases have no such decision.

*Rule* — review-standards `reference/security.md` §Deserialisation and parsing (*Unbounded input*); `reference/performance.md` §I/O and data access (*Whole file in memory*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/StorageProviderFile.cs:56-63`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:259`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:341`
- `src/Enigma.HardCopy.Core/BackupEncoder.cs:124-125`
- `src/Enigma.HardCopy.Core/ImageDecoder.cs:63`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:203`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:333-365`
- `src/Enigma.HardCopy.Core/BackupMetadataCodec.cs:90`

## Context & constraints

- `BackupViewModel` records the decision "there is deliberately none" for the size of the file to back up. A recovery limit makes that untenable: a backup above it would print paper no recovery accepts.
- Since SEC-01, 99,999 chunks of 2,048 bytes hold about 195 MiB, so an incompressible file above that is refused already.

## Steps

1. `InputLimits` in Core: `MaxFileSizeInBytes` (256 MiB, for the file to back up and the recovered file), `MaxImageFileSizeInBytes` (256 MiB), `MaxImagePixelCount` (150 megapixels), each with its reason.
2. `InputTooLargeException` in Core; `IPickedFile.ReadAllBytesAsync` takes a maximum, checks the stream's length first and counts while copying when the length is unknown.
3. `ImageDecoder`: read the size from the image header (`SKCodec`) and refuse it before decoding pixels.
4. `BackupEncoder` refuses a larger file; `BackupMetadataCodec.TryParse` refuses a larger `s`; decompression stops at the smaller of the recorded size and the limit.
5. Both Desktop pages show the limit in a sentence. Update the recorded decision in `BackupViewModel`.
6. Tests for each limit, at the limit and just above it, with sizes faked rather than allocated.

## Acceptance criteria

- An image header that claims 50,000 × 50,000 pixels is refused without a bitmap being allocated.
- A metadata block with `s=9223372036854775807` is refused.
- Picking a file above the limit shows a message that names the limit, and the page stays usable.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Streaming the backup pipeline.
- Limits the user can configure.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Limit on the file to back up | The same 256 MiB as the recovered file | What the backup accepts, the recovery must accept | Keeping "no limit", which would print unrecoverable paper |
| 150 megapixels | An A4 page at 1,200 dpi is 139 megapixels | Covers every scan a printout needs | 100 megapixels, which refuses that scan |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
