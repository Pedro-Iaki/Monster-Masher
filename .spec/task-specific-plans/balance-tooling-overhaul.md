# Balance tooling overhaul

- **Date:** 2026-12-30
- **Status:** Implemented 2026-12-30 (T-070…T-089). Kept as the record of findings and reasoning; the current
  rules are in the main spec files. Differences from this plan are in section 11.
- **Follows:** milestone M6 (balance profiles)
- **Feedback covered:** FB-14, FB-17, FB-19, plus the groundwork for FB-18 and FB-20
- **IDs:** copied into the main spec files, which win where the wording differs.

## 1. The request

Verbatim:

> For this project, the last task had some failings, read from the progress.md. I want
> chimera.analytics to be more isolated from the core, being called something like
> chimera.balance. Duckdb is also fully useless, the ideal format is to just use parquet.net as
> our singular data handling library. Finding the correct config should use a new attribute
> TuneAttribute, and we should have a way of changing parameters found not only on config but
> other files be them json or .cs.
>
> The Ux also hjas a lot of improvement to be made, it needs clearer tooltips on everything,
> designer names, thinner and more targetted options, categories for faster finding and such like
> filters, min max slider choosing with this part being customizable per type (so we can make a
> custom slider or something among those lines for each data types), handling ranges as a band and
> finding these types of simplification and UX improvements across the board, being safe and clear
> for edge cases and possible exceptions from incorrect parameters,
>
> the data comparison panel is great but it could also be improved for greater clarity on key
> indexes right of the bat, over-under or delta comparisons either in text or tooltip next to the
> values or direct graphs, things like that

What I take this to mean:

1. Rename `Chimera.Analytics` to `Chimera.Balance` and move all balance tooling into it.
2. Remove DuckDB. Parquet.Net reads and writes all run data.
3. Add a `[Tune]` attribute that both finds parameters and describes them.
4. Make values in `balance.json`, the other content JSON files and `.cs` files tunable.
5. Redesign the profile editor: names, categories, sliders per type, bands, safe input.
6. Redesign the report so the key numbers and their deltas are visible first.

## 2. Findings

### 2.1 Checked by running something

**The solution does not build right now.**
`Chimera.sln` points to `src/Chimera.App`, but the folder is named `src/RENAMED-Chimera.App.txt`.
Built on its own, the app project compiles with 0 warnings, and all 68 tests pass. Only the folder
name is wrong. This has to be fixed first (T-070).

**Parquet.Net can replace DuckDB.**
I tested version 6.1.0 on .NET 8 in a throwaway project.

- It read the schemas of the first two recorded runs, and the fight and run tables of all five,
  straight from the files DuckDB wrote.
- 100,000 small rows took 78 ms to write and 62 ms to read. The recorded batches have 225 fight
  rows each.
- The test program's whole output folder is 1.6 MB. DuckDB's native package takes 420 MB in the
  NuGet cache.

**Saving a profile can destroy another profile.**
File names are lowercased and symbols become `_`. I saved "Low steer" and then "low steer".
Only the second one was left.

**Bad values crash the simulation or silently corrupt results.** One duel each:

| Override | Result |
|---|---|
| `sim.arenaWidthM = 0` | Crash: `'21.6' cannot be greater than -21.6` |
| `sim.defaultRadiusM = 50` | Crash: `'1200' cannot be greater than -720` |
| `sim.defaultHp = 1e39` | Runs, damage is `NaN` |
| `sim.loopTicksToExclude = 0` | Runs, but the fight ends after one tick |
| `fusion.valueVariationMin = 2` (max is 1.15) | Accepted, the validator reports nothing |

The editor's only limit today is "not below 0".

**Most recorded runs cannot be compared fairly.**
Five runs are stored, with four different seeds. The only Default run shares its seed with none of
the others. The tool makes the fair comparison the harder one to set up.

**The same seed removes little of the noise.**

- With 3 runs per fight, the standard error of one species and scenario cell is 11-16% of its value.
- In the one pair of runs that share a seed, the luck in matching fights correlates at only 0.19.
- So a delta needs an error estimate. "Same seed" is not enough to trust it.

### 2.2 Found by reading the code

**Wrong or missing behavior**

- `BatchRunner` collects unknown override paths and then drops the list. The stored run still
  claims the override was applied. `ContentProvider.Problems` is never shown either.
