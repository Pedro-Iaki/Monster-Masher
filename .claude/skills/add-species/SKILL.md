---
name: add-species
description: Add a handmade base monster (species) to content/species.json for the Chimera prototype.
---

# Add a base monster

1. Species are in `content/species.json`. Each has `id`, `name`, `color` (hex), optional `role`
   (`benchmark` | `dev`), `physicals`, `passives`, and an ordered `traits` list.
2. Genome references are `{ "id": "<genome id>", "value": <number> }`; omit `value` to use the
   definition's base value.
3. A trait is `{ "preTriggers": [...], "trigger": {...}, "action": {...}, "modifiers": [...] }`.
   Traits after a summon trait fill its payload (capacity 1 + `extra_vessel`), exactly like fusion.
4. Design guidance: base species are depth 0 → at most 3 slot-using traits (`balance.json` slots).
   Make traits *chain* (one action feeds another trait's trigger), per the design doc.
5. `dotnet test` validates compatibility lists and completeness. Then run the Lab for the species
   (`balance-lab` skill) and watch it in the arena to sanity check power level (~100 score in duel
   vs the Training Ball baseline is "average").
6. Add the species to the table in `.spec/design/content.md`.
