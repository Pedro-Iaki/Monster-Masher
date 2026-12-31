using Chimera.Core.Genomes;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Doc §4 "Duplicate genomes": leftovers that match a kept genome strengthen it
/// (best + X% × lowest; opposites averaged first). Drawback leftovers and unmatched leftovers are discarded.
/// </summary>
public sealed class LeftoverStage : IFusionStage
{
    public string Name => "Leftovers";

    public void Run(OffspringDraft d)
    {
        var leftovers = d.Pool.Where(p => !p.Used).ToList();
        d.Rng.Shuffle(leftovers);
        var kept = d.ChildGenomes.ToList(); // free genomes are not in this list: they cannot be strengthened
        foreach (var l in leftovers)
        {
            if (l.Definition.Drawback) continue;
            var matches = kept.Where(k => k.Id == l.Definition.Id || k.Id == l.Definition.Opposite).ToList();
            if (matches.Count == 0) continue;
            var target = d.Rng.Pick(matches);
            var before = target.ToString();
            var x = d.Balance.DuplicateXFor(target.Slot);
            if (target.Id == l.Definition.Id) MergeSame(target, l.Genome.Value, x);
            else MergeOpposite(d, target, l.Genome, x);
            d.Note($"leftover {l.Genome} strengthened {before} -> {target}");
        }
    }

    /// <summary>result = best + X × lowest, in "better" space (timers as activations per minute).</summary>
    public static void MergeSame(Genome target, double leftoverValue, double x)
    {
        var def = target.Definition;
        if (!def.HasValue) return;
        var a = def.ToGoodness(target.Value);
        var b = def.ToGoodness(leftoverValue);
        var result = Math.Max(a, b) + x * Math.Min(a, b);
        target.SetValue(def.FromGoodness(result));
    }

    /// <summary>Opposite values: average the signed values, then add X × the biggest magnitude.</summary>
    public static void MergeOpposite(OffspringDraft d, Genome target, Genome leftover, double x) =>
        MergeOpposite(target, leftover, x, d.Catalog);

    public static void MergeOpposite(Genome target, Genome leftover, double x, GenomeCatalog catalog)
    {
        double Signed(Genome g) => g.Definition.Drawback ? -g.Value : g.Value;
        var a = Signed(target);
        var b = Signed(leftover);
        var avg = (a + b) / 2;
        var result = avg + x * Math.Max(Math.Abs(a), Math.Abs(b));
        var positive = target.Definition.Drawback ? catalog.OppositeOf(target.Definition)! : target.Definition;
        var negative = catalog.OppositeOf(positive)!;
        if (result >= 0) target.Redefine(positive, result);
        else target.Redefine(negative, -result);
    }
}
