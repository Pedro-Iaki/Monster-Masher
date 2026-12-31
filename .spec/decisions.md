# Decision Log

Format: ID · date · status (Accepted / Superseded / Proposed) · decision · rationale · alternatives.
Numbers marked *placeholder* live in `content/balance.json` and are expected to change with tuning.

## Architecture & tooling

**D-001 · 2026-12-30 · Accepted — .NET 8 + Raylib-cs 7, three projects + tests.**
`Chimera.Core` (headless model), `Chimera.App` (raylib), `Chimera.Lab` (CLI), `Chimera.Core.Tests`.
*Why*: the core must run in tests/threads/CLI without a window (constitution P1). .NET 8 is LTS; .NET 10 SDK is also installed but 8 maximises compatibility.

**D-002 · 2026-12-30 · Accepted — "Model Controller Presenter" interpreted as M + C + P + passive View.**
Controllers own use cases and long-lived state; presenters build view models and translate intents; views are raylib drawing code returning intents. *Why*: the request named model/controller/presenter; immediate-mode raylib fits best with a view that is a pure function of a view model plus an intent list. *Alternative*: classic MVC with views pulling from models (rejected: leaks rules into drawing code).

**D-003 · 2026-12-30 · Accepted — Content as JSON, behaviour as registered C# classes.**
Genomes name a `behavior` (runtime class) or an `effect` (generic numeric handler). *Why*: adding genomes without code (US-7). *Alternative*: C# content registries (type safe but every tweak recompiles).

**D-004 · 2026-12-30 · Accepted — In-house immediate-mode UI kit.**
*Why*: Raylib-cs does not ship raygui; the needed widget set is small.

**D-005 · 2026-12-30 · Accepted — Save location.**
Collection saved to `$XDG_DATA_HOME|~/.local/share/ChimeraPrototype/collection.json` (LocalApplicationData). Overridable with `--save <path>`.

**D-006 · 2026-12-30 · Accepted — Single rectangular room for the prototype.**
The interlinked room map, room assignment and invader doors are deferred (BL-F01). Scenarios and the arena use one 40 × 28 m room.

## Genome rules

**D-007 · 2026-12-30 · Accepted — Compatibility list entries are scoped by partner slot.**
Syntax `scope/kind:value` (e.g. `action/tag:dash`). *Why*: a modifier that whitelists dash actions must not reject the trait's trigger. A genome still has a whitelist *or* a blacklist, never both.

**D-008 · 2026-12-30 · Accepted — Frequency modifiers multiply scaling by `1 + weight × ρ`.**
The doc says they "count towards scaling" without a formula. Using a weight avoids base-valued frequency modifiers being free.

**D-009 · 2026-12-30 · Accepted — Pre-trigger multiplier = `baseMultiplier ^ rarity`, clamped [0.05, 0.95].**
At base value this is exactly the doc's 0.5 example; rarer pre-triggers discount more, smoothly.

**D-010 · 2026-12-30 · Accepted — Opposite genomes share a conflict group.**
They cannot coexist on a monster; the loser becomes a leftover and merges through the doc's opposite-values rule. Also makes free-genome priority automatic (a free Swift forbids Sluggish).

**D-011 · 2026-12-30 · Accepted — Weapon trigger value is the per-target re-hit cooldown (s).**
Weapons always "trigger on touch"; the re-hit cooldown is the natural frequency knob, so it drives scaling. Base 0.5 s.

**D-012 · 2026-12-30 · Accepted — Bodies deal 1 contact damage to enemies (0.5 s per pair cooldown).**
*Why*: keeps trait-less or summon-only monsters from stalling fights; ball-battle feel. Value in `balance.json` (*placeholder*).

**D-013 · 2026-12-30 · Accepted — `strike` without a context target hits the nearest enemy only within its range (3 m).**
Prevents timer → strike from being a global snipe, while projectile/weapon/contact triggers supply a target.

**D-014 · 2026-12-30 · Accepted — Absolute triggers have no internal cooldown by default.**
This is what makes infinite loops possible, which the doc wants caught by simulations. Proximity has a fixed 1.5 s internal cooldown because "entity comes within X" is a state, not an event.

