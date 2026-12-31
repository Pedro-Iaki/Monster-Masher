namespace Chimera.Core.Simulation.Entities;

/// <summary>Derived, static stats of an entity built from physical and passive genomes (plus defaults).</summary>
public sealed class StatBlock
{
    public float MaxHp = 100;
    /// <summary>World units per second.</summary>
    public float Speed;
    /// <summary>World units.</summary>
    public float Radius;
    public float Mass = 1;
    /// <summary>Radians per second.</summary>
    public float SpinRate;
    public float Armor;
    public float Regen;
    public float LifestealPct;
    public float Thorns;
    public float DodgePct;
    public float DamageTakenMult = 1;
    public float Decay;
    /// <summary>Scenario power scaling for weak/strong monsters (damage dealt multiplier).</summary>
    public float DamageMult = 1;
}
