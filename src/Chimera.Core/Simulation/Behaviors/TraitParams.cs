namespace Chimera.Core.Simulation.Behaviors;

/// <summary>Trigger tuning assembled from the trigger value and its trigger modifiers.</summary>
public sealed class TriggerParams
{
    public double Value;
    public double IntervalMult = 1;

    // Weapon
    public float WeaponLengthMult = 1;
    public float WeaponExtraSpinDeg;
    public bool WeaponAim;
    public bool WeaponTangible;
    public int WeaponDurability;
    public float Knockback;
    public string Appearance = "stick";

    // Projectile
    public bool ProjAim;
    public float ProjRangeMult = 1;
    public bool ProjWall;
    public bool ProjTimed;
    public bool ProjFriendly;
    public int ProjPierce;
    public int ProjCount = 1;
}

/// <summary>Action tuning assembled from the action value and its action modifiers.</summary>
public sealed class ActionParams
{
    public double Magnitude;
    public float RadiusMult = 1;
    public float RangeMult = 1;
    public float DashTouchDamage;
    public float IgniteDps;
    public float ChillPct;
    public int SummonCapacity;
    public float SummonHpMult = 1;
}
