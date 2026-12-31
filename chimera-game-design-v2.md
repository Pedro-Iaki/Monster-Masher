# Monster Combining Game: Design Document

Working title: none yet
Status: early concept

## 1. Concept

A roguelite where monsters are bouncing balls with physics-based combat. Every monster is defined by its genomes. Combining two monsters mixes their genomes into a new one, so each player builds a collection of chimeras exclusive to their game.

**Goals**

- Each monster is unique to the player who made it.
- Players form an emotional connection with their monsters across runs.
- The end game rewards the player with overwhelming, chaotic spectacle.

## 2. Combat

- The map is a set of interlinked rooms seen from the top down.
- The player assigns monsters to rooms at the start.
- Invaders enter through a designated door.
- Dozens of participants fight on screen at once.
- The player does not act once a fight has started.

**Intended feel:** a supercharged version of ball battle videos, with the power scaling of a spectacle roguelite such as Vampire Survivors, Risk of Rain 2 or The Binding of Isaac. Fights do not need to be fully readable. The visual excess is part of the reward.

### Following the action

- Camera options to focus on a specific room
- A monster list in the UI to follow individual monsters
- Stats at the end that show each monster's performance and track what happened

## 3. Genomes

Physical and passive genomes are raw genomes: they work on their own, and a monster can have several of the same kind. Active traits are built by joining several genomes together.

| Type | What it is | Examples |
|---|---|---|
| Physical genome | Defines how the ball behaves. Each one has a default, used when the monster has no explicit genome for it. | Speed, bounce type, rotation |
| Passive genome | A simple, non-physical genome with no trigger or action | X armor, HP regen |
| Active trait | A trigger genome and an action genome, plus possible modifier and pre-trigger genomes | Burn aura, dash |

### Genome values

Every genome has a value on some scale. When it has no natural number, it gets one of these:

- **Percentage chance:** how likely it is to happen, such as an "on contact" trigger with a 40% chance.
- **Intensity:** how strong it is, such as a bounce type with a high or low intensity.

### Negative genomes

Some genomes are drawbacks and have a **negative cost**. They can appear in any part of a monster:

- **Physical:** a slower pace
- **Action:** an action that harms the monster or its side
- **Modifier:** less range

Stacking drawbacks to make a monster cheaper is an accepted strategy, even when they barely matter. Whitelists and blacklists only rule out drawbacks that make no sense.

### Active traits

Every active trait follows the same pattern:

**Trigger -> Action (+ Modifiers)**

Trigger and action genomes only appear inside traits, and a trait is always complete: it must have both. Modifiers are genomes too. They can change the trigger or the action, and some only work with a specific trigger. Internal cooldowns belong to the trigger, not the action.

| Example | Trigger | Action | Modifiers |
|---|---|---|---|
| Timed dash | Every X seconds | Dash X meters | Deal 3 damage to anyone touched during the dash |
| Burn aura | Every X seconds | Apply Z in a range of Y | Z is burn. It could also be another status, damage or healing. |
| Proximity dodge | When an entity comes within X | Gain Y dodge | None |
| Sword | Weapon | Deal X damage | Sword appearance, spinning, knockback on touch |
| Archer | Projectile | Deal X damage | Aiming, longer range |
| Dashing shot | Projectile | Dash | Wall impacts count |

### Absolute triggers

Some triggers simply happen or do not, such as on contact, on wall hit, on damaged or when someone is close. When a trigger like this has no other parameter to set, its value is a **variable percentage**: the chance that it activates each time its event happens.

Example: on contact (40% chance) -> deal X damage

The percentage works like any other genome value. It changes during fusion, affects cost and can be strengthened by duplicates, but it cannot go above 100%.

### Weapon trigger

A weapon is something external to the monster's main body that performs the trait's action when it is touched. It is meant to recreate ball battles with swords and other weapons.

- **Appearance:** a modifier defines what the weapon is. Without one, the weapon is a basic shape such as a tail, a horn, a limb or a stick. This modifier has no cost and is nearly always inherited together with the trigger.
- **Behavior:** size, spinning, aiming angle and similar properties are separate modifiers. They are not always inherited exactly the same.
- **Exclusive modifiers:** some modifiers only exist for weapons, such as knockback on touch.

Weapons have these defaults, and modifiers can change each one separately:

| Property | Default | What it means |
|---|---|---|
| Tangibility | Intangible | Passes through other weapons, but still touches enemies |
| Durability | Indestructible | Has no effect while the weapon is intangible, but matters if it becomes tangible |
| Cooldown to return | None | Only matters if the weapon can be destroyed |

