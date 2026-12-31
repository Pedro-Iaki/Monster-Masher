# Task Breakdown (SPEC-001)

Status lives in [backlog.md](backlog.md). This file holds the *definition* of each task: scope,
dependencies and done criteria. IDs are stable; never reuse an ID.

Legend: **Dep** = must be done first · **Done when** = acceptance for the task · **FR/AC** = spec links.

## M0 — Spec

| ID | Task | Dep | Done when |
|---|---|---|---|
| T-001 | Spec, constitution, plan | — | Documents reviewed and committed |
| T-002 | Design deep dives (architecture, genomes, fusion, simulation, UI, content) | T-001 | All design docs exist and agree with plan |
| T-003 | Decision log, backlog, progress journal | T-001 | Files exist, every open point from the doc has a D-xxx |
| T-004 | Project skills (`.claude/skills`) | T-002 | Skills for add-genome, add-species, balance-lab, verify, sdd-update |

## M1 — Core model

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-010 | Solution scaffold (sln, 4 projects, content linking, .gitignore, Directory.Build.props) | T-001 | `dotnet build` green | AC-7 |
| T-011 | `Rng` (seeded, forkable), math helpers | T-010 | Determinism test | FR-35 |
| T-012 | Genome definitions, instances, slots, scales, catalog | T-010 | Unit tests for value clamp/ratio | FR-01, FR-04 |
| T-013 | Compatibility (scoped white/blacklists, conflict groups) | T-012 | Unit tests for scope semantics | FR-05 |
| T-014 | Trait + MonsterBlueprint + species + summon payloads | T-012 | Blueprint from species builds | FR-03, FR-06 |
| T-015 | Content DTOs, loader, validator, real content files | T-012..14 | Test loads real content with zero errors | US-7 |
| T-016 | Cost calculator, chimeric level, slots | T-014 | Doc tables reproduced in tests | FR-10..13, AC-1 |

## M2 — Simulation

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-020 | Entity composition, Body, Health, StatBlock, placements | T-014 | Compiles, spawner builds entities | FR-30 |
| T-021 | Physics: movement, walls, bounce behaviours, pair collisions | T-020 | Balls bounce deterministically | |
| T-022 | Events, event queue, loop guard | T-020 | Loop test passes | FR-34, AC-3 |
| T-023 | Trigger context, TraitRuntime, pre-trigger AND sequencing | T-022 | Pre-trigger unit tests | FR-31, FR-32 |
| T-024 | Trigger behaviours (timer, event chance, proximity, weapon, projectile) | T-023 | Each trigger fires in a test world | |
| T-025 | Action behaviours + modifier param bags | T-023 | Each action has a smoke test | |
| T-026 | Damage & status systems, combat stats | T-020 | Armor/dodge/shield/lifesteal/thorns tests | |
| T-027 | Weapons (segments, spin, aim, clash, durability) | T-024 | Clash test | FR-33 |
| T-028 | Summons (template, payload traits, limits) | T-025 | Totem shaman spawns shooting totem | FR-06 |
| T-029 | Scenarios + headless runner | T-021..28 | All scenarios complete for all species | FR-35 |

## M3 — Fusion

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-030 | FusionParameters, balance config, request/report types | T-016 | — | FR-20 |
| T-031 | Gene pool + value variation + free-genome pre-pass | T-030 | Tests | FR-21, FR-28 |
| T-032 | Trait stage (integrity, seeds, assembly, summons, degrees of control) | T-031 | Invariant tests | FR-21, FR-06 |
| T-033 | Fill + conflict stages | T-032 | Tests | |
| T-034 | Mutation stage | T-033 | Bounds tests per level | |
| T-035 | Leftover/duplicate stage | T-033 | Doc duplicate table reproduced | FR-22, FR-23, AC-1 |
| T-036 | Inheritance stage (depth, lifespan, wins, shares, lineage, name) | T-030 | Tests | FR-27, FR-13 |
| T-037 | Evaluator (parallel scenarios, baseline, loop exclusion, category) | T-029 | Ouroboros excluded | FR-24, AC-3 |
| T-038 | Material score, final score, top-% draw, FusionEngine facade | T-037 | Determinism test, AC-2 timing | FR-25, FR-26, AC-4 |
| T-039 | Collection store (JSON persistence) | T-014 | Round-trip test | AC-5 |

