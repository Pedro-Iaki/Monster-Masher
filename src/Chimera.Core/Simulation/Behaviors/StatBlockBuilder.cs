using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Behaviors.Bounce;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>Limits on what stacked genomes can do to a monster's stats.</summary>
[TuneGroup("stats")]
public sealed class StatTuning
{
    [Tune("Highest Evasive dodge", TuneCategory.Combat, Max = 100, Unit = "%", Editor = TuneEditor.Percent,
        Help = "Cap on the dodge chance a monster gets from Evasive genomes alone. 'Highest dodge chance' caps the total, including the Evade ability.")]
    public float MaxPassiveDodgePct { get; init; } = 75;

    [Tune("Lowest max health", TuneCategory.Combat, Min = 1, Max = 100_000, NormalMax = 100, Unit = "HP", Advanced = true, Help = "Max health never drops below this, however many Glass body genomes a monster has.")]
    public float MinMaxHp { get; init; } = 10;
}

/// <summary>Builds <see cref="StatBlock"/>s from physical/passive genomes on top of defaults (doc §3 "Physical genome").</summary>
public static class StatBlockBuilder
{
    /// <summary>Size genomes never grow a body past this multiple of the base size.</summary>
    public const float MaxRadiusFactor = 3f;

    public static StatBlock Build(IEnumerable<Genome> genomes, ContentDatabase content, out BounceBehavior bounce)
    {
        var b = content.Balance.Sim;
        var tuning = content.Tuning.Get<StatTuning>();
        var s = new StatBlock
        {
            MaxHp = b.DefaultHp,
            Speed = MathUtil.M(b.DefaultSpeedM),
            Radius = MathUtil.M(b.DefaultRadiusM),
            Mass = 1,
            SpinRate = b.DefaultRotationDeg * MathF.PI / 180f,
        };
        float speedPct = 0, radiusPct = 0, massPct = 0;
        bounce = ElasticBounce.Instance;
        foreach (var g in genomes)
        {
            var v = (float)g.Value;
            switch (g.Definition.Effect)
            {
                case EffectKeys.SpeedPct: speedPct += v; break;
                case EffectKeys.SpeedPctDown: speedPct -= v; break;
                case EffectKeys.RadiusPct: radiusPct += v; break;
                case EffectKeys.RadiusPctDown: radiusPct -= v; break;
                case EffectKeys.MassPct: massPct += v; break;
                case EffectKeys.SpinDeg: s.SpinRate += v * MathF.PI / 180f; break;
                case EffectKeys.MaxHp: s.MaxHp += v; break;
                case EffectKeys.MaxHpDown: s.MaxHp -= v; break;
                case EffectKeys.Armor: s.Armor += v; break;
                case EffectKeys.Regen: s.Regen += v; break;
                case EffectKeys.LifestealPct: s.LifestealPct += v; break;
                case EffectKeys.Thorns: s.Thorns += v; break;
                case EffectKeys.DodgePct: s.DodgePct += v; break;
                case EffectKeys.DamageTakenPct: s.DamageTakenMult += v / 100f; break;
                case EffectKeys.Decay: s.Decay += v; break;
                case EffectKeys.Bounce:
                    bounce = BehaviorRegistry.CreateBounce(g);
                    break;
            }
        }
        s.Speed *= MathF.Max(0.15f, 1 + speedPct / 100f);
        s.Radius *= Math.Clamp(1 + radiusPct / 100f, 0.4f, MaxRadiusFactor);
        // Bigger bodies are heavier; explicit mass genomes stack on top.
        s.Mass = MathF.Max(0.2f, (1 + radiusPct / 100f) * (1 + massPct / 100f));
        s.MaxHp = MathF.Max(tuning.MinMaxHp, s.MaxHp);
        s.DodgePct = Math.Clamp(s.DodgePct, 0, tuning.MaxPassiveDodgePct);
        return s;
    }
}