**D-015 · 2026-12-30 · Accepted — Summon payload capacity defaults to 1; summon traits with empty payload are kept.**
An empty summon is a decoy body — a legitimate, cheap effect. `extra_vessel` raises capacity; each extra slot multiplies the summon interval by `1 + summonPayloadPenalty` (0.5, *placeholder*).

**D-016 · 2026-12-30 · Accepted — Weapon appearance modifiers are "sticky".**
When a trait is copied intact they are always kept; when assembled around a weapon trigger, the appearance from the trigger's original trait is re-attached if still in the pool (doc: "nearly always inherited together with the trigger").

## Fusion

**D-017 · 2026-12-30 · Accepted — Trait slots = `min(8, 3 + depth)`; base species are depth 0 with ≤ 3 traits.** *placeholder*

**D-018 · 2026-12-30 · Accepted — Minimum genome count 40%, default 70%.** *placeholder*

**D-019 · 2026-12-30 · Accepted — Quality table** (6/50%, 12/25%, 24/10%, 40/5%, 64/0%) and **mutation ranges** (Low 0–10 avg 5, Medium 5–20 avg 12, High 15–35 avg 25, Extreme 30–60 avg 45). *placeholder*

**D-020 · 2026-12-30 · Accepted — Duplicate X: trigger/pre-trigger 10%, action & modifiers 20%, physical/passive 35%.** *placeholder*

**D-021 · 2026-12-30 · Accepted — Value variation is applied when genomes enter the gene pool**, before trait assembly and mutation, so leftovers are varied too.

**D-022 · 2026-12-30 · Accepted — Scenario score normalised against a benchmark species (Training Ball) = 100.**
Makes scores comparable across scenarios so "best scenario" is meaningful.

**D-023 · 2026-12-30 · Accepted — Genetic material weight 0.25, top-X = round(0.06 × parent genome count).** Matches doc samples (50 → 3, 100 → 6). *placeholder*

**D-024 · 2026-12-30 · Accepted — Loop exclusion after 3 consecutive looping ticks; cap 40 actions per owner per tick, 4000 events per tick.** *placeholder*

**D-025 · 2026-12-30 · Accepted — Prototype is a sandbox: all fusion parameters unlocked; base species are infinite; "consume parents" is a toggle (default on for chimeras, never for base species).**

**D-026 · 2026-12-30 · Accepted — Free genomes enter via a dev tool** ("grant free genome") since eggs are out of scope. Limit 3 (*placeholder*).

**D-027 · 2026-12-30 · Accepted — Offspring names are syllable blends of parent names.** Renaming is backlog (BL-F09).

## Added during implementation (session 1)

**D-028 · 2026-12-30 · Accepted — Balls steer gently toward the nearest enemy (`sim.steerRate`, 2.0 rad/s).**
Pure elastic billiards in a rectangle settles into periodic paths that never cross: in testing, two monsters went 25 s without touching. A small steer keeps fights happening while movement still reads as "bouncing balls". Dashes are not steered.

**D-029 · 2026-12-30 · Accepted — Loop guard defers overflow instead of dropping it.**
When an owner exceeds `maxActionsPerOwnerPerTick`, the suppressed actions (bounded to the same cap) run at the start of the next tick. A true infinite chain therefore overflows tick after tick and is detected as "still looping after a few ticks" (doc §7), while a legitimate burst simply finishes one tick later. Live fights keep running at a capped rate.

**D-030 · 2026-12-30 · Accepted — Weapons get a random spin direction when attached.**
Two identical spinners turning the same way keep a constant angular offset and never clash.

**D-031 · 2026-12-30 · Accepted — Pacing pass (supersedes the defaults listed in genome-system §6 and the value in D-012).**
Default HP 100 → **60**, body contact damage 1 → **2**, room 40×28 m → **24×16 m**, duel 25 s → **30 s**. Evidence (Lab species report): before, 0% of scenario fights finished before the time limit; after, 60–90% do, lasting 17–28 s on average. *placeholder*

