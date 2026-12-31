# Combat Simulation

Covers design doc §2 (combat), §3 (trait semantics) and §7 (bodies, trigger context, loops).

## 1. World

- Fixed step `dt = 1/60 s`. Headless and live fights use the exact same code path.
- Rectangular room (`24 × 16 m` default, D-031; 1 m = 20 u). Walls are the room bounds.
- `World.Step()` order:
  1. Placement update (attached weapons follow owners, projectiles age, summons age).
  2. Movement integration + speed relaxation toward each entity's target speed.
  3. Wall collisions (bounce behaviour) → `WallHit` events.
  4. Pair collisions (circle/circle, segment/circle, segment/segment) → `Contact`, `AllyCollision`,
     `WeaponTouch`, `WeaponClash`, `ProjectileImpact`, `ProjectilePass` events.
  5. Trait ticks (timers, proximity, projectile cooldowns) → may fire actions.
  6. **Event processing loop** (see §5) — actions may enqueue more events in the same tick.
  7. Status effects (burn, regen, decay, slow, haste, shield expiry).
  8. Death/cleanup → `Killed` events (processed next tick), summons/projectiles expire.
  9. Win check.

## 2. Entities (composition)

```
Entity
 ├─ Id, Kind (Monster | Weapon | Projectile | Summon | Hazard), Team
 ├─ Owner (Entity?)  → RootOwner = owning monster (stats attribution)
 ├─ Body       position, velocity, radius | segment (length, thickness), mass, angle, spin
 ├─ IPlacement FreePlacement | AttachedPlacement | LaunchedPlacement | StationaryPlacement
 ├─ Health?    hp, maxHp, shield
 ├─ StatBlock  speed, armor, regen, lifesteal, thorns, dodge, damageTakenMult, decay…
 ├─ StatusSet  burn, slow, haste, dodge buff, dash state, stun
 ├─ Traits     List<TraitRuntime>
 ├─ Tangible, Durability, RespawnTimer (weapons)
 └─ Bounce     BounceBehavior
```

Ball-battle movement: every free entity has a *target speed*. Collisions and knockback change
velocity, then speed relaxes back to target at `speedRelaxRate` per second. Dashes raise the target
speed temporarily. Non-dashing balls turn toward the nearest enemy at `steerRate` (D-028).

## 3. Trigger context

```csharp
sealed class TriggerContext {
  Entity Owner;           // always set
  Entity Actor;           // default: trait holder
  Entity? Source;         // default: Actor
  Vector2? Position;      // default: Actor position
  Vector2? Direction;     // default: Actor movement direction
  Entity? Target;         // default: nearest enemy (within action range if the action has one)
  float? Strength;        // default: balance.defaultStrength
  long EventId;           // for "one event, one trigger"
}
```

Actions call `ctx.ResolveX(world)` helpers; they never branch on the trigger type.

## 4. Traits at runtime

`TraitRuntime` = `PreTriggerBehavior[] + TriggerBehavior + ActionBehavior + TriggerParams + ActionParams`.

- Trigger params (interval, chance, range, rehit, projectile flags, weapon flags) are computed from
  the trigger value and its trigger modifiers.
- Action params (magnitude, radius, range, status, on-hit riders, dash touch damage, summon
  capacity/hp) are computed from the action value and its action modifiers.
- **Pre-trigger AND sequence**: on each event, first the main trigger is evaluated; it fires only if
  all pre-triggers are armed *by other events* (`armedByEventId != event.Id`). After firing, all
  pre-triggers reset. Then the event is offered to unarmed pre-triggers. Timer pre-triggers arm
  after their interval since the last reset.

### Trigger behaviours

| Key | Fires when | Value |
|---|---|---|
| `timer` | every X s | seconds |
| `event_chance` | a matching event concerns the holder, with chance % (`event` param: contact, wall_hit, damaged, kill, ally_collision, ally_wall_hit, ally_projectile_pass) | chance |
| `proximity` | an enemy enters X m (internal cooldown 1.5 s) | meters |
| `weapon` | the holder's weapon touches an enemy (per-target re-hit cooldown) | seconds |
| `projectile` | the holder fires every X s; fires the action on the projectile condition | seconds |

### Action behaviours

| Key | Effect | Uses from context |
|---|---|---|
| `strike` | damage target (range-limited if no target) | Target, Position |
| `dash` | speed burst along direction; optional touch damage | Direction |
| `charge` | dash until next wall hit | Direction |
| `blink` | teleport X m along direction | Direction |
| `heal_self` | heal actor | — |
| `aura_heal` | heal allies in radius | Position |
| `aura_status` | apply status (burn/slow/stun) to enemies in radius | Position |
| `shockwave` | knockback + damage in radius | Position |
| `pebble_rain` | X delayed impacts in radius | Position |
| `needle_spray` | X radial projectiles | Position |
| `shield` | gain shield | — |
| `evade` | temporary dodge | — |
| `haste_allies` | speed buff to allies in radius | Position |
| `summon` | spawn summon entity carrying payload traits | Position |
| `self_harm` | damage actor (harmful) | — |
| `backfire` | damage allies in radius (harmful) | Position |

## 5. Events and the loop guard

- Events go into a FIFO queue with a monotonically increasing `EventId`.
- The queue is drained within the tick. Each action execution is charged to its **root owner**.
- `maxActionsPerOwnerPerTick` (default 40): further actions from that owner are **suppressed** for
  the rest of the tick, and the owner is marked *looping this tick*. Suppressed actions (bounded by the
  same cap) are **deferred** to the start of the next tick (D-029), so a real infinite chain keeps
  overflowing and is detected, while a finite burst completes a tick later.
