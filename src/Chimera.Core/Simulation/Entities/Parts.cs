using Chimera.Core.Simulation.Behaviors.Triggers;

namespace Chimera.Core.Simulation.Entities;

/// <summary>Weapon-specific state (doc §3 "Weapon trigger").</summary>
public sealed class WeaponPart
{
    public float Length;
    public float SpinRate;
    public int SpinDirection = 1;
    public bool Aim;
    public bool Tangible;
    /// <summary>0 = indestructible.</summary>
    public int MaxDurability;
    public int Durability;
    public float ReturnCooldown = 4f;
    public float BrokenTimer;
    public float Knockback;
    public string Appearance = "stick";
    public readonly Dictionary<int, float> ClashCooldowns = [];
    public bool Broken => BrokenTimer > 0;
}

/// <summary>Projectile/hazard state (doc §3 "Projectile trigger").</summary>
public sealed class ProjectilePart
{
    /// <summary>Set for trait projectiles: the trigger decides what happens on impact.</summary>
    public ProjectileTrigger? SpawnedBy;
    public float Lifetime;
    public int PierceLeft;
    public readonly HashSet<int> HitIds = [];
    public readonly HashSet<int> PassedIds = [];

    // Direct-hit payload for trait-less hazards (needles, pebbles).
    public float DirectDamage;
    public float DirectBurnDps;
    public float DirectSlowPct;
    /// <summary>Pebbles: seconds until it lands and deals area damage.</summary>
    public float Fuse;
    public float AreaRadius;
}

/// <summary>Summon-specific state (doc §3 "Summon actions").</summary>
public sealed class SummonPart
{
    public required string Template;
    public float Lifetime;
    public int SpawnedByTraitId;
}