**D-032 · 2026-12-30 · Accepted — Burn damage ticks every 0.5 s (not every frame).**
Per-frame damage events would fire "on damaged" triggers 60 times a second.

**D-033 · 2026-12-30 · Accepted — Evaluation uses common random numbers.**
Within one fusion, every offspring (and the benchmark) faces the same rosters and world seeds per scenario/run, so score differences come from the monsters, not from luck.

**D-034 · 2026-12-30 · Accepted — Scenarios are content (`content/scenarios.json`).**
Same loader/validator path as genomes; adding a situation needs no code.

**D-035 · 2026-12-30 · Accepted — Views get snapshots, not entities.**
The arena presenter builds `EntityVm` snapshots each frame and owns an `ArenaEffects` observer (the `ISimulationObserver` implementation) that turns model events into transient visuals. Headless runs pass no observer.

**D-036 · 2026-12-30 · Accepted — Trigger directions.**
Proximity: direction points *away* from the approaching enemy (blink/dash flee). On damaged: direction points away from the attacker, which makes the Minotaur's "charge until wall → pebble rain" chain work as the doc describes.

**D-037 · 2026-12-30 · Accepted — Automation hook: `--screenshot-tour <dir>`.**
A scripted walkthrough injects intents into the real presenters and saves PNGs, so UI changes can be verified without a human. It uses its own save file.

**D-038 · 2026-12-30 · Accepted — Classic `.sln` (not `.slnx`)** so the .NET 8 SDK can open the solution.

## Added after the independent code review (session 1)

**D-039 · 2026-12-30 · Accepted — Forced genomes are protected.** A genome forced in by a degree of control is immune to mutation and wins its conflict group. Forced genomes that find no compatible place are reported in the fusion log (`control:` lines) instead of silently vanishing.

**D-040 · 2026-12-30 · Accepted — Entity budget.** `sim.maxEntities` (400) caps spawns; summons are also capped per owner (`sim.maxSummonsPerOwner`, 12). Without this, nested summon chains grew to thousands of entities in 10 s.

**D-041 · 2026-12-30 · Accepted — Review fixes to rules.** Summon payload penalty now also applies at runtime (interval × factor; chance ÷ factor), matching its cost discount. Mutation cap uses stochastic rounding (Low was ~1% instead of 5% on small offspring). Shields credit only the shield actually added; the Support category counts ally healing only. The global event hard stop flags event producers, not victims. Free genomes stack past the definition max. "On kill" ignores ally kills.

## Balance profiles (FB-14)

**D-042 · 2026-12-30 · Accepted — Profiles are path overrides on top of `balance.json`.** A profile stores only the values that differ (`sim.defaultHp = 50`), so a change to the base file flows into every profile that doesn't override it. Overrides are applied by patching a JSON tree of the base config and deserializing it, so every numeric value (including nested tables like quality and mutation) is editable without per-field code.

**D-043 · 2026-12-30 · Accepted — Profiles are saved by the app to `profiles/` at the repo root** (found by walking up to `Chimera.sln`; falls back to the user data folder). Designers never edit these files by hand; they are versioned like content. Run data goes to `data/runs/` (git-ignored).

**D-044 · 2026-12-30 · Superseded by D-048 — DuckDB.NET as the only analytics dependency.** It writes Parquet (`COPY ... TO ... (FORMAT PARQUET)`) and queries Parquet with SQL, so one library covers storage and the digest. It keeps the path open to a free-form data explorer (FB-14 graphs) without a separate database. It lives in a new `Chimera.Analytics` project so `Chimera.Core` stays dependency-free.

**D-045 · 2026-12-30 · Accepted — Batch = species fights + random fusions, with common random numbers.** Per-fight rows come from every non-dev species in every scenario; scores are normalised in SQL against the benchmark species in the same run. Runs with the same seed meet identical rosters, so comparing two profiles isolates the effect of the profile.

