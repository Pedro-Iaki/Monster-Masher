# Spec: Monster Fusion Prototype (SPEC-001)

Status: **Active** · Owner: prototype team · Upstream: `docs/game-design-v2.md`

## 1. Purpose

Validate the monster fusion mechanic and its consequences for combat and balance before building
the full roguelite. The prototype must let a designer:

1. Fuse monsters with every parameter described in the design doc (sections 3, 4, 5).
2. See how offspring are scored through headless simulated fights, including loop exclusion.
3. Watch any monster (base or invented) fight in a visual arena and read end-of-fight stats.
4. Run batch experiments to answer balance questions (Lab).

## 2. Scope

### In scope

| Area | Design doc section | Notes |
|---|---|---|
| Genome model: physical, passive, pre-trigger, trigger, action, modifiers | 3 | Data driven |
| Values, chances, intensities, drawbacks, opposite genomes | 3 | |
| Active traits incl. pre-triggers, weapons, projectiles, summons, social triggers | 3 | |
| Whitelists / blacklists | 3, 7 | Scoped by partner slot |
| Genome cost, trait cost, chimeric level, trait slots by fusion depth | 5 | Placeholder numbers in `balance.json` |
| Full fusion pipeline with all six parameters | 4 | |
| Duplicate/leftover merging, value variation, mutation | 4, 5 | |
| Simulated fights, scoring, categories, genetic material score, top % draw | 4 | Headless, parallel |
| Infinite loop detection (sim) and safeguard (live) | 7 | |
| Free genomes in fusion | 6 | Granted by a dev tool, eggs are future |
| Fusion inheritance of wins, lifespan, shares, lineage | 6 | Data only |
| Unified entity system, trigger context | 7 | |
| Visual arena with camera focus, monster list, end stats | 2 | Single room |
| Persistent collection of invented monsters | — | Sandbox save |
| Balance Lab CLI | — | Added for the prototype's goal |

### Out of scope (tracked in backlog as future)

Roguelite run structure, interlinked room maps and invasion doors, meta progression and gradual
unlocking of parameters, eggs/retirement/generals, async PvP, family tree view, audio, fusion
resource costs beyond displaying the chimeric level, upgrades outside fusion.

## 3. Users and stories

- **US-1 Designer fuses monsters.** As a designer I pick two parents, set fusion parameters,
  optionally force genomes in/out, and get 1–5 alternatives to choose from, each with its score,
  category and full genome breakdown.
- **US-2 Designer inspects the fusion.** I can see every generated offspring (not only the
  alternatives), its fight score per scenario, its material score, and why any were excluded.
- **US-3 Designer tests an invention.** From the results or the collection I send a monster to the
  arena against a preset scenario or a custom team and watch it fight.
- **US-4 Designer follows the action.** In the arena I can pause, change speed, zoom, follow a
  monster from a list, and read per-monster stats when the fight ends.
- **US-5 Designer keeps inventions.** Adopted offspring are saved to a collection that persists
  between sessions, and can be used as parents again (fusion depth grows, slots unlock).
- **US-6 Designer studies balance.** A CLI runs many random fusions headlessly and writes Parquet and a summary
  output (score vs chimeric level, category distribution, loop exclusions, parameter effects).
- **US-7 Developer extends content.** Adding a genome or a base monster that reuses existing
  behaviours is a JSON edit only.

## 4. Functional requirements

### Genomes and traits
- **FR-01** Every genome has a definition (id, slot, value scale, base value, base cost, tags,
  family, conflict group, opposite, whitelist *or* blacklist, free-eligible flag) and instances carry
  a value.
- **FR-02** Physical genomes have defaults; absence of a genome means the default applies at no cost.
- **FR-03** A trait is always complete: one trigger and one action, plus zero or more modifiers and
  zero or more pre-triggers.
- **FR-04** Chance values are clamped to ≤ 100%.
- **FR-05** Compatibility lists are checked on every combination, including after mutation, and
  may reference an id or a tag, scoped to a partner slot.
- **FR-06** Summon actions attach the next generated trait(s) to the summoned object; summon traits
  do not use slots; payload traits do.

### Cost
- **FR-10** Genome cost scales proportionally with distance from base value (inverse for
  lower-is-better values). Drawbacks cost negative. Defaults and weapon appearances cost zero.
- **FR-11** Trait cost = (trigger base cost + action cost + modifier costs) × trigger scaling ×
  Π pre-trigger multipliers; harmful actions drop the trigger base cost.
- **FR-12** Chimeric level = Σ non-free genome costs outside traits + Σ trait costs.
- **FR-13** Trait slots = f(fusion depth); offspring depth = deeper parent + 1.

### Fusion
- **FR-20** Parameters: final genome count (min% – 100%), quality, degrees of control, mutation
  (None…Extreme), integrity, offspring choices (1–5).
- **FR-21** Offspring generation follows: value variation → base genomes (traits in order,
  integrity-driven) → fill → conflicts → mutation → leftover merge → free genomes.
- **FR-22** Duplicate merging uses `best + X% × lowest` with X by genome kind, timers merged in
  activation space, opposite values averaged first.
- **FR-23** Leftover drawbacks are discarded; leftovers never strengthen free genomes.
- **FR-24** Each offspring runs the scenario set headlessly; score = best scenario; category from the
  best scenario and stat profile; looping offspring are excluded.
- **FR-25** Final score = fight score + weighted genetic material score (fight dominates).
- **FR-26** Alternatives are drawn at random from the top % band given by quality.
- **FR-27** Offspring inherit: min lifespan, max wins, win shares, lineage union.
- **FR-28** Free genomes: union, same id summed, conflicts resolved by mutation, limit enforced,
  priority over lists, immune to variation and mutation.

