using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion;

/// <summary>A parent genome copied into the fusion pool (value already varied).</summary>
public sealed class PoolGenome(Genome genome, int parent, int originUid)
{
    public Genome Genome { get; } = genome;
    /// <summary>0 = parent A, 1 = parent B.</summary>
    public int Parent { get; } = parent;
    public int OriginUid { get; } = originUid;
    public TraitSeed? Seed { get; set; }
    public bool Used { get; set; }
    public bool Forced { get; set; }

    public GenomeDefinition Definition => Genome.Definition;
    public GenomeSlot Slot => Genome.Slot;
    public override string ToString() => $"{(Parent == 0 ? "A" : "B")}:{Genome}";
}

/// <summary>A parent trait seen as a template for high-integrity inheritance.</summary>
public sealed class TraitSeed
{
    public required int Parent { get; init; }
    public required double OrderKey { get; init; }
    public required Trait Original { get; init; }
    public PoolGenome? Trigger { get; set; }
    public PoolGenome? Action { get; set; }
    public List<PoolGenome> PreTriggers { get; } = [];
    public List<PoolGenome> Modifiers { get; } = [];
    public bool IsSummon => Original.IsSummon;

    /// <summary>Can still be inherited intact: trigger and action exist and are unused.</summary>
    public bool Intact => Trigger is { Used: false } && Action is { Used: false };

    public bool HasForcedCore => Trigger?.Forced == true || Action?.Forced == true;
}