**Clashes** only happen between tangible weapons:

- The biggest weapon wins and the other one spins the other way.
- If both are the same size, both participants are pushed aside.
- Modifiers can change the result, especially those related to knockback.

### Projectile trigger

The monster fires a projectile, and the trait's action happens when the projectile's condition is met. It is primarily meant to recreate an archer, but unusual actions such as a dash can create very different results.

- **Behavior modifiers:** range, cooldown, aiming, spinning and general behavior.
- **Condition:** impact on an enemy by default. Modifiers can change it, such as "after some time", "wall impacts count" or "friendly fire".

### Summon actions

A summon action creates an object. The object's behavior comes from its own set of genomes, which can be defaults, cost-free, positive cost or negative cost.

A summon works like a chained trait: **the next trait generated after it is added to the summoned object** instead of the monster. If the next trait is damage on touch, the summoned object is what deals damage on touch. A summoned object can carry several traits.

By default, a summoned object has HP equal to a percentage of its creator's HP, and a limited lifetime. Both values are to be set.

The trigger of a summon always has a base cooldown. It scales with the number of traits the summoned object carries and with other summon modifiers. Because the cooldown belongs to the trigger, it counts towards the trigger's scaling. The cost of a trait on a summon does not change with how often the summon appears.

A summon does not use a trait slot itself, but its genomes add to the monster's cost. Each trait added to the summoned object uses a slot as usual.

### Pre-triggers

A trait can have more than one trigger. The extra ones are pre-triggers, and they come before the main trigger:

**Pre-trigger -> Trigger -> Action (+ Modifiers)**

Example: every 3 seconds -> on contact -> deal X damage

The triggers work as an **AND sequence**:

1. When a pre-trigger happens, it is set to true and stays true indefinitely, until the action happens.
2. When the main trigger happens and every pre-trigger is true, the action happens.
3. All pre-triggers are then reset to false.

In the example, the timer is set to true after 3 seconds. The next contact performs the action, and the timer starts again. Pre-triggers can become true in any order.

- **One event, one trigger:** a single event cannot count as both a pre-trigger and the main trigger. For example, "on contact -> on contact" needs two contacts.
- **Separate genome type:** pre-triggers are not copies of normal triggers and need their own approach.
- **Cost:** they reduce a trait's cost, because they make it happen less often.
- **Length:** there is no fixed limit to how many can be chained.

### Whitelists and blacklists

Any genome, of any type, can have a whitelist or a blacklist that limits what it can be combined with. The two are mutually exclusive, so a genome never has both. A genome with neither works with everything.

Example uses:

- **Pairing:** an action that only works with certain triggers
- **Meaningless drawbacks:** something with no range cannot receive a range drawback

### Base monsters

Base monsters are handmade and serve as material for combinations. Their active traits form chains, where one trait's action leads to another trait's trigger.

**Example: Minotaur**

| Active trait | Trigger | Action | Modifiers |
|---|---|---|---|
| Dash | On damaged (X% chance) | Dash until it hits a wall | Touch damage 3 during the dash |
| Earthquake | On touching a wall (X% chance) | Rain X damaging pebbles in an X meter radius | None |

### Social genes

Some genomes react to or affect allies, so that synergy exists across the team and not only inside one monster. Example triggers:

- On colliding with an ally
- When an ally hits a wall
- When an ally's projectile passes through this monster

## 4. Fusion

Fusing two monsters mixes their genomes at random to create offspring. The parents are consumed.

### Process

1. Generate several offspring. For each one:
   - Determine its base genomes. Whenever it receives a trait, that trait must be completed. Traits are generated in order, so a trait that follows a summon is added to the summoned object.
   - Run mutations on them.
   - At the end, combine leftover duplicates and discard the other leftovers (see Duplicate genomes).
2. Test each offspring in simulated fights and score it. Offspring that run into an infinite loop are excluded.
3. Add its genetic material score to get the final score.
4. Draw the alternatives at random from the top % of offspring.
5. The player chooses one alternative.

### Parameters

| Parameter | Options | Effect |
|---|---|---|
| Final genome count | Minimum % (to be set) to 100% | How many genomes the offspring keeps, as a share of both parents' genome counts added together. At 100%, the offspring takes as many traits as its slots allow, and the rest is filled with modifiers and other genomes. Genomes that are not kept become leftovers (see Duplicate genomes). |
| Quality | Scale to be set | The intelligence of the fusion. Changes how many offspring are generated and the top % they are chosen from. |
| Degrees of control | Number of degrees | Each degree lets the player force one genome to be included or excluded. Four degrees means four genomes. |
| Mutation | None, Low, Medium, High, Extreme | The chance for each genome to change into something similar, such as a dash becoming a blink. |
| Integrity | Low to high | How much of the parents' original trait structures survive. |
| Offspring choices | 1 to 5 | How many alternative results the player is given to choose from. |

