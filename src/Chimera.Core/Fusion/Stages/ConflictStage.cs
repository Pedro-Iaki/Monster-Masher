using Chimera.Core.Genomes;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// "Genomes that cannot work together" (doc §4): when the offspring has two of a conflict group (e.g. two
/// bounce types, or an opposite pair) one is kept at random and the other becomes a leftover.
/// </summary>
public sealed class ConflictStage : IFusionStage
{
    public string Name => "Conflicts";

    public void Run(OffspringDraft d)
    {
        var all = d.Child.Physicals.Concat(d.Child.Passives).ToList();
        foreach (var group in all.Where(g => g.Definition.ConflictGroup is not null).GroupBy(g => g.Definition.ConflictGroup).Where(g => g.Count() > 1))
        {
            var members = group.ToList();
            var forced = members.Where(m => d.Origin.TryGetValue(m, out var o) && o.Forced).ToList();
            var keep = forced.Count > 0 ? d.Rng.Pick(forced) : d.Rng.Pick(members);
            foreach (var loser in members.Where(m => !ReferenceEquals(m, keep)))
            {
                d.Child.Physicals.Remove(loser);
                d.Child.Passives.Remove(loser);
                d.Release(loser);
                d.Note($"conflict: kept {keep}, {loser} became a leftover");
            }
        }
    }
}
