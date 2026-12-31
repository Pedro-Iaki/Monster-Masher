# Architecture

## 1. Layers

| Layer | Project / folder | Depends on | Responsibility |
|---|---|---|---|
| Model | `Chimera.Core` | BCL only | Content, genomes, traits, cost, fusion, simulation, persistence |
| Controller | `Chimera.App/Controllers` | Model | Use cases and long-lived app state (current collection, running fusion job, live world) |
| Presenter | `Chimera.App/Presenters` | Controller, Model (read) | Build view models, map intents to controller calls, navigation requests |
| View | `Chimera.App/Views` | Raylib, UI kit, view models | Draw and report intents |
| Framework | `Chimera.App/Framework` | Raylib | App loop, screen router, UI widgets, theme, camera |
| Balance tooling | `Chimera.Balance` | Model, Parquet.Net | Tunable parameters, profiles, batches, run data, reports (D-047) |

Rules:
- Views never call controllers or mutate the model. They return an intent list for the frame.
- Presenters never call raylib.
- Controllers never reference presenters or views; they expose state and commands.
- The Core references no package and no other project. A test checks this.
- App and Lab use `Chimera.Balance`; it knows nothing about either.

### Screen pattern

Every screen is a `Screen<TPresenter, TView>` composed of a presenter and a view:

```csharp
// per frame
var vm = presenter.BuildViewModel();     // model -> view model
var intents = view.Draw(vm, ui);          // draw, collect intents (clicks, drags...)
presenter.Handle(intents);                // intents -> controller calls / navigation
```

Intents are small records (`SelectParent(Slot, MonsterRef)`, `SetMutation(MutationLevel)`...), which
keeps presenters testable without a window.

## 2. Composition vs inheritance map

| Concept | Technique | Reason |
|---|---|---|
| `Entity` (monster, weapon, projectile, summon) | **Composition**: `Body`, `Health?`, `IPlacement`, `StatBlock`, `StatusSet`, `List<TraitRuntime>`, owner link | The design doc asks for "one system for bodies"; kinds differ by parts, not by type |
| Placement (free, attached, launched, stationary) | **Strategy interface** `IPlacement` with small classes | Swappable per entity, no shared state |
| Triggers | **Inheritance**: `TriggerBehavior` → `TimerTrigger`, `EventChanceTrigger`, `ProximityTrigger`, `WeaponTrigger`, `ProjectileTrigger` | Closed family with shared lifecycle (attach, tick, event, fire) |
| Pre-triggers | **Inheritance**: `PreTriggerBehavior` → `TimerPreTrigger`, `EventPreTrigger` | Separate genome type per the doc, same lifecycle |
| Actions | **Inheritance**: `ActionBehavior` → `StrikeAction`, `DashAction`, `AuraStatusAction`, `SummonAction`... | Shared execute contract, shared helpers (target resolution) in the base |
| Modifiers | **Composition / data**: modifiers write into `TriggerParams` / `ActionParams` bags | Modifiers rarely need code; they tune numbers and flags |
| Bounce types | **Inheritance**: `BounceBehavior` → `ElasticBounce`, `ErraticBounce`, `SeekingBounce`, `SpringyBounce` | Small closed family |
| Trait runtime | **Composition** of pre-triggers + trigger + action + param bags | Mirrors the genome structure |
| Fusion pipeline | **Composition** of `IFusionStage` steps over a shared `OffspringDraft` | Order matters and each step is testable |
| Screens | **Inheritance** of `ScreenBase` + **composition** of presenter and view | Lifecycle shared, content composed |

## 3. Behaviour binding

Content JSON names a behaviour key (`"behavior": "aura_status"`). `BehaviorRegistry` maps keys to
factories that build runtime behaviour objects from a genome instance. Genomes that only tune
numbers (most modifiers, physicals, passives) bind to generic handlers through an `effect` key
(e.g. `"effect": "radius_pct"`) instead of a class.

## 4. Threading

- The App runs a single UI thread.
- `FusionController` runs `FusionEngine.Fuse` on a `Task`; progress is reported through a
  thread-safe snapshot (`FusionProgress`). Evaluation inside uses `Parallel.For` over offspring.
- Content (`ContentDatabase`) is immutable after load and shared freely.
- Each `World` is single-threaded and owned by exactly one runner.

## 5. Identity

- `MonsterBlueprint.Id` is a `Guid` (persisted).
- Runtime `Entity.Id` is an `int` unique within a world.
- Genome instances get an `int` `Uid` unique within a blueprint draft, used by degrees of control and
  leftover bookkeeping.

## 6. Error handling

- Content errors → `ContentException` with every problem listed, thrown at load.
- Rule violations found in generated offspring → the offspring is discarded and counted
  (`FusionReport.DiscardedInvalid`), never thrown to the UI.
- Simulation loop → flagged on the owner's stats, never thrown.

## 7. Balance tooling

`Chimera.Balance` has one folder per job:

| Folder | Job |
|---|---|
| `Tuning/` | Finds `[Tune]` values, checks and applies overrides |
| `Profiles/` | Profile model and files |
| `Batches/` | Runs the simulations. The only folder that does |
| `Runs/` | Row types and Parquet files |
| `Reports/` | Statistics, digest of a run, comparison of two runs |

### From a `[Tune]` value to a fight

1. `TuneCatalog` lists every `[Tune]` value once at startup, with its default, range and source.
2. A profile stores only the values that differ, by path.
3. `TuneOverrides.Apply` copies the raw content, puts the overrides in, builds and validates it.
4. The result is a new `ContentDatabase`. Defaults are never modified.
5. New fights, fusions and batches use it. Those already running keep the one they started with.

A profile with a blocking problem produces no content; the app then keeps the last one that worked.

### Paths

| Source | Example |
|---|---|
| `balance.json` | `sim.steerRate` |
| Genomes | `genomes.strike.baseValue`, `genomes.shockwave.params.radius` |
| Species | `species.minotaur.traits.on_damaged>charge.action` |
| Scenarios | `scenarios.duel.duration` |
| `.cs` tuning class | `code.damage.burnTickS` |

Traits are addressed by trigger and action, so reordering a species file does not redirect an override.

### Run data

One folder per run in `data/runs/`: `run`, `fights`, `offspring` and `overrides`, all `.parquet`.
`run.parquet` is written last, so a folder without it is an interrupted run and is not listed.
A fingerprint of the default content is stored with each run. Runs with different fingerprints are not compared silently.