### Duplicate genomes

Genomes only combine at the end of a fusion, when there are leftover duplicates. A leftover is any genome from either parent that the offspring did not keep, either because of the final genome count or because no trait slot was available. At a 50% genome count, for example, everything that was not kept is a leftover.

- **Duplicate leftover:** if the offspring already has the same genome, the leftover strengthens it.
- **Leftover drawbacks:** always discarded. They never affect the offspring.
- **Other leftovers:** discarded.
- **Several matches:** when a leftover matches more than one genome in the offspring, it strengthens a random one.
- **Free genomes:** a normal leftover cannot strengthen a free genome.
- **Genomes that cannot work together:** when the offspring receives two, such as two bounce types, one is kept at random and the other becomes a leftover.

Genomes that the offspring keeps are never combined with each other, except for duplicate free genomes (see Free genomes). Two lifesteal genomes can exist side by side. If "every 3 seconds -> dash" and "every 5 seconds -> heal" both fit in trait slots, both traits stay as they are.

**Result = biggest value + X% of the lowest value**

- "Biggest" always means the better value. For a timer, that is the shorter one.
- Each genome is considered independently, including those inside traits. A leftover timer can strengthen a timer in a trait with a different action.
- This is separate from the 85% to 115% value variation.

The formula and X are placeholders. X depends on the type of genome:

| Genome | Effect of a duplicate |
|---|---|
| Trigger | Weak |
| Action | Moderate |
| Physical or passive | Strong |

**Opposite values:** when the offspring kept a drawback and the leftover is the positive version of the same genome, their values are averaged first. X% of the biggest is then added.

| Example, with an X of 10 | Calculation | Result |
|---|---|---|
| Lifesteal 20 and 10 | 20 + 1 | 21 |
| Every 3 seconds and every 5 seconds | 20 + 1.2 activations per minute | About every 2.8 seconds |
| On contact, 40% and 20% chance | 40 + 2 | 42% chance |
| Kept speed -30%, leftover speed +50% | Average of +10%, plus 5% | +15% |

### Simulated fights

Each offspring goes through quick, semi-randomized simulations of situations found in the game. The scenarios below are **examples only**, not a complete list:

- Against many enemies, or against few
- With many allies, or with none
- With weak allies, or with strong ones
- Short battles, or long ones

Each offspring is scored by its best scenario and assigned a category for the type of monster it is. Example categories: crowd controller, support, 1v1 fighter.

The simulations also catch infinite loops (see Infinite loops in Technical architecture).

### Genetic material score

An offspring may perform poorly now but carry good material for future fusions. To account for this, its best genomes and traits are also rated in a vacuum, apart from any fight. This rating is added to its final score, which helps monsters that show promise. **Fight capability remains the most important factor.**

Traits and genomes are considered separately:

1. **Top trait:** the cost of the offspring's most expensive trait, including its modifiers.
2. **Top X genomes:** the average cost of its X most expensive genomes outside of traits.

X depends on how many genomes the two parents have in total. As a sample, 50 genomes could give an X of 3, and 100 could give 6. The formula is left open for later.

### Quality and top %

Quality measures the intelligence of a fusion. It changes two values:

- **Number of offspring:** how many are generated and tested.
- **Top %:** the band of best scoring offspring that each alternative is randomly drawn from.

| Top % | Result |
|---|---|
| 0 | Always the top offspring |
| 10 (likely default) | A random offspring from the top 10% |
| 100 | A fully random offspring, among those not excluded |

### Integrity

- **High:** the result has trait formations similar to its parents, mostly adding both sets together. The minotaur's dash could survive intact.
- **Low:** triggers, actions and modifiers are mixed more freely. The minotaur's "on damaged" trigger could be replaced by the other parent's 3 second timer.

### Mutation

Mutation applies to the offspring's genomes, after its base genomes are determined. Each level sets the odds per genome, plus a minimum and maximum share of the offspring's genomes that can mutate.

**Extreme, 30% to 60%:**

1. Mutate 30% of genomes, guaranteed.
2. Roll each remaining genome with a normalized chance, so the total reaches the intended average.
3. Stop if the total reaches 60%.

Ranges for Low, Medium and High are still to be set.

### Introducing the parameters

The parameters are not available at the start. They are introduced gradually over several runs, and each costs resources and investment to obtain. By the late game the player understands what each one does.

