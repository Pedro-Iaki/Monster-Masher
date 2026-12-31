using Chimera.Core.Genomes;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Doc §6 "Free genomes": union of both parents; same id summed; incompatible pairs mutate one side into
/// another free genome; over the limit a random one is erased. Runs first so the pool can respect priority.
/// </summary>
public sealed class FreeGenomeStage : IFusionStage
{
    public string Name => "Free genomes";

    public void Run(OffspringDraft d)
    {
        var merged = new List<Genome>();
        foreach (var g in d.ParentA.FreeGenomes.Concat(d.ParentB.FreeGenomes))
        {
            var same = merged.FirstOrDefault(m => m.Id == g.Id);
            if (same is not null)
            {
                same.SetValueUnbounded(same.Value + g.Value); // full value, 10 + 10 = 20, no max
                d.Note($"free {g.Id} stacked to {same.Value:0.##}");
            }
            else
            {
                var copy = new Genome(g.Definition, null, isFree: true);
                copy.SetValueUnbounded(g.Value);
                merged.Add(copy);
            }
        }

        // Resolve incompatible pairs by mutating one side into another compatible free-eligible genome.
        for (var i = 0; i < merged.Count; i++)
        for (var j = i + 1; j < merged.Count; j++)
        {
            if (Compatibility.Compatible(merged[i].Definition, merged[j].Definition)) continue;
            var victimIndex = d.Rng.Chance(0.5) ? i : j;
            var victim = merged[victimIndex];
            var others = merged.Where((_, k) => k != victimIndex).ToList();
            var candidates = d.Catalog.FreeEligible
                .Where(c => others.All(o => o.Id != c.Id && Compatibility.Compatible(c, o.Definition)))
                .ToList();
            if (candidates.Count == 0)
            {
                merged.RemoveAt(victimIndex);
                d.Note($"free {victim.Id} erased (no compatible replacement)");
            }
            else
            {
                var pick = d.Rng.Pick(candidates);
                d.Note($"free {victim.Id} mutated into {pick.Id} (conflict)");
                merged[victimIndex] = new Genome(pick, pick.BaseValue, isFree: true);
            }
            i = -1; // restart: the replacement must be checked against everyone
            break;
        }

        while (merged.Count > d.Balance.FreeGenomeLimit)
        {
            var k = d.Rng.Int(merged.Count);
            d.Note($"free {merged[k].Id} erased (limit {d.Balance.FreeGenomeLimit})");
            merged.RemoveAt(k);
        }
        d.Child.FreeGenomes.AddRange(merged);
    }
}
