---
name: add-genome
description: Add a new genome (physical, passive, pre-trigger, trigger, action or modifier) to the Chimera prototype content, with behaviour code only if no existing behaviour/effect fits.
---

# Add a genome

1. Read `.spec/design/genome-system.md` (fields, scales, cost) and `.spec/design/content.md`.
2. Pick the slot and check whether an existing `behavior` (triggers, pre-triggers, actions, bounce)
   or `effect` (physicals, passives, modifiers) already does what you need:
   `grep -n '"behavior"\|"effect"' content/genomes.json | sort -u -k2`.
   - Behaviour keys are registered in `src/Chimera.Core/Simulation/Behaviors/BehaviorRegistry.cs`.
   - Effect keys are handled in `src/Chimera.Core/Simulation/Behaviors/EffectKeys.cs` (constants) and applied by
     `StatBlockBuilder` (physical/passive) or `TraitParamsBuilder` (modifiers).
3. Add the JSON entry to `content/genomes.json`. Required: `id`, `name`, `slot`, `scale`, `baseValue`,
   `baseCost`, `family`. Consider `tags`, `conflictGroup`, `opposite` (and mirror it on the other
   genome), `whitelist` **or** `blacklist` with scoped entries (`action/tag:dash`), `drawback`,
   `harmful`, `freeEligible`, `frequencyModifier`, `params`.
4. If new code is required: subclass `TriggerBehavior` / `PreTriggerBehavior` / `ActionBehavior` /
   `BounceBehavior`, register the key, and add a smoke test in `tests/Chimera.Core.Tests`.
5. Run `dotnet test` — `ContentTests` validates every genome (lists, opposites, ranges).
6. Update `.spec/design/content.md` and, if a rule was invented, add a `D-xxx` to `.spec/decisions.md`.
