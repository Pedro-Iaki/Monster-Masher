using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion.Stages;

/// <summary>Nests summon payloads, assigns uids and validates every invariant (FR-03..06).</summary>
public sealed class FinalizeStage : IFusionStage
{
    public string Name => "Finalize";

    public void Run(OffspringDraft d)
    {
        d.Child.Traits.Clear();
        d.Child.Traits.AddRange(TraitSequence.Nest(d.FlatTraits));
        d.Child.FusionDepth = d.Depth;
        d.Child.ReassignUids();
        d.Problems.AddRange(d.Child.Validate(d.Slots));
        if (d.Child.Traits.Count == 0 && d.Seeds.Count > 0) d.Problems.Add("no traits");
        foreach (var pg in d.Pool.Where(p => p.Forced && !p.Used && p.Slot is GenomeSlot.Trigger or GenomeSlot.Action))
            d.ControlFailures.Add($"forced {pg.Genome} found no compatible partner");
        foreach (var f in d.ControlFailures) d.Note("control: " + f);
    }
}