**D-046 · 2026-12-30 · Accepted (homing part superseded by D-054) — Global modifiers section (FB-17).** `balance.json` gains `modifiers`: action range, action area, trigger range (proximity + projectile flight), projectile speed, homing (× `sim.steerRate`), aimed-weapon turn rate, aimed-projectile spread, contact knockback, projectile knockback, weapon knockback (modifier + clash pushes), ability knockback (shockwave). Multipliers default to 1 and additive values to 0, so the default behavior is unchanged. Each is applied at the one place the value is computed. Contact and projectile knockback are new behavior (previously only elastic bounces and weapon/ability knockback existed). Per-monster versions as genomes (FB-04, FB-15) are still open; these globals are meant to become those genomes' defaults or scale them.

## Balance tooling: implementation

**D-047 · 2026-12-30 · Accepted — `Chimera.Analytics` becomes `Chimera.Balance`, and all balance tooling leaves Core.**
Profiles, overrides and the workspace folders moved with it. Dependencies go one way: App and Lab use Balance, Balance uses Core.
*Exception:* the `[Tune]` attribute stays in Core, because Core's own classes carry it. It is plain metadata that Core never reads.
*Rejected:* a third project for the attribute alone.

**D-048 · 2026-12-30 · Accepted — Parquet.Net replaces DuckDB.** Supersedes D-044.
*Why:* one small managed library covers a few hundred rows per run, and it opens the files DuckDB wrote. Digests are LINQ over the loaded rows.
*Cost:* no SQL inside the app. The files are standard Parquet, so outside tools can still query them.
Lab writes the same tables; its CSV output is gone.

**D-049 · 2026-12-30 · Accepted — `[Tune]` is the only registration.**
It replaces `[Description]` and the list of locked paths. `TuneCatalog` finds the attributes by reflection.
*Rejected:* a separate metadata file, which would drift from the code.

**D-050 · 2026-12-30 · Accepted — Balance values in `.cs` files live in `[TuneGroup]` classes.**
The class sits beside the code that uses it and keeps the default. Each `ContentDatabase` carries its own instances, so runs on different profiles cannot affect each other.
*Rejected:* mutable statics (shared between runs), and rewriting source files from the app (needs a rebuild and can break the code).
Changes constitution P4.

**D-051 · 2026-12-30 · Accepted — Overrides are applied before content is built.** Extends D-042 to all content.
Order: JSON, raw data, overrides, build, validate. This makes genomes, species and scenarios tunable and validates every profile like the real content.
Every activation or batch builds a new set of objects. Defaults are never modified, and nothing is written back to `content/` or source files.

**D-052 · 2026-12-30 · Accepted — Content stays JSON.** Parquet.Net is the one library for run data. FB-01 stays open.

**D-057 · 2026-12-30 · Accepted — UI text may use every glyph the app's font loads.**
The app uses a system font, not raylib's built-in one, so the old "ASCII only" rule was wrong. `Ui.Glyphs` lists the characters: Latin-1, arrows, dashes and a few math signs.
If no system font is found, `Ui` replaces arrows and dashes with ASCII.

## Balance tooling: design

**D-053 · 2026-12-30 · Accepted — Every tunable value has a hard range and a normal range.**
Inside the normal range: accepted. Outside it but inside the hard range: accepted and marked unusual. Outside the hard range: refused, with the reason. Values are never clamped silently.
Problems between values, such as a monster larger than the arena, block activating and running the profile. The game keeps the last version that worked.

**D-054 · 2026-12-30 · Accepted — Homing mult is removed.** Supersedes part of D-046.
It only multiplied Homing strength (`sim.steerRate`), so it was one setting shown twice. Old profiles that use it get it multiplied into Homing strength when they load.

**D-055 · 2026-12-30 · Accepted — 60 to 90% of fights should finish in time.** *Placeholder.*
The code said 60-95%, its own text 60-90%. All report targets are now tunable values in one place (category "Report").

**D-056 · 2026-12-30 · Accepted — Every difference in a report says whether it is likely real.**
Closes BL-F26. *Likely* needs 2 standard errors in the tables. The key figures and "Biggest changes" need 3, because many numbers are compared at once.
*Measured:* 91 pairs of Default runs with different seeds. At 2 standard errors, 17 pairs showed a "likely" key figure; at 3, one did. "Biggest changes" listed something in 0 pairs with 2 fights per scenario, 2 pairs with 3, and 1 pair with 5.
