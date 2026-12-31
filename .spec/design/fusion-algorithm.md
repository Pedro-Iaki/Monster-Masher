# Fusion Algorithm

Covers design doc §4 and the fusion parts of §5–§6.

## 1. Request

```csharp
record FusionRequest(MonsterBlueprint ParentA, MonsterBlueprint ParentB,
                     FusionParameters Parameters, int Seed);

record FusionParameters(
    double GenomeCountPct,     // [balance.minGenomeCountPct .. 1.0], default 0.7
    int Quality,               // 1..5, default 3
    IReadOnlyList<ControlPick> Controls,   // include/exclude by (parent, genome uid); count ≤ degrees
    int DegreesOfControl,      // 0..6
    MutationLevel Mutation,    // None, Low, Medium, High, Extreme
    double Integrity,          // 0..1, default 0.6
    int OffspringChoices);     // 1..5, default 3
```

Quality table (`balance.json`):

| Quality | Offspring generated | Top % band |
|---|---|---|
| 1 | 6 | 50 |
| 2 | 12 | 25 |
| 3 | 24 | 10 |
| 4 | 40 | 5 |
| 5 | 64 | 0 |

## 2. Pipeline per offspring

Each offspring `i` uses `Rng(seed, i)`. Stages are `IFusionStage` classes run in this order over an
`OffspringDraft`:

1. **PoolStage** – clone every non-free genome of both parents into a `GenePool`, tagging each with
   parent + uid + original trait index. Apply **value variation** ×U(0.85, 1.15) (clamped to
   definition min/max and chance ≤ 100). Remove excluded genomes (degrees of control). Remove genomes
   incompatible with any free genome of the future offspring (see stage 8, resolved first).
2. **TraitStage** – `slots = min(maxSlots, baseSlots + depth × slotsPerDepth)` where
   `depth = max(parent depths) + 1`.
   Trait target `T = min(slots, round(pct × parentTraitCount))`; at 100% `T = slots`.
   Trait *seeds* are the parents' traits interleaved by relative position (A0, B0, A1, B1…).
   Forced traits (containing a forced trigger/action) go first. For each trait to build:
   - With probability `integrity`: take the next seed trait intact if all its parts are still in
     the pool. Each modifier survives with probability `0.5 + 0.5 × integrity`; each pre-trigger with
     the same probability.
   - Otherwise **assemble**: draw an action from the pool, then a compatible trigger from the pool
     (retry other actions; stop if no valid pair exists). Add 0–2 compatible modifiers and, with
     probability `preTriggerChance`, one compatible pre-trigger.
   - **Summons**: when a trait's action is a summon, the next `capacity` traits built are placed in
     its payload. Summon traits do not count toward `T`/slots; payload traits do.
3. **FillStage** – genome budget `N = ceil(pct × parentGenomeCount)`. While the offspring has fewer
   than `N` genomes and candidates remain, draw a random remaining physical/passive/modifier/
   pre-trigger and add it where compatible (modifiers/pre-triggers attach to a random compatible
   trait). Forced genomes are added first regardless of budget.
4. **ConflictStage** – for each conflict group with > 1 member on the monster or within a trait,
   keep one at random; the others return to the pool as leftovers.
5. **MutationStage** – see §4.
6. **LeftoverStage** – see §3.
7. **ValidationStage** – assert invariants; an invalid draft is discarded and counted.
8. **FreeGenomeStage** – union of parents' free genomes (computed before stage 1 so stage 1 can
   filter): same id → values summed; incompatible pair → one mutates into a random compatible
   free-eligible genome; over `freeGenomeLimit` → erase random extras.
9. **InheritanceStage** – depth, lifespan (min), wins (max), shares, lineage, species shares, name.

## 3. Leftovers and duplicates

A leftover is any pool genome not placed on the offspring. For each leftover (in random order):

- Drawback → discard.
- Find offspring genomes with the same id, or with id = leftover's `opposite`, excluding free
  genomes. None → discard. Several → pick one at random.
- Same id: `result = best + X × lowest` (in "better" space; timers in activation space).
- Opposite: convert both to signed values (drawback negative), `avg = (a + b) / 2`,
  `result = avg + X × max(|a|, |b|)`; if the result's sign flips, the kept genome swaps to the
  counterpart definition. Doc check: −30 and +50 → 10 + 5 = +15. ✔
- X by slot (`balance.duplicateX`): Trigger/PreTrigger 0.10 (weak), Action/Modifiers 0.20
  (moderate), Physical/Passive 0.35 (strong).

## 4. Mutation

`balance.mutation[level] = { min, avg, max }` as shares of the offspring's non-free genomes.

| Level | min | avg | max |
|---|---|---|---|
| None | 0 | 0 | 0 |
| Low | 0.00 | 0.05 | 0.10 |
| Medium | 0.05 | 0.12 | 0.20 |
| High | 0.15 | 0.25 | 0.35 |
| Extreme | 0.30 | 0.45 | 0.60 |

1. Shuffle genomes. Mutate `ceil(min × n)` guaranteed.
2. For the rest roll `p = (avg − min) / (1 − min)`; stop when `max × n` is reached.
3. A mutation replaces the genome with another definition of the same slot and `family`, compatible
   in its context (trait partners, monster-level, free genomes). Value keeps its ratio to base:
   `newValue = newBase × (oldValue / oldBase)` (for Seconds the ratio is inverted accordingly).
4. If no candidate exists, the value is re-rolled ×U(0.7, 1.3) instead (counts as mutated).

## 5. Evaluation

For each valid offspring (parallel):

1. For every scenario in the scenario set, for `runsPerScenario` seeds: build a world, run headless
   for the scenario duration, collect the offspring's `CombatStats`.
2. `perf = damageDealt + healingDone×healWeight + shieldGiven×shieldWeight + kills×killWeight +
   survivalWeight × aliveFraction + winBonus × teamWon`.
3. Scenario score = `100 × mean(perf) / baselinePerf(scenario)` where the baseline is the same scenario
   run with the benchmark species in the offspring's place (cached per fusion).
4. **Fight score** = best scenario score. **Category** = derived from best scenario and stat profile.
5. Any run where the offspring's owner was flagged looping for `loopTicksToExclude` consecutive
   ticks → offspring **excluded** (reason recorded).

## 6. Genetic material score

```
X = max(1, round(parentGenomeCount × materialTopXPerGenome))     // 0.06: 50 -> 3, 100 -> 6
raw = topTraitCost + mean(top X genome costs outside traits)
material = 100 × raw / referenceMaterial                        // reference from base library average
final = fightScore + materialWeight × material                   // materialWeight 0.25
```

## 7. Drawing alternatives

Sort valid offspring by final score. Band size `b = max(choices, ceil(topPct × count))`
(`topPct = 0` → band of exactly `choices`, i.e. always the top ones). Draw `choices` distinct
offspring uniformly from the band.

## 8. Inheritance (doc §6)

| Field | Rule |
|---|---|
| FusionDepth | max(parent depths) + 1 |
| LifespanRemaining | min of parents |
| Wins | max of parents |
| ParentShares | proportional to wins; both 0 → 50/50; a parent with `UsedInRun = false` while the other is used → the used one holds 100% |
| SpeciesShares | Σ parent share × parent species shares (for future eggs) |
| Lineage | union of parent lineage ids (+ parents' ids) |
| Name | syllable blend of parent names, unique suffix if needed |