- `fusion.baseLifespan` does nothing in a profile. Species read it while content loads, and
  profiles are applied after that.
- A corrupt profile file is skipped without a message.
- The run list is loaded without error handling, so one unreadable run can break the screen.

**Misleading report**

- "Change" compares each species' best score, even when the best scenario differs between runs.
- Only the seed is checked. Different fight counts, fusion counts or content give no warning.
- The code accepts 60-95% decided fights as healthy. Its own text and the `balance-lab` skill
  say 60-90%.
- Report thresholds are hard-coded in two places (`RunDigest` flags and `ReportView.Heat`).

**Too many rows, not enough guidance**

- The editor lists 98 rows. 32 of them are cells of three small tables, and 6 are the two ends of
  three ranges.
- Labels are built from code names: "Default radius action m", "Projectile speed m".
- "Steer rate" and "Homing mult" are multiplied together in one place only. They are one knob
  shown twice.
- The views contain 37 buttons, and few of the app's controls have a tooltip.

**Numbers a designer cannot reach**

| Value | Where |
|---|---|
| Burn tick interval, 0.5 s | `DamageSystem.cs:13` |
| Volley spread, 0.18 rad | `ProjectileTrigger.cs:48` |
| Pebble fuse, 0.35-0.9 s | `DamageActions.cs:56` |
| Needle base speed, 16 m/s | `DamageActions.cs:72` |
| Ignite 3 s and chill 2 s | `ActionBehavior.cs` |
| Dodge caps, 75% and 90% | `StatBlockBuilder.cs:54`, `DamageSystem.cs:26` |
| Self-heal counts half | `ScenarioRunner.cs:41` |

### 2.3 Still open from the last session

`progress.md` lists these. This is where each one goes:

- **FB-19, content values:** done here (T-077, T-078).
- **BL-F26, noise in the report:** done here (T-085).
- **BL-F24, presenter tests:** started here, for the two screens being redesigned.
- **FB-20, toggles:** the editor and profiles gain on/off values. The weapon toggles themselves are
  gameplay work and stay in the backlog.
- **FB-18, formulas:** the editor gains "pick one of these named options". Free-form formulas are
  not included.

## 3. Requirements

### User stories

- **US-9** I find a parameter by category, plain name or search, and understand it without
  reading code.
- **US-10** I change any tunable value, wherever it is defined, without breaking the simulation.
- **US-11** I open a report and know within seconds what changed, by how much, and whether to
  believe it.

### Functional requirements

- **FR-66** `[Tune]` is the only way a value becomes tunable. It carries the name, help text,
  category, range, unit and editor type.
- **FR-67** Parameters come from `balance.json`, genomes, species, scenarios and `.cs` tuning
  classes. The editor treats them all the same and shows where each one is defined.
