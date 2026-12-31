using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>Applies modifier effect keys to trigger/action parameter bags (composition, not subclassing).</summary>
public static class TraitParamsBuilder
{
    public static (TriggerParams trigger, ActionParams action) Build(Trait trait, double summonPayloadPenalty = 0)
    {
        var tp = new TriggerParams { Value = trait.Trigger.Value };
        var ap = new ActionParams { Magnitude = trait.Action.Value, SummonCapacity = trait.SummonCapacity };
        foreach (var m in trait.Modifiers) Apply(m, tp, ap);
        // Each extra payload slot makes the summon fire less often (D-015); mirrors CostCalculator.TriggerScaling.
        if (trait.IsSummon) tp.IntervalMult *= 1 + summonPayloadPenalty * Math.Max(0, trait.SummonCapacity - 1);
        return (tp, ap);
    }

    private static void Apply(Genome m, TriggerParams tp, ActionParams ap)
    {
        var v = (float)m.Value;
        switch (m.Definition.Effect)
        {
            case EffectKeys.Appearance:
                tp.Appearance = m.Definition.ParamString("shape") ?? "stick";
                tp.WeaponLengthMult *= (float)m.Definition.ParamNumber("length", 1);
                break;
            case EffectKeys.WeaponLengthPct: tp.WeaponLengthMult *= 1 + v / 100f; break;
            case EffectKeys.WeaponSpinDeg: tp.WeaponExtraSpinDeg += v; break;
            case EffectKeys.WeaponAim: tp.WeaponAim = true; break;
            case EffectKeys.WeaponTangible: tp.WeaponTangible = true; break;
            case EffectKeys.WeaponBrittle: tp.WeaponDurability = Math.Max(1, (int)Math.Round(3 / Math.Max(v, 0.1f))); break;
            case EffectKeys.Knockback: tp.Knockback += v; break;
            case EffectKeys.ProjAim: tp.ProjAim = true; break;
            case EffectKeys.ProjRangePct: tp.ProjRangeMult *= 1 + v / 100f; break;
            case EffectKeys.ProjRangePctDown: tp.ProjRangeMult *= MathF.Max(0.2f, 1 - v / 100f); break;
            case EffectKeys.ProjWall: tp.ProjWall = true; break;
            case EffectKeys.ProjTimed: tp.ProjTimed = true; break;
            case EffectKeys.ProjFriendly: tp.ProjFriendly = true; break;
            case EffectKeys.ProjPierce: tp.ProjPierce += (int)Math.Round(v); break;
            case EffectKeys.ProjMultishot: tp.ProjCount += Math.Max(1, (int)Math.Round(v)); break;
            case EffectKeys.IntervalPct: tp.IntervalMult *= Math.Max(0.2, 1 - v / 100.0); break;
            case EffectKeys.ActionRadiusPct: ap.RadiusMult *= 1 + v / 100f; break;
            case EffectKeys.ActionRadiusPctDown: ap.RadiusMult *= MathF.Max(0.2f, 1 - v / 100f); break;
            case EffectKeys.ActionRangePct: ap.RangeMult *= 1 + v / 100f; break;
            case EffectKeys.ActionRangePctDown: ap.RangeMult *= MathF.Max(0.2f, 1 - v / 100f); break;
            case EffectKeys.DashTouchDamage: ap.DashTouchDamage += v; break;
            case EffectKeys.Ignite: ap.IgniteDps += v; break;
            case EffectKeys.Chill: ap.ChillPct = MathF.Max(ap.ChillPct, v); break;
            case EffectKeys.PotencyPct: ap.Magnitude *= 1 + v / 100.0; break;
            case EffectKeys.SummonCapacity: break; // already in Trait.SummonCapacity
            case EffectKeys.SummonHpPct: ap.SummonHpMult *= 1 + v / 100f; break;
        }
    }
}