## M4 — Front end

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-040 | App framework: loop, router, theme, UI kit, camera | T-010 | Empty screens navigable | |
| T-041 | Controllers: Collection, Fusion (background job), Arena | T-038, T-039 | — | |
| T-042 | Formatting (genome/trait text) | T-015 | — | |
| T-043 | Hub screen | T-040..42 | FR-40 |
| T-044 | Mixer screen | T-043 | Fusion runs with progress | FR-41 |
| T-045 | Fusion results screen | T-044 | Adopt + test in arena | FR-42 |
| T-046 | Arena setup screen | T-043 | Presets + custom teams | FR-43 |
| T-047 | Arena screen + WorldRenderer + end stats | T-046 | Walkthrough screenshot | FR-44 |
| T-048 | Dev tools (grant free genome, Ouroboros) | T-043 | — | D-026 |

## M5 — Lab & polish

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-050 | Lab CLI (batch fusions, CSV, summary) | T-038 | AC-6 | FR-50 |
| T-051 | README + CLAUDE.md | all | Build/run instructions verified | |
| T-052 | Full test pass + manual walkthrough | all | All green, screenshots | AC-1..7 |
| T-053 | First balance pass using Lab output | T-050 | Findings logged in progress.md | |
| T-054 | Progress journal + backlog update | all | Up to date | |

## M6 — Balance profiles (FB-14)

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-060 | Profile model + path overrides over BalanceConfig + store | — | Round-trip + override tests | FR-60 |
| T-061 | `Chimera.Analytics` project: batch runner, Parquet run store, digest queries (DuckDB) | T-060 | Batch writes 3 Parquet files; digest query test | FR-63, FR-64 |
| T-062 | Content provider: swap the active balance live in the app | T-060 | AC-8 | FR-62 |
| T-063 | UI kit: text field widget | — | Typed values and names | FR-61 |
| T-064 | Profiles screen: list, edit, activate, run batch | T-061..63 | Screenshot | FR-61, FR-63 |
| T-065 | Run report screen: digest + compare | T-061 | Screenshot | FR-65 |
| T-066 | Lab `--profile` / `--record` | T-061 | CLI run appears in app | FR-63 |

## M7 — Balance tooling overhaul

Reasons and details: [task-specific-plans/balance-tooling-overhaul.md](task-specific-plans/balance-tooling-overhaul.md).

| ID | Task | Dep | Done when | FR/AC |
|---|---|---|---|---|
| T-070 | Copy the approved plan into the spec files | — | Solution builds with 0 warnings | |
| T-071 | Save the digest of the five recorded runs as test data | — | Test compares against it | AC-10 |
| T-072 | Create `Chimera.Balance`, move code and tests | T-071 | Test proves Core has no reference | AC-9 |
| T-073 | Parquet.Net instead of DuckDB, including Lab | T-072 | AC-9, AC-10 | FR-64 |
| T-074 | `[Tune]` and parameter discovery | T-072 | AC-14 | FR-66 |
| T-075 | On/off and option values, ranges, bands, checks between values | T-074 | AC-11 | FR-68, FR-69 |
| T-076 | Profile format, file names, safe writes, visible errors | T-075 | AC-13 | FR-60 |
| T-077 | Apply overrides before building content | T-075 | A `baseLifespan` override reaches species | FR-70 |
| T-078 | Genome, species and scenario parameters | T-077 | Saved chimeras follow the active profile | FR-67 |
| T-079 | Tuning classes for `.cs` values | T-077 | AC-12, default results unchanged | FR-67 |
| T-080 | UI kit: tooltip rules, slider, band, grid, dial, dialog, undo | — | — | FR-73 |
| T-081 | Editor registry by value type | T-074, T-080 | — | FR-71 |
| T-082 | New profile screen | T-076, T-081 | Screenshot | FR-72 |
| T-083 | Tooltips on every other screen | T-080 | Tooltip is a required argument | FR-73 |
| T-084 | Run metadata, comparability check, automatic baseline | T-073 | Test | FR-76 |
| T-085 | Delta statistics | T-073 | AC-15 | FR-74 |
| T-086 | Key figures and biggest changes | T-084, T-085 | Screenshot | FR-74 |
| T-087 | Cell deltas, dot chart, pacing targets, settings diff | T-080, T-086 | Screenshot | FR-75 |
| T-088 | Presenter tests, screenshot tour | T-082, T-087 | All green | |
| T-089 | Update docs and skills | all | Up to date | |
