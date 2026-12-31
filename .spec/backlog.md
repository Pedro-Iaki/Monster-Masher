# Backlog

**The single source of truth for task status.** Definitions live in [tasks.md](tasks.md) (T-xxx);
future/unscheduled items are BL-xxx and get promoted to T-xxx when scheduled.

Status: `todo` · `doing` · `done` · `blocked` · `dropped`
Priority: P0 (prototype goal) · P1 (should) · P2 (could) · P3 (future game)

## Current spec (SPEC-001)

| ID | Task | Milestone | Priority | Status | Notes |
|---|---|---|---|---|---|
| T-001 | Spec, constitution, plan | M0 | P0 | done | |
| T-002 | Design deep dives | M0 | P0 | done | |
| T-003 | Decisions, backlog, progress | M0 | P0 | done | |
| T-004 | Project skills | M0 | P1 | done | |
| T-010 | Solution scaffold | M1 | P0 | done | |
| T-011 | Rng + math | M1 | P0 | done | |
| T-012 | Genome model + catalog | M1 | P0 | done | |
| T-013 | Compatibility | M1 | P0 | done | |
| T-014 | Trait + blueprint + species | M1 | P0 | done | |
| T-015 | Content loader/validator + content files | M1 | P0 | done | |
| T-016 | Cost, chimeric level, slots | M1 | P0 | done | |
| T-020 | Entity composition | M2 | P0 | done | |
| T-021 | Physics + bounce | M2 | P0 | done | |
| T-022 | Events + loop guard | M2 | P0 | done | |
| T-023 | Trigger context + TraitRuntime + pre-triggers | M2 | P0 | done | |
| T-024 | Trigger behaviours | M2 | P0 | done | |
| T-025 | Action behaviours + modifiers | M2 | P0 | done | |
| T-026 | Damage, statuses, stats | M2 | P0 | done | |
| T-027 | Weapons + clash | M2 | P0 | done | |
| T-028 | Summons | M2 | P0 | done | |
| T-029 | Scenarios + headless runner | M2 | P0 | done | |
| T-030 | Fusion params + balance config | M3 | P0 | done | |
| T-031 | Gene pool + variation + free pre-pass | M3 | P0 | done | |
| T-032 | Trait stage | M3 | P0 | done | |
| T-033 | Fill + conflicts | M3 | P0 | done | |
| T-034 | Mutation | M3 | P0 | done | |
| T-035 | Leftovers/duplicates | M3 | P0 | done | |
| T-036 | Inheritance | M3 | P0 | done | |
| T-037 | Evaluator | M3 | P0 | done | |
| T-038 | Scores, draw, engine facade | M3 | P0 | done | |
| T-039 | Collection persistence | M3 | P0 | done | |
| T-040 | App framework + UI kit | M4 | P0 | done | |
| T-041 | Controllers | M4 | P0 | done | |
| T-042 | Formatting | M4 | P0 | done | |
| T-043 | Hub screen | M4 | P0 | done | |
| T-044 | Mixer screen | M4 | P0 | done | |
| T-045 | Fusion results screen | M4 | P0 | done | |
| T-046 | Arena setup screen | M4 | P0 | done | |
| T-047 | Arena screen + renderer + stats | M4 | P0 | done | |
| T-048 | Dev tools | M4 | P1 | done | |
| T-050 | Lab CLI | M5 | P0 | done | |
| T-051 | README + CLAUDE.md | M5 | P1 | done | |
| T-052 | Full test pass + walkthrough | M5 | P0 | done | |
| T-053 | First balance pass | M5 | P1 | done | |
| T-054 | Progress + backlog update | M5 | P1 | done | |
| T-060 | Profile model + overrides + store | M6 | P0 | done | FB-14 |
| T-061 | Analytics: batch runner, Parquet store, digest | M6 | P0 | done | FB-14 |
| T-062 | Live content provider | M6 | P0 | done | FB-14 |
| T-063 | Text field widget | M6 | P0 | done | |
| T-064 | Profiles screen | M6 | P0 | done | |
| T-065 | Run report screen | M6 | P0 | done | |
| T-066 | Lab --profile / --record | M6 | P1 | done | |
| T-067 | Global modifiers: ranges, areas, homing, aim, knockbacks (FB-17) | M6 | P0 | done | D-046 |
| T-070 | Copy the approved plan into the spec | M7 | P0 | done | the folder name was already fixed |
| T-071 | Digest of the five recorded runs as test data | M7 | P0 | done | AC-10 |
| T-072 | `Chimera.Balance` project, own tests | M7 | P0 | done | D-047 |
| T-073 | Parquet.Net instead of DuckDB, also in Lab | M7 | P0 | done | D-048, AC-9 |
| T-074 | `[Tune]` and parameter discovery | M7 | P0 | done | D-049, AC-14 |
| T-075 | Value types, ranges, bands, checks between values | M7 | P0 | done | D-053, AC-11 |
| T-076 | Profile format, safe files, visible load errors | M7 | P0 | done | AC-13 |
| T-077 | Overrides before content is built | M7 | P0 | done | D-051 |
| T-078 | Genome, species and scenario parameters | M7 | P0 | done | FB-19 |
| T-079 | Tuning classes for values in `.cs` files | M7 | P0 | done | D-050, AC-12; default fights identical to before |
| T-080 | UI kit: tooltips, sliders, bands, dialog, menu | M7 | P0 | done |  |
| T-081 | Editor per value type | M7 | P0 | done | FR-71 |
| T-082 | New profile screen | M7 | P0 | done | FR-72 |
| T-083 | Tooltips on every screen | M7 | P0 | done | FR-73 |
| T-084 | Comparability check and automatic baseline | M7 | P0 | done | FR-76 |
| T-085 | Delta statistics | M7 | P0 | done | D-056, AC-15 |
| T-086 | Key figures and biggest changes | M7 | P0 | done | FR-74 |
| T-087 | Cell deltas, dot chart, pacing targets, settings diff | M7 | P0 | done | FR-75 |
| T-088 | Presenter tests, longer screenshot tour | M7 | P0 | done | `Chimera.App.Tests` |
| T-089 | Docs and skills | M7 | P1 | done |  |

