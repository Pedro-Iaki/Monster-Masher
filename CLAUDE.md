# CLAUDE.md

Prototype of a monster-fusion roguelite (C# .NET 8 + Raylib-cs). Read `.spec/README.md` first; the
backlog (`.spec/backlog.md`) is the source of truth for task status, and `.spec/progress.md` has the
latest session notes.

## Commands

- Build: `dotnet build Chimera.sln` (must stay at 0 warnings)
- Test: `dotnet test Chimera.sln` (`Chimera.Core.Tests`, `Chimera.Balance.Tests`, `Chimera.App.Tests`)
- App: `dotnet run --project src/Chimera.App` · UI check without a human: `-- --screenshot-tour <dir>`
- Balance: `dotnet run --project tools/Chimera.Lab -c Release -- --help`

## Rules (see `.spec/constitution.md`)

- `Chimera.Core` references no package and no other project (a test checks it), so never raylib. All randomness goes through a seeded `Rng`; never use
  `string.GetHashCode` or `Random.Shared` in rules (use `StableHash`, `Rng.Derive`).
- Content lives in `content/*.json`. Every balance number is declared once and marked `[Tune]`: in
  content JSON, or in a `[TuneGroup]` class beside the code that uses it (skill `add-testable-parameter`).
- Balance tooling (parameters, profiles, batches, run data, reports) lives in `src/Chimera.Balance`; Core
  never reads `[Tune]`. Parquet.Net is the only data library.
- Balance profiles (`profiles/*.json`) are written by the app, never by hand. Run data
  (`data/runs/*/*.parquet`) is git-ignored.
- App layering: views draw a view model and emit intents; presenters never call raylib; controllers
  own state and use cases.
- Any rule the game design doc does not specify gets a `D-xxx` entry in `.spec/decisions.md`.
- The app loads a system font with Latin-1 letters and signs (`°`, `±`, `×`) plus arrows, dashes and `≤ ≥ Δ`.
  To use another symbol, add it to `Ui.Glyphs` (D-057).
- Every control in the UI kit takes a tooltip as a required argument: say what it does, or why it is disabled.
- When taking screenshots with raylib, flush the batch (`Rlgl.DrawRenderBatchActive()`) before reading the screen.

## Skills

`.claude/skills/`: `add-genome`, `add-species`, `add-testable-parameter`, `balance-lab`, `verify`,
`sdd-update`, `feedback`. User feedback is logged in `feedback/` (tagged `FB-<n>`, one file per domain).
