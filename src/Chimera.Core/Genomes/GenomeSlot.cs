namespace Chimera.Core.Genomes;

/// <summary>Where a genome fits (design doc §7 "Compatibility").</summary>
public enum GenomeSlot
{
    Physical,
    Passive,
    PreTrigger,
    Trigger,
    Action,
    TriggerModifier,
    ActionModifier,
}

/// <summary>How a genome's value is read. Drives cost ratio and "better" direction.</summary>
public enum ValueScale
{
    /// <summary>A natural amount (damage, hp, meters). Higher is better.</summary>
    Amount,
    /// <summary>A percentage. Chances (tag "chance") are clamped to 100. Higher is better.</summary>
    Percent,
    /// <summary>A duration or interval. Lower is better.</summary>
    Seconds,
    /// <summary>An abstract strength. Higher is better.</summary>
    Intensity,
    /// <summary>No value (e.g. weapon appearance). Cost ratio is always 1.</summary>
    None,
}

public static class GenomeSlotExtensions
{
    public static bool IsTraitPart(this GenomeSlot slot) =>
        slot is GenomeSlot.PreTrigger or GenomeSlot.Trigger or GenomeSlot.Action
            or GenomeSlot.TriggerModifier or GenomeSlot.ActionModifier;

    public static bool IsModifier(this GenomeSlot slot) =>
        slot is GenomeSlot.TriggerModifier or GenomeSlot.ActionModifier;

    public static bool IsMonsterLevel(this GenomeSlot slot) =>
        slot is GenomeSlot.Physical or GenomeSlot.Passive;
}
