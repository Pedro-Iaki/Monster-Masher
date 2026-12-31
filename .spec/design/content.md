# Prototype Content

Source of truth: `content/genomes.json`, `content/species.json`, `content/balance.json`.
This page is the human-readable overview; keep it in sync when content changes meaningfully.

## Genome catalog (≈ 75 genomes)

| Slot | Genomes (id) |
|---|---|
| Physical | `speed_up`, `speed_down`ᴰ, `size_up`, `size_down`, `heavy`, `bounce_erratic`, `bounce_seeking`, `bounce_springy`, `spin` |
| Passive | `vitality`, `glass`ᴰ, `armor`, `regen`, `lifesteal`, `thorns`, `dodge`, `frail`ᴰ, `decay`ᴰ |
| Pre-trigger | `pre_timer`, `pre_contact`, `pre_wall_hit`, `pre_damaged`, `pre_ally_touch` |
| Trigger | `timer`, `projectile`, `weapon`, `on_contact`, `on_wall_hit`, `on_damaged`, `on_kill`, `on_proximity`, `on_ally_collision`ˢ, `on_ally_wall_hit`ˢ, `on_ally_projectile_pass`ˢ |
| Trigger modifier | weapon: `appearance_sword/axe/spear/tail/horn` (free cost), `weapon_length`, `weapon_spin`ᶠ, `weapon_aim`, `weapon_tangible`, `weapon_brittle`ᴰ, `knockback`; projectile: `proj_aim`, `proj_range`, `proj_short`ᴰ, `proj_wall`, `proj_timed`, `proj_friendly`ᴰ, `proj_pierce`, `proj_multishot`ᶠ; any cooldown trigger: `rapid`ᶠ |
| Action | `strike`, `dash`, `charge`, `blink`, `heal_self`, `aura_heal`ˢ, `burn_aura`, `frost_aura`, `stun_pulse`, `shockwave`, `pebble_rain`, `needle_spray`, `shield`, `evade`, `haste_allies`ˢ, `summon_totem`, `summon_imp`, `self_harm`ᴴ, `backfire`ᴴ, `stumble`ᴴ |
| Action modifier | `wide`, `narrow`ᴰ, `reach`, `short_reach`ᴰ, `dash_touch`, `ignite`, `chill`, `potent`, `extra_vessel`, `sturdy_summon` |

ᴰ drawback (negative cost) · ᴴ harmful action (negative cost, trait drops trigger base) ·
ˢ social · ᶠ frequency modifier

Mutation families group similar genomes: `dash` (dash, charge, blink), `aura` (burn/frost/stun),
`burst` (shockwave, pebble rain, needle spray), `heal`, `defense` (shield, evade), `summon`,
`contact` (on_contact, on_wall_hit), `reactive` (on_damaged, on_kill, on_proximity), `social`,
`periodic` (timer), `ranged` (projectile), `melee` (weapon), `bounce`, `bulk`, etc.

## Base monsters (species)

| Species | Identity | Traits |
|---|---|---|
| Minotaur | Heavy bruiser (from the doc) | on damaged 35% → charge (+dash strike 3); on wall hit 40% → pebble rain 5 |
| Archer Imp | Ranged DPS | projectile 2.5 s → strike 5 (+aiming, +range) |
| Swordling | Ball-battle swordsman | weapon → strike 6 (+sword, +long weapon) |
| Pyre Slime | Slow burn zone | every 3 s → burn aura 3 (+wide) |
| Porcupine | Punishes attackers | on damaged 40% → needle spray 6 |
| Medic Moth | Healer | every 4 s → healing pulse 7; proximity 3 m → blink 4 |
| Totem Shaman | Summoner | every 7 s → summon totem ⟶ payload: projectile 2 s → strike 4 (+aiming); on contact 30% → frost aura |
| Blink Fox | Evasive skirmisher | proximity 2.5 m → evade 40%; on contact 45% → strike 5 (+igniting) |
| Stone Golem | Tank with pre-trigger | after 4 s ▸ on contact 60% → shockwave 6 |
| Ember Wasp | Fast erratic biter | on contact 50% → strike 4 (+igniting) |
| Skipjack | "Dashing shot" from the doc | projectile 3 s → dash 5 (+wall impacts count, +aiming); on wall hit 35% → strike 5 |
| Lancer Beetle | Tangible weapon clashes | weapon → strike 7 (+spear, +solid, +knockback) |
| Rally Beetle | Social support | on ally collision 60% → rally 30%; every 5 s → harden 8 |
| Bomb Tick | Drawbacks & pre-triggers | after contact ▸ on contact 100% → shockwave 8 (+wide); on damaged 25% → self harm 3 |

Special species (flag `role`):

| Species | Role | Purpose |
|---|---|---|
| Training Ball | `benchmark` | Baseline for scenario score normalization (on contact 40% → strike 6) |
| Ouroboros | `dev` | Deliberate infinite loop (on damaged 100% → self harm 1, on damaged 100% → mend 1) to test the loop guard |
