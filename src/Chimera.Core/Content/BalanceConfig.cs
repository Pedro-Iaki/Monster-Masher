using Chimera.Core.Genomes;
using Chimera.Core.Tuning;

namespace Chimera.Core.Content;

/// <summary>
/// The tunable numbers of content/balance.json (constitution P4). Defaults mirror the file, which overrides
/// them. Each value carries a [Tune] with its designer name, help text and allowed range: the balance editor
/// is built from it, so keep the help plain-language and mention interactions with other values.
/// </summary>
public sealed class BalanceConfig
{
    public FusionBalance Fusion { get; init; } = new();
    public SimBalance Sim { get; init; } = new();
    public ScoringBalance Scoring { get; init; } = new();
    public ModifierBalance Modifiers { get; init; } = new();
}

/// <summary>
/// Global modifiers (FB-17): game-wide knobs applied at the single place each value is computed, so one
/// number scales every monster. Multipliers default to 1 and additive values to 0 (= behavior unchanged).
/// </summary>
public sealed class ModifierBalance
{
    [Tune("Ability reach", TuneCategory.Abilities, Max = 10, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies how far abilities reach when they have no target: Strike's search range and needle flight distance. x1 = unchanged, x2 = twice as far.")]
    public float ActionRangeMult { get; init; } = 1;

    [Tune("Ability area size", TuneCategory.Abilities, Max = 10, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies every ability area: burn, frost and stun auras, healing pulse, rally, shockwave, backfire, pebble rain spread and pebble impact. Stacks with the Wide and Narrow genomes.")]
    public float ActionAreaMult { get; init; } = 1;

    [Tune("Trigger range", TuneCategory.Abilities, Max = 10, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies how close an enemy must be for 'When an enemy comes within X m', and how far projectiles fly before expiring. Stacks with the Longer range and Short range genomes.")]
    public float TriggerRangeMult { get; init; } = 1;

    [Tune("All shot speeds", TuneCategory.Projectiles, Min = 0.05, Max = 10, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies the speed of projectiles and needles together. Faster shots hit moving targets more often; the distance they fly does not change.")]
    public float ProjectileSpeedMult { get; init; } = 1;

    [Tune("Aimed weapon turn speed", TuneCategory.Weapons, Max = 20, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies how fast weapons with 'Aimed weapon' turn toward the nearest enemy. Spinning weapons and homing are not affected.")]
    public float AimTurnRateMult { get; init; } = 1;

    [Tune("Aim error", TuneCategory.Projectiles, Max = 180, NormalMax = 45, Unit = "°", Editor = TuneEditor.Angle,
        Help = "Random error, to either side, of projectiles with 'Aiming'. 0 = perfect aim; 15 = shots land within 15 degrees of the target.")]
    public float AimSpreadDeg { get; init; }

    [Tune("Body bump knockback", TuneCategory.Combat, Max = 200, NormalMax = 30, Unit = "m/s",
        Help = "Extra push both monsters get when enemies collide, on top of the normal bounce. Heavier monsters are pushed less. 0 = plain bounce.")]
    public float ContactKnockback { get; init; }

    [Tune("Shot knockback", TuneCategory.Projectiles, Max = 200, NormalMax = 30, Unit = "m/s",
        Help = "Push along the shot's direction when a projectile or needle hits an enemy. Heavier monsters are pushed less. 0 = no push.")]
    public float ProjectileKnockback { get; init; }

    [Tune("Weapon knockback", TuneCategory.Weapons, Max = 20, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies the 'Knockback on touch' genome and the pushes from clashing solid weapons.")]
    public float WeaponKnockbackMult { get; init; } = 1;

    [Tune("Ability knockback", TuneCategory.Abilities, Max = 20, NormalMin = 0.25, NormalMax = 4, Editor = TuneEditor.Multiplier,
        Help = "Multiplies knockback from abilities (Shockwave).")]
    public float AbilityKnockbackMult { get; init; } = 1;
}

public sealed class QualityLevel
{
    [Tune("Offspring", TuneCategory.Fusion, Min = 1, Max = 1000, NormalMax = 100,
        Help = "How many offspring are generated and tested in simulated fights at this quality level. More = better results, slower fusions.")]
    public int Offspring { get; init; }

    [Tune("Picked from top", TuneCategory.Fusion, Max = 100, Unit = "%", Editor = TuneEditor.Percent,
        Help = "Alternatives are drawn at random from this top share of offspring by score. 0% = always the best ones; 100% = any valid offspring.")]
    public double TopPct { get; init; }
}

public sealed class MutationRange
{
    [Tune("Least", TuneCategory.Fusion, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Band = "share", Part = BandPart.Low, Help = "Share of the offspring's genomes that always mutate.")]
    public double Min { get; init; }

    [Tune("Typical", TuneCategory.Fusion, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Band = "share", Part = BandPart.Middle, Help = "Average share of genomes that mutate; the rest roll a chance to reach this on average.")]
    public double Avg { get; init; }

    [Tune("Most", TuneCategory.Fusion, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Band = "share", Part = BandPart.High, Help = "Largest share of genomes that can mutate.")]
    public double Max { get; init; }
}

public sealed class FusionBalance
{
    [Tune("Smallest genome count", TuneCategory.Fusion, Min = 0.05, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "Lowest 'Final genome count' the mixer allows, as a share of both parents' genomes.")]
    public double MinGenomeCountPct { get; init; } = 0.4;

    [Tune("Starting genome count", TuneCategory.Fusion, Min = 0.05, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "Starting value of the mixer's 'Final genome count'.")]
    public double DefaultGenomeCountPct { get; init; } = 0.7;

    [Tune("Base trait slots", TuneCategory.Fusion, Min = 1, Max = 20, NormalMax = 8,
        Help = "Trait slots of a base monster (fusion depth 0). Slots = base slots + depth x slots per depth, up to the most trait slots.")]
    public int BaseSlots { get; init; } = 3;

    [Tune("Trait slots per depth", TuneCategory.Fusion, Max = 10, NormalMax = 4, Help = "Extra trait slots gained per fusion depth.")]
    public int SlotsPerDepth { get; init; } = 1;

    [Tune("Most trait slots", TuneCategory.Fusion, Min = 1, Max = 40, NormalMax = 16,
        Help = "Hard cap on trait slots, however deep the fusion. Summon traits never use a slot.")]
    public int MaxSlots { get; init; } = 8;

    [Tune("Most degrees of control", TuneCategory.Fusion, Max = 40, NormalMax = 12, Help = "Highest 'Degrees of control' the mixer allows (genomes you can force in or out).")]
    public int MaxDegreesOfControl { get; init; } = 6;

    [Tune("Most offspring choices", TuneCategory.Fusion, Min = 1, Max = 10, NormalMax = 8, Help = "Highest 'Offspring choices' the mixer allows.")]
    public int MaxOffspringChoices { get; init; } = 5;

    [Tune("Quality", TuneCategory.Fusion, Help = "Quality table, one row per mixer quality level (1-5).")]
    public List<QualityLevel> Quality { get; init; } =
    [
        new() { Offspring = 6, TopPct = 50 },
        new() { Offspring = 12, TopPct = 25 },
        new() { Offspring = 24, TopPct = 10 },
        new() { Offspring = 40, TopPct = 5 },
        new() { Offspring = 64, TopPct = 0 },
    ];

    [Tune("Mutation", TuneCategory.Fusion, Help = "Mutation table, one row per mixer mutation level.")]
    public Dictionary<string, MutationRange> Mutation { get; init; } = new()
    {
        ["None"] = new() { Min = 0, Avg = 0, Max = 0 },
        ["Low"] = new() { Min = 0, Avg = 0.05, Max = 0.10 },
        ["Medium"] = new() { Min = 0.05, Avg = 0.12, Max = 0.20 },
        ["High"] = new() { Min = 0.15, Avg = 0.25, Max = 0.35 },
        ["Extreme"] = new() { Min = 0.30, Avg = 0.45, Max = 0.60 },
    };

    [Tune("Duplicate bonus", TuneCategory.Fusion, Max = 5, NormalMax = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "How much a leftover duplicate strengthens the genome that was kept: best + this share x lowest. Design doc: triggers weak, actions moderate, physical and passive strong.")]
    public Dictionary<string, double> DuplicateX { get; init; } = new()
    {
        ["Trigger"] = 0.10, ["PreTrigger"] = 0.10,
        ["Action"] = 0.20, ["TriggerModifier"] = 0.20, ["ActionModifier"] = 0.20,
        ["Physical"] = 0.35, ["Passive"] = 0.35,
    };

    [Tune("Inherited value variation", TuneCategory.Fusion, Min = 0.01, Max = 10, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "valueVariation", Part = BandPart.Low,
        Help = "Every inherited genome value is multiplied by a random factor in this range. 100% = unchanged. Free genomes are never varied.")]
    public double ValueVariationMin { get; init; } = 0.85;

    [Tune("Inherited value variation (high)", TuneCategory.Fusion, Min = 0.01, Max = 10, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "valueVariation", Part = BandPart.High, Help = "Highest random factor applied to inherited genome values.")]
    public double ValueVariationMax { get; init; } = 1.15;

    [Tune("Pre-trigger chance", TuneCategory.Fusion, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "When a trait is assembled from loose parts (low integrity), chance that it also gets a pre-trigger.")]
    public double AssemblyPreTriggerChance { get; init; } = 0.3;

    [Tune("Most modifiers per new trait", TuneCategory.Fusion, Max = 10, NormalMax = 5, Help = "When a trait is assembled from loose parts, it gets between 0 and this many modifiers.")]
    public int AssemblyMaxModifiers { get; init; } = 2;

    [Tune("Mutation value re-roll", TuneCategory.Fusion, Min = 0.01, Max = 10, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "mutationReroll", Part = BandPart.Low,
        Help = "A mutation with no similar genome to turn into multiplies the value by a random factor in this range instead. 100% = unchanged.")]
    public double MutationValueRerollMin { get; init; } = 0.7;

    [Tune("Mutation value re-roll (high)", TuneCategory.Fusion, Min = 0.01, Max = 10, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "mutationReroll", Part = BandPart.High, Help = "Highest factor for a value re-roll mutation.")]
    public double MutationValueRerollMax { get; init; } = 1.3;

    [Tune("Most free genomes", TuneCategory.Fusion, Max = 20, NormalMax = 8, Help = "Most free genomes a monster can carry. Above it, a random one is erased from the offspring.")]
    public int FreeGenomeLimit { get; init; } = 3;

    [Tune("Pre-trigger cost discount", TuneCategory.Fusion, Min = 0.01, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "preTriggerMult", Part = BandPart.Low,
        Help = "A pre-trigger multiplies its trait's cost by a factor in this range: rare pre-triggers go toward the low end (cheaper), frequent ones toward the high end.")]
    public double PreTriggerMultMin { get; init; } = 0.05;

    [Tune("Pre-trigger cost discount (high)", TuneCategory.Fusion, Min = 0.01, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Band = "preTriggerMult", Part = BandPart.High, Help = "Highest cost factor a single pre-trigger can give a trait.")]
    public double PreTriggerMultMax { get; init; } = 0.95;

    [Tune("Extra summon trait penalty", TuneCategory.Summons, Max = 5, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Help = "Each extra trait a summon carries makes it summon this much less often, and lowers its cost by the same factor.")]
    public double SummonPayloadPenalty { get; init; } = 0.5;

    [Tune("Base lifespan", TuneCategory.Fusion, Min = 1, Max = 100, NormalMax = 20, Unit = "runs", Advanced = true,
        Help = "Runs a fresh base monster can take part in. Shown on monster cards; used by future legacy features.")]
    public int BaseLifespan { get; init; } = 5;

    public QualityLevel QualityFor(int quality) => Quality[Math.Clamp(quality, 1, Quality.Count) - 1];

    public MutationRange MutationFor(string level) => Mutation.TryGetValue(level, out var m) ? m : new MutationRange();

    public double DuplicateXFor(GenomeSlot slot) => DuplicateX.TryGetValue(slot.ToString(), out var x) ? x : 0.1;

    public int SlotsForDepth(int depth) => Math.Min(MaxSlots, BaseSlots + depth * SlotsPerDepth);
}

public sealed class SimBalance
{
    [Tune("Time step", TuneCategory.Safety, Max = 1, Unit = "s", Locked = true, Help = "Simulation time step. Locked: changing it would change every fight's results.")]
    public float Dt { get; init; } = 1f / 60f;

    [Tune("Arena width", TuneCategory.Arena, Min = 8, Max = 200, NormalMin = 10, NormalMax = 60, Unit = "m", Help = "Room width. Bigger rooms mean fewer collisions and longer fights.")]
    public float ArenaWidthM { get; init; } = 24;

    [Tune("Arena height", TuneCategory.Arena, Min = 8, Max = 200, NormalMin = 10, NormalMax = 60, Unit = "m", Help = "Room height. Bigger rooms mean fewer collisions and longer fights.")]
    public float ArenaHeightM { get; init; } = 16;

    [Tune("Base speed", TuneCategory.Movement, Max = 100, NormalMin = 1, NormalMax = 25, Unit = "m/s", Help = "Speed of a monster without speed genomes. Swift and Sluggish are % changes on top.")]
    public float DefaultSpeedM { get; init; } = 7;

    [Tune("Base size", TuneCategory.Movement, Min = 0.1, Max = 5, NormalMin = 0.3, NormalMax = 2, Unit = "m", Help = "Body radius of a monster without size genomes. Hulking and Tiny are % changes on top.")]
    public float DefaultRadiusM { get; init; } = 0.9f;

    [Tune("Base health", TuneCategory.Combat, Min = 1, Max = 100_000, NormalMin = 10, NormalMax = 300, Unit = "HP", Help = "Max health of a monster without health genomes. Vitality and Glass body add or remove flat HP on top.")]
    public float DefaultHp { get; init; } = 60;

    [Tune("Base rotation", TuneCategory.Weapons, Max = 3600, NormalMax = 720, Unit = "°/s", Help = "Rotation of every monster. Spinning weapons turn at this plus Spin and Whirling.")]
    public float DefaultRotationDeg { get; init; } = 90;

    [Tune("Body bump damage", TuneCategory.Combat, Max = 1000, NormalMax = 20, Unit = "HP", Help = "Damage a monster's body deals to an enemy it bumps into, before armor. Applies once per pair per bump cooldown.")]
    public float BodyContactDamage { get; init; } = 2;

    [Tune("Body bump cooldown", TuneCategory.Combat, Max = 10, NormalMax = 3, Unit = "s", Help = "Time before the same two bodies can deal bump damage to each other again.")]
    public float BodyContactCooldown { get; init; } = 0.5f;

    [Tune("Speed recovery", TuneCategory.Movement, Max = 60, NormalMax = 10, Unit = "/s", Help = "How quickly a monster returns to its normal speed after bounces, knockback or dashes. Higher = knockback fades faster.")]
    public float SpeedRelaxRate { get; init; } = 2.5f;

    [Tune("Homing strength", TuneCategory.Movement, Max = 20, NormalMax = 6, Unit = "rad/s", Help = "How sharply monsters turn toward the nearest enemy. 0 = they only bounce, and may never meet.")]
    public float SteerRate { get; init; } = 2.0f;

    [Tune("Smallest hit", TuneCategory.Combat, Max = 100, NormalMax = 5, Unit = "HP", Help = "Least damage any hit deals after armor.")]
    public float MinDamage { get; init; } = 0.5f;

    [Tune("Default impact strength", TuneCategory.Abilities, Max = 100, NormalMax = 5, Advanced = true, Help = "Strength sent to actions when the trigger has no impact strength of its own.")]
    public float DefaultStrength { get; init; } = 1;

    [Tune("Proximity trigger cooldown", TuneCategory.Abilities, Min = 0.05, Max = 60, NormalMax = 6, Unit = "s", Help = "Time between two firings of a 'When an enemy comes within X m' trigger.")]
    public float ProximityCooldown { get; init; } = 1.5f;

    [Tune("Most actions per monster per tick", TuneCategory.Safety, Min = 1, Max = 1000, NormalMin = 10, NormalMax = 200, Advanced = true, Help = "Loop guard: above this, the monster is flagged as looping and the rest waits for the next tick.")]
    public int MaxActionsPerOwnerPerTick { get; init; } = 40;

    [Tune("Most events per tick", TuneCategory.Safety, Min = 100, Max = 100_000, NormalMin = 1000, NormalMax = 10_000, Advanced = true, Help = "Loop guard: most events processed in one tick for the whole fight. A hard stop against runaway chains.")]
    public int MaxEventsPerTick { get; init; } = 4000;

    [Tune("Looping ticks before exclusion", TuneCategory.Safety, Min = 1, Max = 600, NormalMax = 30, Advanced = true, Help = "Consecutive looping ticks after which a fight stops and an offspring is excluded from a fusion's results.")]
    public int LoopTicksToExclude { get; init; } = 3;

    [Tune("Projectile speed", TuneCategory.Projectiles, Min = 0.5, Max = 300, NormalMin = 5, NormalMax = 60, Unit = "m/s", Help = "Speed of projectiles. 'All shot speeds' multiplies it.")]
    public float ProjectileSpeedM { get; init; } = 18;

    [Tune("Projectile range", TuneCategory.Projectiles, Min = 0.5, Max = 300, NormalMin = 2, NormalMax = 40, Unit = "m", Help = "Distance a projectile flies before expiring. The Longer range and Short range genomes and 'Trigger range' multiply it.")]
    public float ProjectileRangeM { get; init; } = 14;

    [Tune("Projectile size", TuneCategory.Projectiles, Min = 0.01, Max = 5, NormalMin = 0.05, NormalMax = 1, Unit = "m", Help = "Hit radius of projectiles. Bigger = easier to hit with.")]
    public float ProjectileRadiusM { get; init; } = 0.25f;

    [Tune("Strike reach", TuneCategory.Abilities, Max = 200, NormalMax = 12, Unit = "m", Help = "How far abilities look for an enemy when their trigger gives no target (such as a timer) and their genome sets no range. 'Ability reach' multiplies it.")]
    public float StrikeRangeM { get; init; } = 3;

    [Tune("Default ability area", TuneCategory.Abilities, Max = 200, NormalMax = 10, Unit = "m", Help = "Area radius of abilities whose genome does not set its own. Wide, Narrow and 'Ability area size' multiply it.")]
    public float DefaultRadiusActionM { get; init; } = 3.5f;

    [Tune("Weapon length", TuneCategory.Weapons, Min = 0.1, Max = 50, NormalMin = 0.5, NormalMax = 5, Unit = "m", Help = "Weapon length before appearance and Long weapon. Scales with body size.")]
    public float WeaponBaseLengthM { get; init; } = 1.6f;

    [Tune("Weapon thickness", TuneCategory.Weapons, Min = 0.01, Max = 5, NormalMax = 1, Unit = "m", Help = "How close a body must be to the blade to count as touched.")]
    public float WeaponThicknessM { get; init; } = 0.18f;

    [Tune("Summon health", TuneCategory.Summons, Min = 0.01, Max = 20, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent, Help = "Summon health as a share of its creator's max health. Sturdy summon adds on top.")]
    public float SummonHpPct { get; init; } = 0.3f;

    [Tune("Most summons per trait", TuneCategory.Summons, Min = 1, Max = 100, NormalMax = 12, Help = "Most summons one summon trait keeps alive. The oldest vanishes when exceeded.")]
    public int MaxSummonsPerTrait { get; init; } = 3;

    [Tune("Most summons per monster", TuneCategory.Summons, Min = 1, Max = 200, NormalMax = 40, Advanced = true, Help = "Most summons one monster can have alive across all its traits. Guards against summon chains.")]
    public int MaxSummonsPerOwner { get; init; } = 12;

    [Tune("Most entities in a fight", TuneCategory.Safety, Min = 50, Max = 5000, NormalMin = 100, NormalMax = 1000, Advanced = true, Help = "Monsters, weapons, projectiles, summons and hazards together. Spawns fizzle above it.")]
    public int MaxEntities { get; init; } = 400;

    [Tune("Most visual effects", TuneCategory.Safety, Max = 5000, NormalMax = 1000, Advanced = true, Help = "Most visual effects shown at once in the arena. No effect on results.")]
    public int MaxLiveEffects { get; init; } = 300;
}

public sealed class ScoringBalance
{
    [Tune("Healing value", TuneCategory.Scoring, Max = 100, NormalMax = 5, Unit = "pts/HP", Help = "Fight score: points per HP healed on allies. Healing itself counts 'Self-healing share' of this.")]
    public double HealWeight { get; init; } = 1.0;

    [Tune("Self-healing share", TuneCategory.Scoring, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent, Help = "How much healing yourself counts compared with healing an ally.")]
    public double SelfHealShare { get; init; } = 0.5;

    [Tune("Shield value", TuneCategory.Scoring, Max = 100, NormalMax = 5, Unit = "pts/HP", Help = "Fight score: points per shield point actually gained.")]
    public double ShieldWeight { get; init; } = 0.7;

    [Tune("Kill value", TuneCategory.Scoring, Max = 1000, NormalMax = 60, Unit = "pts", Help = "Fight score: points per kill.")]
    public double KillWeight { get; init; } = 15;

    [Tune("Survival value", TuneCategory.Scoring, Max = 1000, NormalMax = 120, Unit = "pts", Help = "Fight score: points for staying alive the whole fight, scaled by the share of time alive.")]
    public double SurvivalWeight { get; init; } = 30;

    [Tune("Win value", TuneCategory.Scoring, Max = 1000, NormalMax = 100, Unit = "pts", Help = "Fight score: points when the monster's team wins.")]
    public double WinBonus { get; init; } = 20;

    [Tune("Genetic material weight", TuneCategory.Scoring, Max = 10, NormalMax = 1, Help = "Final score = fight score + this x genetic material score. Fight score should stay dominant.")]
    public double MaterialWeight { get; init; } = 0.25;

    [Tune("Genomes counted as material", TuneCategory.Scoring, Max = 1, NormalMax = 0.3, Unit = "%", DisplayScale = TuneAttribute.Percent, Help = "The material score counts the most expensive genomes outside traits: this share of the parents' genome count (6% of 50 genomes = 3).")]
    public double MaterialTopXPerGenome { get; init; } = 0.06;

    [Tune("Test fights per scenario", TuneCategory.Scoring, Min = 1, Max = 50, NormalMax = 8, Help = "Simulated fights per scenario for each offspring. More = fairer scores, slower fusions.")]
    public int RunsPerScenario { get; init; } = 2;

    public string BenchmarkSpeciesId { get; init; } = "training_ball";

    [Tune("Support threshold", TuneCategory.Scoring, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent, Help = "An offspring that is best at Escort counts as Support when at least this share of its performance came from helping allies. Below it, it is a Carry.")]
    public double SupportShareForCarry { get; init; } = 0.25;
}
