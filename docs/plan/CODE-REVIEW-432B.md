# CODE-REVIEW-432B — [Medium] Desktop host root and disposal

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-432b-host-root-disposal`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The Desktop app's configuration does not depend on the directory it was started in, and its host is disposed at exit.

## Finding

**MVVM-01 — [Medium] Desktop composition root: content root left at the working directory, host never disposed** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `Host.CreateApplicationBuilder()` with default settings reads `appsettings.json` from, and watches, whatever directory the app was started in, so configuration depends on how it was launched; and the host is stopped but not disposed at exit, so the console logger's queue is not flushed and disposable singletons are never disposed. The Recover app gets the content root right (`src/Enigma.HardCopy.Recover/App.axaml.cs:63-67`).

*Rule* — avalonia *Bootstrapping — Avalonia lifetime + IHost*.

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/App.axaml.cs:40`
- `src/Enigma.HardCopy.Desktop/App.axaml.cs:87-93`

## Context & constraints

- The Recover app sets the content root already.

## Steps

1. Build the host with `ContentRootPath = AppContext.BaseDirectory`.
2. Dispose the host after `StopAsync` in the `Exit` handler.
3. Move the builder's configuration into a method a test can call, and assert the content root from another working directory.

## Acceptance criteria

- The content root is the application's directory whatever the working directory is.
- The host is disposed after the safety net is detached.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Adding a configuration file.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
