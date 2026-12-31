using Chimera.Core.Genomes;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Fills the genome budget (final genome count) with physicals, passives, modifiers and pre-triggers.
/// Forced genomes are placed regardless of budget.
/// </summary>
public sealed class FillStage : IFusionStage
{
    public string Name => "Fill";

    public void Run(OffspringDraft d)
    {
        var budget = (int)Math.Ceiling(d.Parameters.GenomeCountPct * d.ParentGenomeCount);
        var candidates = d.Pool.Where(p => !p.Used && p.Slot is not (GenomeSlot.Trigger or GenomeSlot.Action)).ToList();
        d.Rng.Shuffle(candidates);
        var count = d.ChildGenomeCount;
        foreach (var c in candidates.Where(c => c.Forced))
        {
            if (Place(d, c)) count++;
            else d.ControlFailures.Add($"forced {c.Genome} has no compatible place on this offspring");
        }
        foreach (var c in candidates.Where(c => !c.Forced))
        {
            if (count >= budget) break;
            if (Place(d, c)) count++;
        }
    }

    private static bool Place(OffspringDraft d, PoolGenome c)
    {
        switch (c.Slot)
        {
            case GenomeSlot.Physical:
            case GenomeSlot.Passive:
            {
                // Lists are checked here; conflict groups are resolved by the ConflictStage (doc: one kept at random).
                var level = d.Child.Physicals.Concat(d.Child.Passives);
                if (!level.All(g => Compatibility.ListsCompatible(g.Definition, c.Definition))) return false;
                (c.Slot == GenomeSlot.Physical ? d.Child.Physicals : d.Child.Passives).Add(d.Take(c));
                return true;
            }
            default:
            {
                var traits = d.FlatTraits.Where(t => t.Accepts(c.Definition)).ToList();
                if (traits.Count == 0) return false;
                // Prefer the trait this genome came from when it is on the child.
                var home = traits.FirstOrDefault(t => c.Seed is { } s && d.Origin.TryGetValue(t.Trigger, out var o) && o.Seed == s);
                var trait = home ?? d.Rng.Pick(traits);
                if (c.Slot == GenomeSlot.PreTrigger) trait.PreTriggers.Add(d.Take(c));
                else trait.Modifiers.Add(d.Take(c));
                return true;
            }
        }
    }
}
