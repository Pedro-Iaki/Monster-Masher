using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Copies both parents' genomes into the gene pool with 85–115% value variation (D-021), applies
/// degrees of control and free-genome priority, and records parent traits as seeds.
/// </summary>
public sealed class PoolStage : IFusionStage
{
    public string Name => "Gene pool";

    public void Run(OffspringDraft d)
    {
        var controls = d.Parameters.Controls.Take(d.Parameters.DegreesOfControl).ToList();
        for (var parent = 0; parent < 2; parent++)
        {
            var bp = d.Parent(parent);
            PoolGenome? Add(Genome g)
            {
                var pick = controls.FirstOrDefault(c => c.ParentId == bp.Id && c.GenomeUid == g.Uid);
                if (pick is { Include: false }) { d.Note($"excluded {g}"); return null; }
                if (!Compatibility.AllowedByFree(g.Definition, d.Child.FreeGenomes)) { d.Note($"{g.Id} blocked by a free genome"); return null; }
                var copy = new Genome(g.Definition, Vary(d, g));
                var pg = new PoolGenome(copy, parent, g.Uid) { Forced = pick is { Include: true } };
                d.Pool.Add(pg);
                return pg;
            }

            foreach (var g in bp.Physicals.Concat(bp.Passives)) Add(g);

            var flat = TraitSequence.Flatten(bp.Traits).ToList();
            for (var i = 0; i < flat.Count; i++)
            {
                var t = flat[i];
                var seed = new TraitSeed { Parent = parent, OrderKey = (i + 0.5) / flat.Count, Original = t };
                seed.Trigger = Add(t.Trigger);
                seed.Action = Add(t.Action);
                foreach (var p in t.PreTriggers) if (Add(p) is { } pg) seed.PreTriggers.Add(pg);
                foreach (var m in t.Modifiers) if (Add(m) is { } pg) seed.Modifiers.Add(pg);
                foreach (var pg in new[] { seed.Trigger, seed.Action }.Concat(seed.PreTriggers).Concat(seed.Modifiers))
                    if (pg is not null) pg.Seed = seed;
                d.Seeds.Add(seed);
            }
        }
    }

    private static double Vary(OffspringDraft d, Genome g)
    {
        if (!g.Definition.HasValue) return g.Value;
        var factor = d.Rng.Range(d.Balance.ValueVariationMin, d.Balance.ValueVariationMax);
        return g.Value * factor;
    }
}