Possible sources:

- Meta progression upgrades
- Limited items that add a single parameter to a fusion

## 5. Genome cost and chimeric level

All values in this section are placeholders to be balanced later.

### Genome cost

Every genome has a hidden point cost. Each type of genome has its own base cost and base value, and the cost changes in proportion to how far its value is from that base. A genome gains cost when its value improves.

- Negative genomes have a negative cost.
- Defaults have no cost, because they are not explicit genomes.
- A weapon's appearance has no cost.

**Example: the "every X seconds" trigger, with a base cost of 6 points at 10 seconds**

| Value | Share of base cost | Points |
|---|---|---|
| Every 100 seconds | 10% | 0.6 |
| Every 10 seconds (base) | 100% | 6 |
| Every 1 second | 1000% | 60 |

### Trait cost

A trait's cost includes its trigger, action and modifiers, and it increases in proportion to its trigger:

**Trait cost = (trigger base cost + action cost + modifier costs) x trigger scaling x pre-trigger reductions**

Each trigger has its own scaling formula. Time-based triggers scale with their number of activations, so one that fires 10 times as often makes the whole trait cost 10 times as much. Absolute triggers scale with their percentage. Other triggers may use other methods, to be defined later. Modifiers that change how often a trigger fires, such as a projectile's cooldown, count towards its scaling.

Each pre-trigger multiplies the trait's cost by a value below 1. For example, with a value of 0.5, a trait that costs 110 costs 55 with one pre-trigger and 27.5 with two.

**Harmful traits:** when the action is negative, the trigger's base cost is left out. A trait with a -5 action is worth -5 with a trigger at its base value, and -50 with one that fires 10 times as often. Pre-triggers make this discount smaller, because the harm happens less often.

**Example: a time-based trigger**

| Action and modifiers | Trait at 100 seconds | Trait at 10 seconds (base) | Trait at 1 second |
|---|---|---|---|
| 5 points | 1.1 | 11 | 110 |
| 200 points | 20.6 | 206 | 2,060 |

### Value variation

In every fusion, each genome's value changes to between 85% and 115% of what it was, except for free genomes. Later, other factors could influence this range. This is not a concern for now.

### Chimeric level

A monster's **chimeric level** is the sum of the costs of all its genomes, with the genomes inside a trait counted through the trait's cost. Negative genomes lower it.

- The higher the chimeric level, the more expensive the monster is to fuse.
- Keeping an expensive genome makes the fusion cost more and raises the level of the result.
- Players can choose to keep fewer genomes to clear up the gene pool.

**Purpose:** prevent genome ballooning, in both quantity and quality, and reward specific strategic choices over endless upgrading.

### Fusion depth and trait slots

The number of traits a monster can have depends on its **fusion depth**, meaning how far it has been fused.

**Offspring's fusion depth = deeper parent's depth + 1**

Fusing further unlocks more trait slots. With more slots available, a fusion naturally takes more traits from each parent, without any special rule. Summons do not use a slot.

### Upgrades (future)

Upgrading a monster outside of fusion is not part of this version. It is left open for future work.

## 6. Legacy

Preserving favorites is essential, because one of the goals is to build a collection.

### Life cycle

1. A monster can take part in a limited number of runs, and can die during one.
2. At the end of its lifespan it retires and leaves one or more eggs, depending on how many runs were won with it.
3. The retiree goes into storage.
4. The player can move retirees from storage into general slots.

### Eggs

- Eggs continue the lineage. A lineage can have several inheritors at the same time.
- An egg hatches into a fresh new monster, based on one of the many base monsters that make up its parent. The base monster is chosen at random, weighted by parent shares (see Fusion and wins).
- It has some raw benefits, such as free stats or free genomes.
- This makes it a slightly above average monster, similar to a prestige option.

### Free genomes

- Free genomes do not count towards a monster's total cost.
- They are permanent fixtures that stay with the monster across any fusion.
- They are static: value randomization and mutations do not affect them. The only exceptions are duplicates and conflicts between free genomes, described below.
- When both parents have free genomes, the offspring can carry a mix of both.
- There is a limit to how many a monster can have. When the limit is reached, a random one is erased from the next generation.
- The limit only applies to their number. Their values can keep growing over generations.
- Free genomes take priority over whitelists and blacklists. Any genome that is incompatible with a free genome cannot appear on that monster, which makes some combinations impossible.
- Only genomes from a limited list can be free. They should usually be compatible with most others.
- If both parents have the same free genome, the two are added together at their full value. For example, 10 and 10 become 20.
- If the parents have free genomes that do not allow each other, one of them randomly mutates into another free genome.