- **FR-68** Profiles store numbers, on/off values and named options.
- **FR-69** Each parameter has a hard range (never exceeded) and a normal range (the slider's span).
- **FR-70** The complete content is validated with the overrides applied before a profile is
  activated or a batch starts. Problems are listed by designer name.
- **FR-71** Paired limits are edited as one band, and small tables as one grid.
- **FR-72** The editor filters by category, source, changed, and advanced.
- **FR-73** Every interactive control and every report figure has a tooltip.
- **FR-74** The report opens with key figures: value, baseline, delta, target and confidence.
- **FR-75** Every compared figure shows its delta beside it.
- **FR-76** The report warns when two runs are not comparable, and offers to run a matching baseline.

Changes to existing requirements:

- **FR-61** "stepper or typed value" becomes "an editor suited to the value's type".
- **FR-64** "queried with SQL (DuckDB)" becomes "read and written with Parquet.Net".

### Acceptance criteria

- **AC-9** No project references DuckDB. `Chimera.Core` references no package and no other project.
- **AC-10** The five recorded runs open and give the same digest figures as before the change.
- **AC-11** Every row in the table of bad values (2.1) is refused with a readable message.
- **AC-12** One profile changes a `balance.json` value, a genome, a species trait and a `.cs` value.
  All four affect a batch. Two profiles can run at once without affecting each other.
- **AC-13** All existing profiles load with the same effect as today.
- **AC-14** A test fails if a tunable value has no name, help, category or valid range.
- **AC-15** Comparing two runs of the same profile with different seeds gives no headline change
  in at least 9 of 10 tries.

## 4. Architecture

### 4.1 Projects

```
Chimera.Core      rules, content, [Tune] attribute. No dependencies.
    ^
Chimera.Balance   parameters, profiles, batches, run data, statistics. Core + Parquet.Net.
    ^
Chimera.App, Chimera.Lab
```

Moves from Core to Balance: `BalanceProfile`, `BalanceOverrides`, `ProfileStore`, `Workspace`.

Stays in Core: `BalanceConfig`, because the rules read it, and the attribute, because Core's own
classes carry it. The attribute is plain metadata; Core never looks for it.

Folders in `Chimera.Balance`:

```
Tuning/      finds parameters, checks and applies overrides
Profiles/    profile model and files
Batches/     runs the simulations (the only folder that calls the simulation)
Runs/        run rows and Parquet files
Reports/     statistics, digest, comparison
```

`Runs/` and `Reports/` work on plain rows, so they can be tested without a simulation.

### 4.2 TuneAttribute

```csharp
[Tune("Homing strength", TuneCategory.Movement,
    Help = "How sharply monsters turn toward the nearest enemy. 0 = they only bounce.",
    Min = 0, Max = 20, NormalMax = 6, Unit = "rad/s")]
public float SteerRate { get; init; } = 2.0f;
```

| Field | Purpose |
|---|---|
| Name, Help | Designer name and tooltip text |
| Category | Where it appears in the editor |
| Min, Max | Hard range |
| NormalMin, NormalMax | Slider span. Defaults to the hard range |
| Unit, Step | Display and rounding |
| Editor | Optional hint: slider, band, grid, choice. Default is chosen by type |
| Band, BandPart | Joins two or three values into one band |
| Advanced | Hidden until "Show advanced" is on |
| Locked | Never editable (`sim.dt`) |

It replaces both `[Description]` and the `BalanceOverrides.Locked` list.

The attribute also records its own file and line through compiler caller info, so the tooltip can
say "Defined in DamageSystem.cs:13".

### 4.3 Values in JSON files

`[Tune]` goes on the numeric fields of the content classes. Each loaded item yields parameters:

```
sim.steerRate                                  (unchanged)
genomes.strike.baseValue
genomes.shockwave.params.radius
species.minotaur.traits.on_damaged>charge.action
scenarios.duel.duration
```

- Traits are addressed by trigger and action, not by position. Reordering a species file then
  cannot redirect an override. Exact repeats get a number suffix.
- Numbers inside a genome's `params` are described once per key (`radius`, `duration`, ...).
- Names are generated from content: "Minotaur: Charge distance (on damaged)".

**Overrides are applied before content is built, not after:**

```
JSON files -> raw data -> apply overrides -> build -> validate -> ContentDatabase
```

This makes content overrides possible, reuses `ContentValidator` for every profile, and fixes
`baseLifespan`.

### 4.4 Values in .cs files

A `const` is compiled into the code that uses it, so it cannot change per run. A mutable static
could, but two batches running at once would overwrite each other (constitution P2).

Instead, the numbers sit in a small class beside the code that uses them:

```csharp
[TuneGroup("damage")]
public sealed class DamageTuning
{
    [Tune("Burn tick interval", TuneCategory.Combat, Min = 0.1, Max = 2, Unit = "s",
        Help = "Seconds between burn damage ticks. Shorter = smoother, and more on-damaged triggers.")]
    public float DotInterval { get; init; } = 0.5f;
}

public sealed class DamageSystem(World world)
{
    private readonly DamageTuning _tuning = world.Content.Tuning.Get<DamageTuning>();
}
```

- The default stays in the `.cs` file. No JSON entry is needed.
- Classes are discovered by `[TuneGroup]`. Path: `code.damage.dotInterval`.
- Each `ContentDatabase` carries its own instances, so runs stay isolated.

Only real balance values move. Math constants, epsilons and divide-by-zero guards stay as they are.
The first batch is the list in 2.2.

**How a profile value reaches the code (all sources):**

1. A profile is activated, or a batch starts with one.
2. Every `[Tune]` value starts at its default, from JSON or the `.cs` file.
3. The profile's overrides replace the values they name, and the result is validated.
4. This produces a new set of objects. The defaults are never modified.
5. New fights, fusions and batches use the new set. Those already running keep the set they started with.

Building a new set, instead of changing the existing objects, is what allows a batch on one profile while
the app plays another. It also means that removing an override always restores the default.

**Making a tested value the new default.** Profiles never write to `content/` or source files. The
editor gets "Copy as default change", which copies the file, line, old value and new value.

### 4.5 Profiles

- Old profile files load unchanged, because old paths do not change.
- New entries also store the default at the time of the edit. If the default changes later, the row
  says "default was 2, is now 3".
- Unknown paths are kept and shown as "no longer exists", with a remove button.
- File names get a short hash when two names would collide. Files are written to a temporary file
  and then swapped in.
- Unreadable files are listed in the UI with the reason.

### 4.6 Run data

One folder per run, as today: `run`, `fights`, `offspring`, and a new `overrides` table.

- `run` gains a format version and a content fingerprint, for the comparability check.
- Rows are typed classes with explicit column names, so renaming a property cannot break old files.
- `run.parquet` is written last. A folder without it is an interrupted run and is not listed.
- The digest is computed with LINQ over the loaded rows.
- Lab writes the same tables instead of its own CSV format. `summary.txt` stays.

What is lost: SQL over run files. BL-F27 (data explorer) becomes an in-app chart builder. The files
remain standard Parquet, so outside tools can still open them.

## 5. Profile editor

### 5.1 Layout

```
+------------+-----------------------------------------------------------------+
| Profiles   | Low steer                              3 changes   [Make active] |
|            | Find [________]  [Changed] [Advanced]  Source [All v]            |
| Default    +-------------+---------------------------------------------------+
| Low steer *| Movement  1 | Homing strength   ==o----|-------   1 rad/s   -50%|
| No steer   | Combat      | Base speed        -----o----------   7 m/s        |
|            | Projectiles |                                                   |
|            | Weapons     | Value variation   ---[=====]------   0.85 - 1.15  |
|            | Summons     |                                                   |
|            | Arena       | Mutation     Min    Typical   Max                 |
|            | Fusion    2 |   Low        0%       5%      10%                 |
|            | Scoring     |   Medium     5%      12%      20%                 |
|            | Genomes     |                                                   |
|            | Species     |                                                   |
|            | Safety      |                                                   |
+------------+-------------+---------------------------------------------------+
```

- Categories follow what a designer is thinking about, not which class holds the value. Each one
  shows its number of changes.
- One thin line per parameter. The small mark on the track is the default.
- The delta appears only on changed rows, with a reset button on hover.
- Searching covers all categories, including names, help text and old code names.
- The batch panel becomes a bar along the bottom. That gives the editor its width back.

### 5.2 Fewer rows

| Change | Rows |
|---|---|
| Today | 98 |
| Quality, mutation and duplicate tables become 3 grids | 69 |
| Three min/max pairs become bands | 66 |
| Homing mult merges into Homing strength | 65 |

Loop guards, entity caps and similar limits also move behind "Advanced".

### 5.3 One editor per type

A registry in the app picks the editor from the value's type and the attribute's hint:

| Value | Editor |
|---|---|
| Number | Slider plus typed value |
| Multiplier | Slider centered on x1, equal space for x0.5 and x2 |
| Whole number | Slider that snaps; stepper for short ranges |
| Percent or chance | 0-100% slider. The stored value stays the same |
| Angle | Small dial |
| Min/max pair | Band with two handles |
| Min/typical/max | Band with a middle marker |
| Small table | Grid |
| On/off | Toggle |
| Named options | Segmented buttons or a list |

A new type needs one editor class and one registry line. The attribute only names a kind of editor,
so Core still knows nothing about raylib.

### 5.4 Input rules

- **Inside the normal range:** accepted.
- **Outside it but inside the hard range:** accepted and marked "unusual". Only typing gets there.
- **Outside the hard range:** refused. The old value stays, and the row says "Must be 4-200 m".
- Values are never clamped silently.
- Band handles cannot cross.
- Problems between values (a monster larger than the arena) block activation and batches. A banner
  lists them and jumps to the row.
- Dragging previews the number. Saving and activating happen on release, not on every frame.
- Ctrl+Z undoes edits within the session. Deleting a profile or run asks first.

### 5.5 Tooltips

Same order everywhere, wrapped to a fixed width, shown after a short delay:

```
Homing strength
How sharply monsters turn toward the nearest enemy. 0 = they only bounce.

Now 1 rad/s   Default 2   Normal 0-6   Allowed 0-20
balance.json > sim.steerRate
```

Disabled buttons explain why they are disabled. The Ui kit takes the tooltip as a required argument,
so a control without one does not compile. This covers every screen, not only the two redesigned.

## 6. Run report

### 6.1 Layout

```
Low steer   vs   Default (baseline)                                 [Change...]
! Different seeds: small differences may be luck.        [Run matching baseline]

+ Fights decided --+ Fight length ----+ Strength spread --+ Cost vs power ----+
| 71%              | 19.4 s           | 3.1x              | r 0.44            |
| +12 pts  likely  | -2.1 s  likely   | +0.2x  unclear    | -0.03  unclear    |
| [--|==o==|---]   | was 21.5 s       | was 2.9x          | target above 0.2  |
+------------------+------------------+-------------------+-------------------+

Biggest changes
  Stone Golem, squad     207 -> 353    +146    likely
  Swordling, duel        130 ->  84     -46    likely
```

"This run" and "Baseline" replace the A and B buttons. (Figures above are only examples.)

### 6.2 What changes

- **Species table:** each cell shows the score and its delta: `353 +146`. A switch changes the view
  between score, delta and percent. Deltas always compare the same scenario.
- **Dot chart:** one line per species, a hollow dot for the baseline and a filled one for this run,
  sorted by size of change.
- **Pacing:** the target zone is drawn on the bar, with a mark for the baseline.
- **Fusion charts:** baseline and current bars side by side, with the delta as text.
- **Settings diff:** the overrides that differ between the two runs, by designer name.
- **Tooltips:** both values, delta, percent, number of fights, margin of error, and what the metric
  means.

### 6.3 Colors

- Green and red only where a target exists: moving toward it is green, away from it is red.
- Everything else uses two neutral colors for up and down. A stronger species is not "good".
- The sign is always written out, so color is never the only signal.

### 6.4 Likely or unclear

- Each delta gets a standard error, treating the two runs as independent (see 2.1).
- With 2-3 fights per cell, one cell's spread is unreliable. The spread is pooled over all species
  in the scenario, relative to their score.
- Offspring of the same fusion are related, so the fusion is the unit counted, not the offspring.
- **Likely:** the delta is over 2 standard errors. **Unclear:** anything less, drawn faded.
- The table has about 70 cells, so several would pass 2 standard errors by chance. "Biggest changes"
  therefore requires 3.
- AC-15 tests these limits. If they fail it, the limits change, not the test.

### 6.5 Comparing fairly by default

- The baseline is chosen automatically: the newest Default run with the same seed, batch size and
  content.
- If none exists, one button runs it.
- "Run batch" gets an option to run the baseline too, on by default.
- Targets such as "60-90% decided" become `[Tune]` values in `Chimera.Balance`, defined once.

## 7. Decisions (drafts)

### Implementation

- **D-047 Rename to `Chimera.Balance`; balance tooling leaves Core.** The dependency goes one way.
  *Rejected:* a third project just for the attribute, which would add a project for one small class.
- **D-048 Parquet.Net replaces DuckDB** (supersedes D-044). *Why:* one small managed library covers
  a few hundred rows per run. *Cost:* no SQL.
- **D-049 `[Tune]` is the only registration.** *Rejected:* a separate metadata file, which would
  drift from the code.
- **D-050 `.cs` values live in per-run tuning classes.** *Rejected:* mutable statics (runs affect
  each other) and rewriting source from the app (needs a rebuild and can break the code).
- **D-051 Overrides are applied before content is built.** Extends D-042 to all content.
- **D-052 Content stays JSON.** "Singular data library" is read as run data. FB-01 stays open.

### Design

- **D-053 Hard range and normal range.** Refuse the impossible, mark the unusual, never clamp.
- **D-054 Homing mult is removed.** Old profiles that use it get it multiplied into Homing strength.
  This reverses part of D-046.
- **D-055 The decided-fights target is 60-90%.** Matches the skill and the text already shown.
- **D-056 Deltas carry a confidence label.** Closes BL-F26.

### Constitution change

P4 says every balance number lives in `content/balance.json`. This plan needs it to read:

> Every balance number is declared once and marked `[Tune]`, in content JSON or in a tuning class
> beside the code that uses it. Rules never contain unmarked balance numbers.

## 8. Tasks

Each step leaves the build and tests green. The order matters: safety comes before new UI.

### Step 1: Foundation

- **T-070** Restore the `src/Chimera.App` folder name. Copy the approved drafts into the spec files.
  *Done when* the solution builds with 0 warnings.
- **T-071** Save the current digest of the five recorded runs as test data, while DuckDB still works.
  *Done when* a test compares against it.
- **T-072** Create `Chimera.Balance`, move the code, split its tests into `Chimera.Balance.Tests`.
  *Done when* a test proves Core has no project or package reference.
- **T-073** Replace DuckDB with Parquet.Net, including Lab output. *Done when* AC-9 and AC-10 pass.

### Step 2: Parameters

- **T-074** Add `[Tune]` and parameter discovery; annotate all of `BalanceConfig`.
  *Done when* AC-14 passes. *Needs* T-072.
- **T-075** On/off and option values, ranges, bands, and checks between values.
  *Done when* AC-11 passes. *Needs* T-074.
- **T-076** New profile format, file name fix, safe writes, visible load errors.
  *Done when* AC-13 passes and the lost-profile case has a test. *Needs* T-075.
- **T-077** Apply overrides before building content. *Done when* a `baseLifespan` override reaches
  species. *Needs* T-075.
- **T-078** Genome, species and scenario parameters. *Needs* T-077.
- **T-079** Tuning classes for the `.cs` values in 2.2. *Done when* AC-12 passes and default results
  are identical to before. *Needs* T-077.

### Step 3: Editor

- **T-080** UI kit: tooltip rules, slider, band, grid, dial, choice, confirm dialog, undo.
- **T-081** Editor registry by type. *Needs* T-074, T-080.
- **T-082** New profile screen: categories, filters, thin rows, problem banner. *Needs* T-076, T-081.
- **T-083** Tooltips on every other screen. *Needs* T-080.

### Step 4: Report

- **T-084** Run metadata, comparability check, automatic baseline. *Needs* T-073.
- **T-085** Delta statistics. *Done when* AC-15 passes. *Needs* T-073.
- **T-086** Key figures and biggest changes. *Needs* T-084, T-085.
- **T-087** Cell deltas, dot chart, pacing targets, settings diff. *Needs* T-080, T-086.

### Step 5: Close

- **T-088** Presenter tests for both screens; extend the screenshot tour with an invalid value, a
  band edit, a content override and both comparison states.
- **T-089** Update `CLAUDE.md`, the design docs, and the `add-testable-parameter`, `balance-lab`
  and `verify` skills. `verify` still assumes Linux (`DISPLAY=:1`, `/tmp`).

## 9. Risks

- **Saved chimeras keep old genome definitions.** They link to the catalog loaded at startup. Once
  profiles can change genomes, they must be relinked when the active profile changes. Part of T-078.
- **Refactoring could change fight results.** T-079 compares default-profile fights before and after,
  for fixed seeds.
- **Many parameters.** Content adds 75 genomes and 84 species values. Genomes and Species are
  browsed one item at a time, never as one long list.
- **Ranges are guesses at first.** They must at least accept every saved profile; "Fast no steer"
  already uses speed 21 and projectile speed 54.
- **ASCII only.** Handles, marks and arrows are drawn as shapes, not typed.

**Not included:** editing or creating content in the app (FB-02), the weapon toggles (FB-20),
free-form formulas (FB-18), the data explorer (BL-F27).

## 10. Questions and answers

Answered by the user on 2026-12-30.

1. **Should the app write tested values back into the `.json` and `.cs` files?** No. Every `[Tune]` value
   gets its value at runtime from the chosen profile's overrides (steps in 4.4). Files keep the defaults.
2. **Can Homing mult go?** Yes, merged into Homing strength.
3. **Can Lab stop writing CSV?** Yes, Parquet only.
4. **Is the change to constitution P4 fine?** Yes.

## 11. What turned out different

- **Text is not ASCII only** (section 9 said so). The app's font has arrows, dashes and signs, so labels use them (D-057).
- **Key figures also need 3 standard errors** to be called likely (section 6.4 said 2). At 2, 17 of 91 pairs of
  equal runs showed a likely change; at 3, one did.
- **598 parameters** in total, because genomes and species have more numbers per item than estimated.
- **`Report` and `Scenarios` are categories** too. The report targets are edited like every other value.
- **The self-heal share** went into `balance.json` with the other scoring weights, not into a tuning class.
