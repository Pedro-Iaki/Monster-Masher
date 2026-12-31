namespace Chimera.Core.Simulation.Behaviors;

/// <summary>
/// Generic numeric effect keys used by physicals, passives and modifiers (decision D-003).
/// Physical/passive keys are applied by StatBlockBuilder; modifier keys by TraitParamsBuilder.
/// </summary>
public static class EffectKeys
{
    // Physical / passive
    public const string SpeedPct = "speed_pct";
    public const string SpeedPctDown = "speed_pct_down";
    public const string RadiusPct = "radius_pct";
    public const string RadiusPctDown = "radius_pct_down";
    public const string MassPct = "mass_pct";
    public const string SpinDeg = "spin_deg";
    public const string MaxHp = "max_hp";
    public const string MaxHpDown = "max_hp_down";
    public const string Armor = "armor";
    public const string Regen = "regen";
    public const string LifestealPct = "lifesteal_pct";
    public const string Thorns = "thorns";
    public const string DodgePct = "dodge_pct";
    public const string DamageTakenPct = "damage_taken_pct";
    public const string Decay = "decay";
    public const string Bounce = "bounce";

    // Trigger modifiers
    public const string Appearance = "appearance";
    public const string WeaponLengthPct = "weapon_length_pct";
    public const string WeaponSpinDeg = "weapon_spin_deg";
    public const string WeaponAim = "weapon_aim";
    public const string WeaponTangible = "weapon_tangible";
    public const string WeaponBrittle = "weapon_brittle";
    public const string Knockback = "knockback";
    public const string ProjAim = "proj_aim";
    public const string ProjRangePct = "proj_range_pct";
    public const string ProjRangePctDown = "proj_range_pct_down";
    public const string ProjWall = "proj_wall";
    public const string ProjTimed = "proj_timed";
    public const string ProjFriendly = "proj_friendly";
    public const string ProjPierce = "proj_pierce";
    public const string ProjMultishot = "proj_multishot";
    public const string IntervalPct = "interval_pct";

    // Action modifiers
    public const string ActionRadiusPct = "action_radius_pct";
    public const string ActionRadiusPctDown = "action_radius_pct_down";
    public const string ActionRangePct = "action_range_pct";
    public const string ActionRangePctDown = "action_range_pct_down";
    public const string DashTouchDamage = "dash_touch_damage";
    public const string Ignite = "ignite";
    public const string Chill = "chill";
    public const string PotencyPct = "potency_pct";
    public const string SummonCapacity = Traits.Trait.SummonCapacityEffect;
    public const string SummonHpPct = "summon_hp_pct";

    public static readonly IReadOnlySet<string> All = typeof(EffectKeys)
        .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet();
}
