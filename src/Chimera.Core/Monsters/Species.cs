namespace Chimera.Core.Monsters;

public enum SpeciesRole
{
    /// <summary>Normal handmade base monster, usable as fusion material and scenario opponent.</summary>
    Standard,
    /// <summary>Baseline for scenario score normalisation (D-022).</summary>
    Benchmark,
    /// <summary>Developer test monster (e.g. deliberate loops). Not used as opponent.</summary>
    Dev,
}

/// <summary>A handmade base monster. <see cref="Template"/> is cloned whenever a copy is needed.</summary>
public sealed class Species
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = "";
    public SpeciesRole Role { get; init; } = SpeciesRole.Standard;
    public required MonsterBlueprint Template { get; init; }

    /// <summary>A fresh copy of this base monster with a new identity.</summary>
    public MonsterBlueprint CreateCopy()
    {
        var bp = Template.DeepClone(newIdentity: true);
        bp.ReassignUids();
        return bp;
    }
}
