# Plan: Monster Fusion Prototype (SPEC-001)

## 1. Technology

| Concern | Choice | Why |
|---|---|---|
| Language / runtime | C# 12, .NET 8 (LTS) | Requested; LTS; SDK available |
| Rendering / input | Raylib-cs 7.x | Requested; thin, immediate mode, no engine lock-in |
| UI | Small in-house immediate-mode widget kit over raylib | raygui is not bundled with Raylib-cs; our needs are small |
| Serialization | System.Text.Json | In-box, source-generation friendly later |
| Run data | Parquet.Net | One small managed library reads and writes everything (D-048) |
| Tests | xUnit | Standard |
| Math | `System.Numerics.Vector2` | Shared by Core and Raylib-cs without a dependency |

## 2. Solution layout

```
chimera-prototype/
├─ Chimera.sln
├─ content/                     # data: genomes.json, species.json, balance.json
├─ src/
│  ├─ Chimera.Core/             # MODEL. headless rules, no raylib
│  │  ├─ Common/                # Rng, math helpers, ids
│  │  ├─ Genomes/               # definitions, instances, catalog, compatibility
│  │  ├─ Traits/                # Trait composition
│  │  ├─ Monsters/              # MonsterBlueprint, species, lineage data
│  │  ├─ Content/               # JSON DTOs, loader, validator, ContentDatabase
│  │  ├─ Economy/               # cost calculator, chimeric level, slots
│  │  ├─ Fusion/                # pipeline stages, evaluator, scoring, inheritance
│  │  ├─ Simulation/            # World, entities, physics, behaviours, combat, loop guard
│  │  ├─ Scenarios/             # scenario definitions, headless runner, scoring
│  │  ├─ Persistence/           # collection store
│  │  └─ Tuning/                # [Tune] attribute, tuning classes of one content database
│  ├─ Chimera.Balance/          # balance tooling. Core + Parquet.Net
│  │  ├─ Tuning/                # finds parameters, checks and applies overrides
│  │  ├─ Profiles/              # profile model and files
│  │  ├─ Batches/               # runs the simulations
│  │  ├─ Runs/                  # run rows and Parquet files
│  │  └─ Reports/               # statistics, digest, comparison
│  └─ Chimera.App/              # raylib front end
│     ├─ Framework/             # app loop, screen router, UI kit, theme, camera
│     ├─ Controllers/           # CollectionController, FusionController, ArenaController, BalanceController
│     ├─ Presenters/            # one per screen, builds view models, handles intents
│     ├─ Views/                 # raylib drawing per screen + WorldRenderer
│     └─ Formatting/            # human readable genome/trait text
├─ tools/Chimera.Lab/           # balance CLI (headless)
└─ tests/                       # xUnit: Chimera.Core.Tests, Chimera.Balance.Tests, Chimera.App.Tests
```

Content files are linked into each project's output so every executable finds them beside itself.

## 3. Architecture summary

Full detail in [design/architecture.md](design/architecture.md).

```
  ┌─────────── Chimera.App ───────────┐
  │ View ──intents──▶ Presenter        │
  │  ▲                   │             │
  │  └──view model───────┤             │
  │                      ▼             │
  │                 Controller         │
  └──────────────────────┼─────────────┘
                         ▼
  ┌─────────── Chimera.Core (Model) ────────────────────────┐
  │ ContentDatabase ─▶ FusionEngine ─▶ OffspringEvaluator    │
  │                         │                 │              │
  │                    MonsterBlueprint   ScenarioRunner     │
  │                         │                 │              │
  │                         └──▶ MonsterSpawner ─▶ World     │
  └──────────────────────────────────────────────────────────┘
```

- A **MonsterBlueprint** is the persistent genetic description. A **World** instantiates blueprints
  into runtime **Entities** through the **MonsterSpawner**. Blueprints never hold runtime state.
- **FusionEngine** is a pipeline of small stages (`IFusionStage`), each unit-testable.
- **OffspringEvaluator** runs scenarios through **ScenarioRunner** on worker threads with one `World`
  per run; worlds share only immutable content.
- The App's **ArenaController** owns a live `World` and steps it at a fixed 60 Hz with a speed
  multiplier; the view interpolates nothing (fixed step is smooth enough at 60 fps).

## 4. Key data flows

### Fusion
1. `MixerPresenter` collects parents + `FusionParameters` from the view.
2. `FusionController.StartFusion()` launches a background task: `FusionEngine.Fuse(request, progress)`.
3. Engine generates K offspring (K from quality), evaluates each (parallel), scores, draws alternatives.
4. Presenter polls controller status each frame; on completion routes to `FusionResultsScreen`.
5. Adopt → `CollectionController.Adopt(offspring, consumeParents)` → saved to disk.

### Arena
1. `ArenaSetupPresenter` builds an `ArenaSetup` (teams of blueprints + optional scenario + seed).
2. `ArenaController` creates a `World` via `ScenarioFactory`, steps it per frame.
3. `ArenaPresenter` builds an `ArenaViewModel` (entity snapshot refs, focus, stats) for `ArenaView`.

## 5. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Simulation too slow for 24+ offspring × scenarios | Fixed-step, O(n²) small n, parallel evaluation, short scenario durations in `balance.json` |
| Infinite loops freeze sims | Event queue with per-owner action caps and global per-tick event cap (P7) |
| Non-determinism from parallelism | Each run gets its own `Rng` derived from (fusion seed, offspring index, scenario, run) |
| Rule sprawl in actions | Trigger context + modifier parameter bag; actions read only what they need |
| Content errors | `ContentValidator` runs at load and fails fast with readable messages; a test loads real content |

## 6. Testing strategy

- **Unit**: cost formulas (doc tables), duplicate merging (doc table), pre-trigger AND sequencing,
  compatibility lists, slot/depth rules, free genome rules, mutation bounds.
- **Property-style**: fuse random pairs across seeds; assert invariants (complete traits, slots,
  compat, chance ≤ 100, free genomes preserved).
- **Simulation**: determinism (same seed → same hash of final state), loop detection on a
  handcrafted looping monster, scenario completion.
- **Presenters**: the profile, report and hub screens run without a window; intents in, view models out.
- **Manual**: screen walkthrough via `run` skill with screenshots.

## 7. Milestones

| Milestone | Content | Tasks |
|---|---|---|
| M0 Spec | This folder | T-001…T-004 |
| M1 Core model | Genomes, content, cost | T-010…T-016 |
| M2 Simulation | World, behaviours, loop guard, scenarios | T-020…T-029 |
| M3 Fusion | Pipeline, evaluator, scoring | T-030…T-038 |
| M4 Front end | Framework, screens | T-040…T-048 |
| M5 Lab & polish | CLI, docs, skills | T-050…T-054 |
| M6 Balance profiles | Profiles, batches, report | T-060…T-067 |
| M7 Balance tooling overhaul | `[Tune]`, new editor and report | T-070…T-089 |

See [tasks.md](tasks.md) for the breakdown and [backlog.md](backlog.md) for status.
