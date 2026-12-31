# Progress Journal

Newest entry first. Each entry: date, what was done, what changed in decisions, what is next.

## 2026-12-31 — Session 4 (one number control)

- User feedback: some values had a slider, short whole numbers a row of dots. All numbers now use the slider;
  the dot editor (`TuneEditor.Stepper`) is removed.
- Categories without a match are hidden while searching or filtering.

## 2026-12-30 — Session 3 (balance tooling overhaul implemented)

**Done:** T-070…T-089, the whole [plan](task-specific-plans/balance-tooling-overhaul.md).
- `Chimera.Balance` replaces `Chimera.Analytics`. DuckDB is gone; Parquet.Net reads and writes all run data,
  including the runs DuckDB wrote. Lab writes Parquet instead of CSV.
- `[Tune]` finds and describes 598 values in `balance.json`, genomes, species, scenarios and seven classes in
  `.cs` files. Each profile gets its own fresh set of content; files keep the defaults.
- New profile editor: categories, search, filters, an editor per value type, bands, grids, undo, tooltips.
- New report: key figures, likely/luck labels, deltas beside every value, score chart, settings diff,
  automatic baseline.
- Tooltips on every screen. Delete always asks first.

**Fixed** (found while planning): profiles overwriting each other, values that crash fights, ignored unknown
overrides, `baseLifespan` without effect, unreadable profiles and runs hidden or breaking the screen.
A profile's limits also no longer reach the save file of the player's chimeras.

**Decisions:** D-047…D-057. D-044 is superseded, D-046 partly. Constitution P4 reworded.

**Checks:**
- Fights with old and new code are identical: 258 of 258 lines for Default, and for a profile with modifiers.
- The five recorded runs give the same figures as before.
- Same profile, 91 pairs of seeds: a wrong "Biggest changes" entry in 0 to 2 pairs (see D-056).
- 124 tests, 0 warnings. The screenshot tour ran at 1600 x 900 and at the smallest size, 1200 x 700.

**Finding:** 2 fights per scenario only show very large effects. In the tour's example, Stone Golem going from
201 to 592 in Escort is marked likely in the table but does not reach "Biggest changes". Use 5 or more fights per
scenario to judge a change, or the average of all scenarios in the score chart.

**Next:** BL-F30 (behavior switches) is the natural follow-up: profiles and the editor already support them.

## 2026-12-30 — Session 2 (planning only: balance tooling overhaul)

- Wrote `task-specific-plans/balance-tooling-overhaul.md`: `Chimera.Balance`, Parquet.Net instead of DuckDB,
  `[Tune]`, tunable content and `.cs` values, new profile editor and report. No code changed.
- **Blocker found:** `Chimera.sln` does not build because `src/Chimera.App` is named
  `src/RENAMED-Chimera.App.txt`. The app project builds on its own; 68 tests pass.
- **Bugs found (not fixed):** profiles whose names differ only by case or symbols overwrite each other;
  some values crash fights or produce NaN; batches ignore unknown overrides silently;
  `fusion.baseLifespan` has no effect in a profile.
- **Decisions:** none accepted yet. D-047...D-056 are drafts in the plan.
- **Review:** the user accepted the defaults for all four questions (section 10 of the plan).
- **Next:** start T-070 when the user gives the go-ahead. No code before that.

## 2026-12-30 — Session 1c (FB-17 global modifiers)

- Follow-up: every balance value has a `[Description]` shown as a tooltip in the profile editor (search also
  matches descriptions). Test-enforced; BL-F28 done. Clarified Homing mult = multiplier on Sim > Steer rate.

- Added `modifiers` to balance.json (11 values: ranges, areas, homing, aim, knockbacks), applied at the
  single computation point of each value; shows up in the profile editor automatically. D-046, T-067.
- New behavior: contact knockback and projectile knockback (default 0 = unchanged).
- 10 new tests (editor coverage + behavior per modifier kind); 67 green, 0 warnings; tour screenshot 12b.
- Still open from the same feedback round: FB-18 (formulas), FB-19 (per-content values), FB-20 (toggles);
  per-monster genomes for contact damage/knockback/homing (FB-04, FB-15).

