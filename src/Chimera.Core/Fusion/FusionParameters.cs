using Chimera.Core.Monsters;

namespace Chimera.Core.Fusion;

public enum MutationLevel { None, Low, Medium, High, Extreme }

/// <summary>A degree of control: force one parent genome in or out (doc §4 "Parameters").</summary>
public sealed record ControlPick(Guid ParentId, int GenomeUid, bool Include);

/// <summary>The six fusion parameters of doc §4. Defaults are the sandbox defaults (D-018, D-025).</summary>
public sealed record FusionParameters
{
    /// <summary>Final genome count as a share of both parents' genomes, [min .. 1].</summary>
    public double GenomeCountPct { get; init; } = 0.7;
    /// <summary>1..5, see balance quality table.</summary>
    public int Quality { get; init; } = 3;
    public int DegreesOfControl { get; init; } = 2;
    public IReadOnlyList<ControlPick> Controls { get; init; } = [];
    public MutationLevel Mutation { get; init; } = MutationLevel.Low;
    /// <summary>0..1: how much of the parents' trait structures survive.</summary>
    public double Integrity { get; init; } = 0.6;
    /// <summary>1..5 alternatives offered to the player.</summary>
    public int OffspringChoices { get; init; } = 3;
}

public sealed record FusionRequest(MonsterBlueprint ParentA, MonsterBlueprint ParentB, FusionParameters Parameters, ulong Seed);