### Simulation
- **FR-30** One entity type for monsters, weapons, projectiles and summons; placement strategy
  differs.
- **FR-31** Every trigger produces a standard trigger context; actions fall back to defaults.
- **FR-32** Pre-triggers work as an AND sequence; one event cannot satisfy both a pre-trigger and
  the main trigger.
- **FR-33** Tangible weapons clash (bigger wins and reverses the loser's spin; equal size pushes both).
- **FR-34** A loop guard caps effects per owner per tick; sims flag owners looping for N consecutive
  ticks; live fights suppress and display.
- **FR-35** Simulations are deterministic per seed and safe to run in parallel.

### Front end
- **FR-40** Hub/collection screen listing base library and saved chimeras with a detail panel.
- **FR-41** Mixer screen: parent pickers, parameter controls, genome include/exclude via degrees of
  control, fuse with progress.
- **FR-42** Results screen: alternatives, all-offspring table, adopt, test in arena.
- **FR-43** Arena setup: scenario presets or custom teams, seed.
- **FR-44** Arena: render fight, pause/speed, zoom/pan, follow from monster list, loop badges,
  end stats table.

### Lab
- **FR-50** CLI runs N random fusions with given or randomized parameters and writes the offspring
  as Parquet plus a text summary.

## 5. Acceptance criteria

- **AC-1** Unit tests reproduce every numeric example in design doc sections 4 and 5
  (cost tables, duplicate table, pre-trigger reductions, fusion depth).
- **AC-2** Fusing Minotaur + Archer Imp at default parameters completes in < 10 s on a desktop
  machine and returns the configured number of alternatives.
- **AC-3** A handcrafted looping monster (on damaged 100% → strike, vs itself) is excluded by the
  evaluator, and the live arena keeps running at full frame rate with it.
- **AC-4** Same seed + parameters → identical offspring list and scores (test).
- **AC-5** An adopted offspring survives an app restart and can be fused again at depth + 1.
- **AC-6** Lab produces a Parquet file and summary for 50 fusions without errors.
- **AC-7** `Chimera.Core` builds with no reference to raylib.

## 6. Balance profiles (SPEC-001 addendum, from FB-14)

- **US-8 Designer compares balance profiles.** I create named balance profiles in the app (no CLI, no
  JSON editing), tweak any balance number, make a profile active so fusions and fights use it immediately,
  run a simulation batch under a profile, and read a digested report, optionally compared to another run.
- **FR-60** A profile = name + description + overrides of tunable values (by path). The built-in
  "Default" profile has no overrides and cannot be edited.
- **FR-61** Profiles are created, duplicated, renamed, deleted and edited in the app. Every
  tunable value is editable (with an editor suited to its type, or typed) and can be reset to the default.
- **FR-62** One profile is active; changes apply to new fusions and new/restarted fights immediately.
- **FR-63** A batch run (species × scenario fights + N random fusions) can be started from the app for a
  profile, in the background, with progress. Runs use common random numbers, so runs with the same seed
  differ only because of the profile.
- **FR-64** Run data is stored as Parquet (fights, offspring, run metadata) and read and written with Parquet.Net.
- **FR-65** The report screen shows a readable digest of a run (pacing, species strength, fusion
  outcomes, flags) and deltas against a second run.
- **AC-8** Changing default HP in the active profile changes HP shown in the hub card and in a new fight
  without restarting the app.

## 7. Balance tooling overhaul (SPEC-001 addendum)

Background and reasoning: [task-specific-plans/balance-tooling-overhaul.md](task-specific-plans/balance-tooling-overhaul.md).

### User stories

- **US-9** I find a parameter by category, plain name or search, and understand it without reading code.
- **US-10** I change any tunable value, wherever it is defined, without breaking the simulation.
- **US-11** I open a report and know within seconds what changed, by how much, and whether to believe it.

### Functional requirements

- **FR-66** `[Tune]` is the only way a value becomes tunable. It carries the name, help text, category,
  range, unit and editor type.
- **FR-67** Parameters come from `balance.json`, genomes, species, scenarios and `.cs` tuning classes. The
  editor treats them all the same and shows where each one is defined.
- **FR-68** Profiles store numbers, on/off values and named options.
- **FR-69** Each parameter has a hard range (never exceeded) and a normal range (the slider's span).
- **FR-70** The complete content is validated with the overrides applied before a profile is activated or a
  batch starts. Problems are listed by designer name.
- **FR-71** Paired limits are edited as one band, and small tables as one grid.
- **FR-72** The editor filters by category, source, changed, and advanced.
- **FR-73** Every interactive control and every report figure has a tooltip.
- **FR-74** The report opens with key figures: value, baseline, delta, target and confidence.
- **FR-75** Every compared figure shows its delta beside it.
- **FR-76** The report warns when two runs are not comparable, and offers to run a matching baseline.

### Acceptance criteria

- **AC-9** No project references DuckDB. `Chimera.Core` references no package and no other project.
- **AC-10** The five runs recorded before the change open and give the same digest figures.
- **AC-11** Values that used to crash or corrupt a fight are refused with a readable message.
- **AC-12** One profile changes a `balance.json` value, a genome, a species trait and a `.cs` value. All four
  affect a batch. Two profiles can run at once without affecting each other.
- **AC-13** Profiles made before the change load with the same effect.
- **AC-14** A test fails if a tunable value has no name, help, category or valid range.
- **AC-15** Comparing two runs of the same profile with different seeds gives no headline change in at least
  9 of 10 tries.
