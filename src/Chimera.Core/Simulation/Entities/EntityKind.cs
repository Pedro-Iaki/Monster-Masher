namespace Chimera.Core.Simulation.Entities;

/// <summary>One system for bodies (doc §7): kinds differ by their parts, not by type.</summary>
public enum EntityKind
{
    Monster,
    Weapon,
    Projectile,
    Summon,
    /// <summary>Trait-less damaging objects created by actions (needles, pebbles).</summary>
    Hazard,
}
