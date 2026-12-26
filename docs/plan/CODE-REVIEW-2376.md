# CODE-REVIEW-2376 — [High] Contain camera & picker failures

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2376-contain-camera-failures`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A camera that fails to start, or a save picker that fails to open, is reported on the screen and leaves the scan session usable.

## Finding

**EXC-01 — [High] Recover app: a failed camera start or save picker escapes its command** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `StartCameraAsync` sets `State = Starting` and awaits the scanner with no `try`; the scanner catches `Java.Lang.Exception` only, so a .NET exception (`CameraXScanner.cs:178`, `:319`, the permission request at `:116`) or a failing save picker leaves the command. The screen stays in `Starting` with every button hidden or disabled, and since the Recover app has no last-resort handler (EXC-02) the exception ends the process — the codes scanned so far exist only in memory.

*Rule* — review-standards `reference/exceptions.md` §UI command handlers (*Unhandled command failure*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:338-359`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:507-508`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:116-137`

## Context & constraints

- `StartCameraAsync` sets `State = Starting` and awaits with no `try`; every button is hidden or disabled in that state.
- The codes scanned so far exist in memory only, so an exception that ends the process loses them.

## Steps

1. `ScanSessionViewModel.StartCameraAsync`: catch what the scanner throws, log it, set `CameraProblem = Strings.CameraUnavailable` and return to `Ready`. A cancellation returns to `Ready` without a problem.
2. `SaveAsync`: move the picker call inside the `try`, and report a picker failure through `INotificationService`.
3. `CameraXScanner.StartAsync`: permission request inside the `try`; catch every exception except `OperationCanceledException` and return `Unavailable`.
4. Tests: a scanner that throws, then starts on retry; a picker that throws; codes already read survive both.

## Acceptance criteria

- After a throwing `StartAsync`: `State` is `Ready`, `CameraProblem` is set, `StartScanningCommand` can run, and the codes read so far are still there.
- After a throwing picker: one error is published, `IsBusy` is false, and `SaveCommand` can run.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- The process-wide handlers (EXC-02).
- The wording of the failure (EXC-04).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Breadth of the two catches | Every exception except cancellation | This is the outermost frame of a user action, and what a device's camera stack or document provider throws is open-ended | A list of expected types, which is what let the failure through |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
