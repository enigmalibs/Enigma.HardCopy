# CODE-REVIEW-4E76 — [Medium] Test the adapters and the views

**Status:** IN PROGRESS
**Type:** CODE-REVIEW (2 phases)
**Branch:** `review/code-review-4e76-phaseNN-<slug>` (one per phase)
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The real adapters on the save, confirm and notify paths, the camera preview and every view are covered by tests.

## Finding

**TEST-01 — [Medium] The adapters on the save, confirm and notify paths, the camera preview and the Android head have no test** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the ViewModels are tested against fakes of these types, so the real truncate-then-write, the rule that only the primary button counts as agreement to save an unverified file, the swallowed `InvalidOperationException` of the notification and overlay services and the preview's frame hand-off are pinned by nothing; a regression on the save path ships with 886 green tests. No view is exercised either: the solution has no headless UI test.

*Rule* — review-standards `reference/tests.md` §Presence (*New behaviour without a test*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/StorageProviderSaveTarget.cs:12`
- `src/Enigma.HardCopy.Desktop/Services/StorageProviderFile.cs:19`
- `src/Enigma.HardCopy.Desktop/Services/StorageProviderFileDialogService.cs:27`
- `src/Enigma.HardCopy.Desktop/Services/ConfirmationService.cs:27`
- `src/Enigma.HardCopy.Desktop/Services/NotificationService.cs:26`
- `src/Enigma.HardCopy.Desktop/Services/ProgressOverlay.cs:26`
- `src/Enigma.HardCopy.Desktop/Services/AboutDialogService.cs:19`
- `src/Enigma.HardCopy.Desktop/Services/ThemeService.cs:23`
- `src/Enigma.HardCopy.Recover/Services/StorageProviderSaveTarget.cs:12`
- `src/Enigma.HardCopy.Recover/Services/StorageProviderRecoveredFileSaver.cs:24`
- `src/Enigma.HardCopy.Recover/Services/ConfirmationService.cs:26`
- `src/Enigma.HardCopy.Recover/Services/NotificationService.cs:20`
- `src/Enigma.HardCopy.Recover/Controls/CameraPreview.cs:30`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:51`

## Context & constraints

- `Avalonia.Headless.XUnit` 12.1.4 is compiled against xunit v3 3.x: under 4.x its discoverer fails with `MissingMethodException`. A sibling repository therefore drives `Avalonia.Headless` from its own fixture.
- Avalonia can be set up once per process, on one thread.

## PHASE01 — Adapter tests

**Status:** DONE
**Branch:** `review/code-review-4e76-phase01-adapter-tests`

### Steps

1. Fakes for `IStorageFile`, `IContentDialogService`, `IInfoBarService` and `IOverlayService`.
2. Tests for the save target, picked file, file dialogs, recovered-file saver, confirmations, notifications, overlay, about dialog and theme service.
3. Pin the rules: only the primary button is agreement; a missing host is logged, not thrown; an existing longer file is shortened.

### Acceptance criteria

- Each adapter in the finding has a test that fails when its rule is broken.

## PHASE02 — Headless view tests

**Status:** TODO
**Branch:** `review/code-review-4e76-phase02-headless-views`

### Steps

1. `Avalonia.Headless` and `Avalonia.Skia` 12.1.4 in the central package file; a fixture that owns the UI thread, shared by the two app test projects.
2. One smoke test per view, with its real ViewModel over fakes: it lays out, renders and has no binding error.
3. `CameraPreview`: a frame from a fake scanner is drawn; a detached preview stops listening.
4. Move any branch of `CameraXScanner` that needs no device behind the shared project's seams.

### Acceptance criteria

- Every view and window of both apps is loaded by a test.
- The whole suite still runs with `dotnet test --solution`.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Tests of the Android head on a device or an emulator.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Headless harness | `Avalonia.Headless` with our own fixture | The review's `Avalonia.Headless.XUnit` does not run on xunit.v3 4.x | Moving the solution back to xunit.v3 3.x |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
