# Genome System

Covers design doc §3 (genomes), §5 (cost) and §7 (compatibility).

## 1. Slots

`GenomeSlot` = `Physical | Passive | PreTrigger | Trigger | Action | TriggerModifier | ActionModifier`.

- Physical and passive genomes live on the monster (or on a summon template).
- Pre-triggers, triggers, actions and modifiers only exist inside a `Trait`.

## 2. Definition (content)

```jsonc
{
  "id": "timer",                 // unique
  "name": "Every X seconds",
  "slot": "Trigger",
  "scale": "Seconds",            // Amount | Percent | Seconds | Intensity | None
  "baseValue": 10, "min": 0.25, "max": 120,
  "baseCost": 6,
  "drawback": false,             // true => cost is negative
  "harmful": false,              // actions only: trait drops the trigger base cost
  "behavior": "timer",           // runtime class key (triggers, pre-triggers, actions, bounce)
  "effect": null,                // generic numeric effect key (physicals, passives, modifiers)
  "tags": ["cooldown"],
  "family": "periodic",          // mutation neighbourhood
  "conflictGroup": null,         // at most one per monster/trait
  "opposite": null,              // id of the positive/negative counterpart
  "freeEligible": false,
  "frequencyModifier": false,    // modifiers only: contributes to trigger scaling, not additive cost
  "whitelist": [], "blacklist": [] // mutually exclusive, see §5
}
```

`Percent` values whose definition has tag `chance` are clamped to `[0, 100]`.

## 3. Values

| Scale | "Better" means | Cost ratio `ρ` |
|---|---|---|
| Amount, Percent, Intensity | higher | `value / baseValue` |
| Seconds | lower | `baseValue / value` |
| None | n/a | `1` |

Instance value variation (85–115%) and duplicate merging work on this "better" direction. Timers are
merged in **activation space** (`60 / seconds` per minute) so that "every 3 s + every 5 s" gives
`20 + 10% × 12 = 21.2 / min ≈ 2.83 s`, as in the doc.

## 4. Cost

All constants come from `balance.json`; the formulas are fixed.

### Genome cost (outside traits)

```
cost(g) = sign(g) × baseCost × ρ(g)         sign = -1 for drawbacks, else +1
cost(g) = 0                                 if g is free, a default, or baseCost = 0 (e.g. weapon appearance)
```

Doc check: timer base cost 6 at 10 s → 100 s: 0.6, 10 s: 6, 1 s: 60. ✔

### Trigger scaling

```
scaling(trait) = ρ(trigger) × Π (1 + m.baseCost × ρ(m)) over frequency modifiers m
                 × summonCooldownFactor
```

Frequency modifiers (`rapid`, `weapon_spin`, `proj_multishot`) use their `baseCost` as a *frequency
weight* instead of an additive cost, so `rapid` (weight 0.33 at 25%) makes the whole trait ~1.33×
as expensive, matching the ~1.33× activations it buys (decision D-008).

- Time-based triggers (`timer`, `projectile`, summon cooldowns): ρ = base/value (activations).
- Absolute triggers (`on_contact`, `on_wall_hit`, `on_damaged`, social...): ρ = chance / baseChance.
- Proximity: ρ = range / baseRange.
- Weapon: ρ = baseRehit / rehit (re-hit cooldown per target).
- Summon actions: the trait's effective interval is multiplied by
  `1 + summonPayloadPenalty × (capacity − 1)`, which lowers scaling accordingly.

### Pre-trigger multiplier

```
rarity(p) = 1 / ρ(p)                          (longer timer or lower chance => rarer)
mult(p)   = clamp(p.baseMultiplier ^ rarity, 0.05, 0.95)
```

`baseMultiplier` is the pre-trigger's `baseCost` field (e.g. 0.5). At base value the doc example
holds: 110 → 55 → 27.5. ✔

### Trait cost

```
additive = action.cost + Σ cost(non-frequency modifiers)
if action.harmful:  trait = additive × scaling × Π mult(pre)
else:               trait = (trigger.baseCost + additive) × scaling × Π mult(pre)
```

Doc check (trigger base 6): 5-point action → 1.1 / 11 / 110; 200-point → 20.6 / 206 / 2060. ✔
Harmful check: −5 action at base → −5; at 10× → −50. ✔

### Chimeric level

```
chimeric = Σ cost(physical, passive, non-free) + Σ cost(trait) over all traits incl. summon payloads
```

## 5. Compatibility lists

Each entry is `"<scope>/<kind>:<value>"` or `"<kind>:<value>"` (scope = any).

- scope: `physical`, `passive`, `pretrigger`, `trigger`, `action`, `modifier`, `any`
- kind: `id`, `tag`, `family`

Semantics for a genome **A** with a list, evaluated against a partner **B**:

- Entries whose scope does not include B's slot are ignored.
- **Whitelist**: if any entry applies to B's slot, B must match at least one of them.
- **Blacklist**: B must match none of the applicable entries.
- A genome never has both lists (validator error).
- `Compatible(A, B) = Allows(A, B) && Allows(B, A)`.

Where checks run:

| Context | Pairs checked |
|---|---|
| Inside a trait | every pair among pre-triggers, trigger, action, modifiers |
| Monster level | physical/passive vs physical/passive |
| Free genomes | free vs every genome on the monster, including trait parts (priority, §6 doc) |
| Conflict groups | at most one genome per `conflictGroup` per monster level, and per trait |

Opposite pairs (`speed_up` / `speed_down`) share a conflict group so they never coexist; the one that
loses becomes a leftover and is merged through the opposite rule.

## 6. Defaults

| Property | Default | Genome that changes it |
|---|---|---|
| Speed | 7 m/s | `speed_up`, `speed_down` |
| Radius | 0.9 m | `size_up`, `size_down` |
| Mass | 1 | `heavy` |
| Bounce | Elastic | `bounce_*` (conflict group `bounce`) |
| Rotation | 90°/s | `spin` |
| Max HP | 60 (D-031) | `vitality`, `glass` |
| Body contact damage | 2 per contact, 0.5 s per pair | none (D-012, D-031) |

Units: 1 m = 20 world units. Arena default 24 × 16 m (D-031).