## Future / unscheduled

| ID | Item | Priority | Source |
|---|---|---|---|
| BL-F01 | Interlinked room map, room assignment, invader door | P3 | Doc §2 |
| BL-F02 | Roguelite run loop, resources, fusion costs from chimeric level | P3 | Doc §5 |
| BL-F03 | Gradual unlocking of fusion parameters (meta progression, items) | P3 | Doc §4 |
| BL-F04 | Lifespan, retirement, eggs, storage | P3 | Doc §6 |
| BL-F05 | Generals and passive buffs | P3 | Doc §6 |
| BL-F06 | Async PvP with stored retirees | P3 | Doc §6 |
| BL-F07 | Family tree view | P3 | Doc §6 |
| BL-F08 | Upgrades outside fusion | P3 | Doc §5 |
| BL-F09 | Rename monsters (text input) | P2 | D-027 |
| BL-F10 | Scenario editor / more scenarios (many vs few, weak vs strong allies matrix) | P2 | Doc §4 |
| BL-F11 | Content hot-reload in the app | P2 | Dev speed |
| BL-F12 | Spatial partitioning for 100+ entity fights | P2 | Spectacle scaling |
| BL-F13 | Visual polish: particles, screen shake, sprite art per appearance | P2 | Doc §2 feel |
| BL-F14 | Audio | P3 | — |
| BL-F15 | Fusion preview: expected genome ranges before fusing | P2 | Designer UX |
| BL-F16 | Per-scenario replay from evaluation in arena | P2 | Debugging |
| BL-F17 | Weapon durability UI and more clash modifiers | P2 | Doc §3 |
| BL-F18 | Status types beyond burn/slow/stun (poison, bleed, fear) | P2 | Content |
| BL-F19 | Lab: parameter sweeps + charts | P2 | Balance |
| BL-F20 | Review on-damaged chain strength (Minotaur x Porcupine lineages dominate Marathon, fight ~600+) | P1 | Lab session 1 |
| BL-F21 | Squad scenario inflates scores (benchmark is weak in groups); consider per-scenario benchmark or log-scaling | P1 | Lab session 1 |
| BL-F22 | Medic Moth rarely classified Support: aura radius vs ally spacing; revisit Support rule | P2 | Lab session 1 |
| BL-F23 | Offspring names often repeat within one fusion; add variety or numbering | P2 | UI walkthrough |
| BL-F24 | Presenter unit tests for the mixer, results and arena screens (profiles, report and hub are covered by T-088) | P2 | Architecture |
| BL-F25 | Opposite merge flips definition without re-checking lists/forced status (latent; all current opposite pairs share lists) | P2 | Code review |
| BL-F26 | Report: show noise/confidence | P1 | done: T-085, D-056 |
| BL-F27 | Data explorer: free-form graphs over the run Parquet files, built in the app (no SQL, D-048) | P2 | FB-14 |
| BL-F28 | Profile editor: tooltips describing what each balance value does | P2 | done: help text in `[Tune]` on every value, test-enforced |
| BL-F29 | Balance tooling overhaul: [plan](task-specific-plans/balance-tooling-overhaul.md) | P1 | done: T-070...T-089 |
| BL-F30 | Behavior switches (weapon tangibility etc.). Profiles and the editor support on/off values and options; the rules need the switch points | P1 | FB-20 |
| BL-F31 | Choose between named formulas in a profile. Same situation as BL-F30 | P2 | FB-18 |
| BL-F32 | Mixer at the smallest window (1200 x 700): mutation buttons are cut off and the stats line of the cards is tight | P2 | Screenshot tour |
