using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Traits;

namespace Chimera.Core.Economy;

/// <summary>
/// Genome cost, trait cost and chimeric level (doc §5). Formulas: .spec/design/genome-system.md §4.
/// </summary>
public sealed class CostCalculator(FusionBalance balance)
{
    /// <summary>Cost of a genome standing on its own (outside trait math).</summary>
    public double GenomeCost(Genome g)
    {
        if (g.IsFree || g.Definition.BaseCost == 0) return 0;
        var d = g.Definition;
        if (d.Slot == GenomeSlot.PreTrigger || d.FrequencyModifier) return 0; // expressed through trait math
        var sign = d.Drawback || d.Harmful ? -1 : 1;
        if (d.Slot == GenomeSlot.Trigger) return d.BaseCost * g.Ratio; // doc table: 0.6 / 6 / 60
        return sign * d.BaseCost * g.Ratio;
    }

    /// <summary>Trigger scaling: ρ(trigger) × frequency modifiers × summon cooldown factor.</summary>
    public double TriggerScaling(Trait t)
    {
        var scaling = t.Trigger.Ratio;
        foreach (var m in t.Modifiers.Where(m => m.Definition.FrequencyModifier))
            scaling *= 1 + m.Definition.BaseCost * m.Ratio;
        if (t.IsSummon)
            scaling /= 1 + balance.SummonPayloadPenalty * Math.Max(0, t.SummonCapacity - 1);
        return scaling;
    }

    /// <summary>Pre-trigger multiplier = baseMultiplier ^ rarity (D-009).</summary>
    public double PreTriggerMultiplier(Genome p)
    {
        var rarity = 1.0 / Math.Max(p.Ratio, 1e-6);
        var m = Math.Pow(p.Definition.BaseCost, rarity);
        return Math.Clamp(m, balance.PreTriggerMultMin, balance.PreTriggerMultMax);
    }

    public double TraitCost(Trait t)
    {
        var additive = GenomeCost(t.Action) + t.Modifiers.Where(m => !m.Definition.FrequencyModifier).Sum(GenomeCost);
        var pre = t.PreTriggers.Aggregate(1.0, (acc, p) => acc * PreTriggerMultiplier(p));
        var trigger = t.Action.Definition.Harmful ? 0 : t.Trigger.Definition.BaseCost;
        return (trigger + additive) * TriggerScaling(t) * pre;
    }

    /// <summary>Σ non-free physical/passive costs + Σ trait costs incl. summon payloads (doc §5).</summary>
    public double ChimericLevel(MonsterBlueprint bp) =>
        bp.Physicals.Concat(bp.Passives).Sum(GenomeCost) + bp.AllTraits.Sum(TraitCost);

    public int TraitSlots(int fusionDepth) => balance.SlotsForDepth(fusionDepth);
}