### Generals

Generals are retirees taken out of storage and placed in a limited number of slots. They give bonuses to future runs. Example interactions:

- Converting their genomes into passive buffs that the player spreads across rooms
- Being deployed in emergencies as a last resort (**uncertain**, may not be included)

Generals give the player an endless goal of building a perfect army, similar to Shadow of War, and combine collecting with meta progression.

### Fusion and lifespan

An offspring keeps the lowest remaining lifespan of its two parents.

### Fusion and wins

- An offspring inherits the wins of the parent with the most wins.
- Each parent holds a share of the offspring in proportion to its own wins. For example, parents with 6 and 2 wins hold 75% and 25%, and the offspring starts with 6 wins.
- Shares only apply if both parents have already been used in a run. A fresh monster acquired during the current run does not get one, so the other parent holds the whole offspring.
- If neither parent has any wins, each holds 50%.
- Shares set the odds of which parent's side an egg's base monster comes from. They also record how much each lineage contributed to the new one.

### Fusion and lineage

An offspring carries the lineages of both parents. When it retires, it creates a new lineage that carries the history of its predecessors.

### Losing and reviving a lineage

A lineage is lost when the player sends its last living member on a run and it dies. The player can revive the latest member by investing a large amount of resources.

### Async PvP (optional)

- Retirees can fight other players' retirees in asynchronous battles that play like an autobattler.
- Each retiree is stored as a simple database entry.
- Players win or lose a PvP currency, which is spent on legacy progression.

### Family tree (optional, future)

A view of each monster's ancestry.

## 7. Technical architecture

### One system for bodies

Monsters, weapons, projectiles and summons all use the same kind of entity. Each has physical genomes with defaults and can carry behavior. Weapons, projectiles and summons also remember which monster owns them. Size, spinning and aiming then work the same way everywhere.

| Entity | Placement |
|---|---|
| Monster | Moves freely |
| Weapon | Attached to its owner |
| Projectile | Launched by its owner |
| Summon | Placed in the room, independent of its owner's body |

### Trigger context

Every trigger sends the same standard set of hidden data to its action. Each action uses the fields it needs, ignores the rest, and falls back to a default when a field is empty. This lets unexpected combinations work without special rules for each pair.

| Field | Meaning | Default when empty |
|---|---|---|
| Owner | The monster the trait belongs to | Always filled |
| Actor | Who performs the action | The entity that holds the trait |
| Source | The body, weapon, projectile or summon that caused the trigger | The actor |
| Position | Where it happened | The actor's position |
| Direction | The direction of the impact or movement | The actor's movement direction |
| Target | The entity that was touched or hit | The nearest enemy |
| Strength | Impact speed or damage received | A standard value |

More fields can be added later without changing existing genomes.

**Example: projectile -> dash.** The projectile hits an enemy and sends its position, direction and target. The dash only uses the direction, so the monster dashes along the line of the shot. With a timer trigger, the direction is empty, so the monster dashes the way it is already moving.

### Compatibility

- Each genome declares where it fits: physical, passive, pre-trigger, trigger, action, trigger modifier or action modifier.
- Whitelists and blacklists are checked whenever genomes are combined, including after a mutation, so only valid combinations are drawn.
- A list can name a specific genome or a property, such as "has range".
- If a trait has no valid trigger and action pair available, it is not created.

### Trait order

A monster stores its traits as an ordered list, because a summon affects the trait that comes after it.

### Infinite loops

An infinite loop is a chain that keeps setting itself off within a tick and locks the game. Possible examples:

- On ally touch -> dash to ally
- On damage -> damage all entities on screen (+ drain)

Chains that repeat with an internal cooldown are fine.

- **In simulated fights:** an offspring that is still looping after a few gameplay ticks is excluded from the results. The simulations need safeguards so that a loop cannot freeze them.
- **In live fights:** a safeguard is also needed, because a loop can appear between monsters that were never tested together. This will probably be a limit on effects per tick.

## 8. References

| Game | What to take from it |
|---|---|
| Mewgenics | Favorites survive through their children |
| Monster Rancher | Limited lifespans, and preserving monsters by freezing them |
| Uma Musume | Finished characters pass on sparks to later ones |
| Shadow of War | Building a perfect personal army |
| Siralim Ultimate | Deep trait synergy and team building |
| Voidling Bound | Creature customization through genetics |
| Vampire Survivors, Risk of Rain 2, The Binding of Isaac | Power scaling and end game spectacle |
| Ball Game, Auto Ball Arena | Ball powers and solutions to shared problems. Different enough to strengthen the niche rather than compete directly. |