- `maxEventsPerTick` (default 4000): global hard stop; remaining events are dropped and every owner
  that produced events this tick is marked looping.
- `CombatStats.ConsecutiveLoopTicks` / `MaxConsecutiveLoopTicks` are tracked per owner.
- Headless evaluation excludes an offspring whose max consecutive loop ticks ≥ `loopTicksToExclude`
  (default 3). Live fights keep running and the arena shows a LOOP badge.

## 6. Weapons

- Spawned by `WeaponTrigger.OnAttach` as a segment entity attached to the holder.
- Angle advances by `spin` (holder rotation + weapon spin modifiers); `weapon_aim` instead turns it
  toward the nearest enemy at the spin rate.
- Tangibility default **intangible**: passes through weapons, still touches enemies.
- **Clash** (both tangible, segments intersect): longer weapon wins, loser's spin direction
  reverses; equal length (±5%) → both owners pushed apart. Knockback modifiers add impulse to the
  loser's owner. Each clash consumes one durability from a brittle weapon; at 0 it disappears for
  its return cooldown.

## 7. Projectiles

- Spawned every X s from the holder along its movement direction (or at nearest enemy with
  `proj_aim`). Speed 18 m/s, lifetime = range / speed (range default 14 m).
- Condition (default): impact on enemy → fire action with `Source = projectile`,
  `Position = impact`, `Direction = projectile velocity`, `Target = hit entity`.
- Modifiers: `proj_wall` (wall impacts fire), `proj_timed` (fires at expiry), `proj_friendly`
  (ally impacts fire), `proj_pierce` (extra hits), `proj_multishot` (extra projectiles in a spread),
  `proj_range` / `proj_short` (range), `rapid` (frequency).
- Passing through an ally emits `ProjectilePass` (social trigger) once per ally.

## 8. Summons

- Summon entity at ctx position, team of the owner, HP = `summonHpPct` (30%) of the owner's max HP
  (modifiable), lifetime `summonLifetime` (8 s). Template `totem` (stationary) or `imp` (moves at 5 m/s).
- Carries payload `TraitRuntime`s with `Holder = summon`, `Owner = root monster`.
- At most `maxSummonsPerTrait` (3) alive per trait; the oldest expires when exceeded.

## 9. Damage pipeline

`DamageSystem.Apply(attacker, target, amount, DamageKind)`:
dodge roll → shield absorb → `max(minDamage, amount − armor) × damageTakenMult` → HP → `Damaged`
event → lifesteal to attacker root (direct damage only) → thorns reflect (kind `Thorns`, never
reflected again) → `Killed` when HP ≤ 0 (credited to attacker root).

## 10. Scenarios

Defined in `content/scenarios.json` (D-034). Rosters are drawn from standard species with a seed
shared by every offspring of a fusion (D-033).

| Id | Setup | Duration | Category hint |
|---|---|---|---|
| `duel` | subject vs 1 random species | 30 s | 1v1 Fighter |
| `swarm` | subject alone vs 8 weakened species (35%) | 25 s | Crowd Controller |
| `squad` | subject + 3 random species vs 4 random species | 25 s | Skirmisher |
| `escort` | subject + 3 weak allies (40%) vs 3 species | 25 s | Support |
| `marathon` | subject + 1 ally vs 2 species with HP ×3 | 40 s | Tank |

Category rule: if the best scenario is `escort` and healing+shield share of perf < 25%, the category
becomes *Carry*; if in any scenario the subject's healing+shield given > its damage dealt, category
is *Support* regardless.

## 11. Global modifiers (FB-17, D-046)

`balance.json > modifiers`, editable in balance profiles. Defaults leave behavior unchanged.

| Key | Default | Applied in |
|---|---|---|
| `actionRangeMult` | 1 | `ActionBehavior.Range` (untargeted strike), needle flight range |
| `actionAreaMult` | 1 | `ActionBehavior.Radius` (auras, heal, rally, shockwave, backfire, pebble rain), pebble impact radius |
| `triggerRangeMult` | 1 | proximity detection, projectile flight range |
| `projectileSpeedMult` | 1 | trait projectiles, needles |
| `aimTurnRateMult` | 1 | aimed weapons (`AttachedPlacement`) |
| `aimSpreadDeg` | 0 | random error of aimed projectiles |
| `contactKnockback` | 0 | extra push (m/s) on enemy body collisions |
| `projectileKnockback` | 0 | push (m/s) along the flight on projectile/needle hits |
| `weaponKnockbackMult` | 1 | knockback-on-touch modifier, clash pushes |
| `abilityKnockbackMult` | 1 | shockwave knockback |

Homing has no multiplier: `sim.steerRate` ("Homing strength") is the one global value (D-054).

## 12. Tuning classes (D-050)

Balance values that belong to one piece of code sit beside it, in a `[TuneGroup]` class. Rules read them with
`world.Content.Tuning.Get<T>()` or `content.Tuning.Get<T>()`. The default is in the source file.

| Path | Class | File |
|---|---|---|
| `code.damage.*` | `DamageTuning` | `DamageSystem.cs` |
| `code.clash.*` | `ClashTuning` | `PhysicsSystem.cs` |
| `code.riders.*` | `RiderTuning` | `StatusEffects.cs` |
| `code.volley.*` | `VolleyTuning` | `ProjectileTrigger.cs` |
| `code.hazards.*` | `HazardTuning` | `DamageActions.cs` |
| `code.bounce.*` | `BounceTuning` | `BounceBehavior.cs` |
| `code.stats.*` | `StatTuning` | `StatBlockBuilder.cs` |