## 2026-12-30 — Session 1b (balance profiles, FB-14)

**Done:** T-060…T-066.
- Profiles = named overrides on balance.json, edited in the app: steppers, typed values, reset, filter,
  "only changed"; rename/describe/duplicate/delete. Active profile applies live to mixer, arena and cards.
- New `Chimera.Analytics` project (DuckDB.NET): batch runner, Parquet run store (run/fights/offspring),
  SQL digest (pacing, species strength vs benchmark, fusion outcomes, plain-language flags).
- Run report screen with A/B comparison. Lab: `--profile NAME`, `--record`.
- Screenshot tour extended (11–14). 57 tests green, 0 warnings.

**Decisions:** D-042…D-045.

**Finding:** between two profiles with the same seed, species scores move by up to +-150 with 1 run per
fight. Fights are chaotic, so the same seed does not mean the same fight once balance changes. Use
2+ runs per fight for comparisons; BL-F26 tracks showing noise in the report.

## 2026-12-30 — Session 1 (implementation)

**Done:** all SPEC-001 tasks T-004…T-054 (see backlog).
- Core model: genomes/compatibility/traits/blueprints, JSON content (75 genomes, 16 species, 5 scenarios,
  balance), cost + chimeric level, full fusion pipeline (9 stages), parallel headless evaluator,
  material score, top-% drawing, inheritance, persistence.
- Simulation: unified entity, physics, weapons with clashes, projectiles, summons with payload traits,
  social triggers, statuses, damage pipeline, loop guard with deferred overflow.
- App: hub, mixer, results (alternatives + all offspring + fusion log), arena setup (presets/custom),
  live arena (follow, zoom/pan, speed, stats, loop badges); scripted screenshot tour.
- Lab CLI with species report, pacing metrics, chained fusions, CSV + summary.
- 53 tests green (every numeric example of doc §4/§5 reproduced). Build: 0 warnings.
- Independent code review of Core found 9 issues; 8 fixed with regression tests (D-039…D-041):
  unbounded nested summons, summon penalty missing at runtime, Low mutation ~1% instead of 5%,
  forced genomes lost to conflicts/mutation, shield double-credit, loop hard-stop blaming victims,
  free-genome stacking clamped, on-kill firing on ally kills. #9 (opposite merge skipping list
  re-check) is latent with current content: BL-F25.
- After the fixes, Support fell to 1% of offspring (self-shields no longer count); see BL-F22.

**Decisions:** D-028…D-041 (steering, loop deferral, weapon handedness, pacing pass, burn ticks,
common random numbers, scenarios as content, snapshots for views, trigger directions, screenshot
tour, classic .sln).

**Findings (Lab, seed 7, 60 fusions / 816 offspring, 5.9 s):**
- Pacing before D-031: 0% of scenario fights decided; after: 60–90% decided, 17–28 s average.
- corr(chimeric level, fight score) = 0.43; mean fight rises monotonically with level bucket
  (106 → 276). The cost model tracks power reasonably.
- Low integrity lowers mean fight (171 vs ~200); mutation trends slightly negative (209 None → 175 Extreme).
- Category distribution does not collapse (Skirmisher 29%, Tank 23%, Carry 18%, Duelist 15%, CC 8%, Support 8%).
- Outliers: on-damaged chains (Minotaur × Porcupine) reach ~650 fight. Logged as BL-F20.
- A default fusion (24 offspring × 5 scenarios × 2 runs) takes ~1 s.

**Next:** BL-F20/F21 balance follow-ups, presenter tests (BL-F24), then the room map (BL-F01).

## 2026-12-30 — Session 1

- Read `docs/game-design-v2.md` (copied from the upload) and produced the SDD set: constitution, spec,
  plan, six design deep dives, task breakdown, backlog, decision log (D-001…D-027).
- Verified toolchain: .NET 8 SDK, Raylib-cs 7.0.2 from the package mirror, window opens on the desktop.
