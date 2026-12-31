# Constitution

Engineering principles for the Chimera prototype. They exist because the prototype is meant to grow
into the real game, so shortcuts that would need to be torn out later are not acceptable even now.

## P1. The core is headless

`Chimera.Core` has **no dependency on raylib** or any rendering/input library. Fusion, costing and
combat simulation must run in tests, the Lab CLI and background threads without a window.

## P2. Determinism

Every random decision flows through an explicitly seeded `Rng`. The same seed, content and
parameters must produce the same fusion results and the same fight, tick for tick. No
`System.Random.Shared`, no `DateTime.Now` in rules code, no iteration over unordered hash sets
where order affects outcomes.

## P3. Content is data, behaviour is code

Genomes, base monsters and balance constants live in JSON under `content/`. Behaviour lives in C#
classes that are bound to content through a behaviour key. Adding a new genome that reuses an
existing behaviour must not require a code change.

## P4. Balance numbers are declared once

Every balance number is declared once and marked `[Tune]`, in content JSON or in a tuning class
beside the code that uses it. Rules never contain unmarked balance numbers.
(Changed 2026-12-30, D-050. Before that, all of them had to be in `content/balance.json`.)

## P5. Model / Controller / Presenter / View separation

- **Model** (`Chimera.Core`): domain state and rules. Knows nothing about screens.
- **Controllers** (`Chimera.App/Controllers`): application use cases. They own and mutate model state
  (run a fusion job, step a live fight, save the collection).
- **Presenters** (`Chimera.App/Presenters`): translate model state into view models and translate view
  intents into controller calls. No drawing.
- **Views** (`Chimera.App/Views`): draw a view model with raylib and report user intents. No rules.

## P6. Composition by default, inheritance for true families

Entities are composed (body, health, placement, traits, statuses). Inheritance is used for closed
behaviour families that share a lifecycle: triggers, pre-triggers, actions, bounce behaviours,
screens. See `design/architecture.md` for the map.

## P7. Safety over speed in simulations

A simulation must never hang the process. Every loop that can be driven by content (event
processing, trait chains) has a hard cap, and breaching it is reported, not thrown.

## P8. Rules are tested

Every formula quoted in the design doc (cost tables, duplicate examples, pre-trigger sequencing)
has a unit test that reproduces the doc's example numbers.

## P9. Decisions are written down

If a choice is not in the design doc, it goes in `.spec/decisions.md` before or together with the
code that implements it.
