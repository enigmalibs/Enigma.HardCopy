# CODE-REVIEW-0C84 — [High] Cap the claimed chunk count

**Item:** CODE-REVIEW-0C84 — SEC-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-0c84-cap-chunk-count`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A code can no longer make either app allocate or loop by the chunk count it claims.

- **The cap:** `HardCopyFormat.MaxChunkCount` is 99,999. `HeaderCodec` refuses a larger total when it parses a code
  and throws for one when it formats a code.
- **The snapshot:** `RecoveryStatus` lists at most the first 1,000 missing indexes, and the new `MissingCount` counts
  them all. Both apps take the "and N more" figure from it.
- **The other direction:** a file that needs more chunks is refused before any code is formatted, with the new
  `BackupTooLargeException`. The backup page warns when the estimate exceeds the cap, and says how many codes a backup
  holds when generation is refused.

The printed format is unchanged. A backup of more than 99,999 chunks, which earlier versions could write in theory,
is no longer read.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Core/BackupTooLargeException.cs`
- Modified:
  - `src/Enigma.HardCopy.Core/{HardCopyFormat,HeaderCodec,RecoverySession,RecoveryStatus,BackupEncoder,IBackupEncoder,PageLayout}.cs`
  - `src/Enigma.HardCopy.Desktop/ViewModels/{BackupViewModel,RecoverViewModel}.cs`, `Resources/Strings.{resx,cs}`
  - `src/Enigma.HardCopy.Recover/ViewModels/{IndexRanges,ScanSessionViewModel}.cs`
  - the matching tests in the three test projects

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| An estimate above the cap | A warning; *Generate* stays available | The estimate assumes no compression, so the file may still fit |
| `MissingCount` | Computed from the total and the received count | It cannot disagree with them |

## Deviations & follow-ups

- None.

## Build/test evidence

**The run's baseline**, taken once on `review/2026-12-26-solution-review-fixes` at `cfc2215` (`develop` @ `f975eec`
plus the planning commit). Later devs of the run cite it:

- `dotnet build Enigma.HardCopy.slnx --no-incremental`: **0 warnings, 0 errors**, Android head included.
- `dotnet test --solution Enigma.HardCopy.slnx`: **886 passed**, 0 failed, 0 skipped.

**How each dev of the run is checked:** the solution without the Android head is rebuilt in full and the whole suite
run, while the Android head builds in an output folder of its own. Between them they cover every project.

**This dev:** 0 warnings, 0 errors; **900 passed**, 0 failed. 14 new tests cover the cap in both directions, a claimed
total of 2,000,000,000, the bounded snapshot, and the texts of both apps. Fix cycles used: 0.

## Documentation sweep

- Nothing stale: neither `README.md` nor `docs/android.md` states a limit or its absence.
