namespace Chimera.Core.Simulation.Combat;

/// <summary>Per-monster performance record (doc §2 "Stats at the end"). Attributed to the root owner.</summary>
public sealed class CombatStats
{
    public float DamageDealt { get; set; }
    public float DamageTaken { get; set; }
    public float HealingSelf { get; set; }
    public float HealingAllies { get; set; }
    public float ShieldGiven { get; set; }
    public int Kills { get; set; }
    public int Activations { get; set; }
    public int ProjectilesFired { get; set; }
    public int Summons { get; set; }
    public float TimeAlive { get; set; }
    public bool Died { get; set; }
    public int SuppressedActions { get; set; }
    public int LoopTicks { get; set; }
    public int ConsecutiveLoopTicks { get; set; }
    public int MaxConsecutiveLoopTicks { get; set; }

    public float HealingDone => HealingSelf + HealingAllies;
}
