using System.Globalization;

namespace Chimera.Core.Genomes;

/// <summary>
/// Immutable catalog entry describing a kind of genome. Instances (<see cref="Genome"/>) carry values.
/// See .spec/design/genome-system.md.
/// </summary>
public sealed class GenomeDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = "";
    public required GenomeSlot Slot { get; init; }
    public ValueScale Scale { get; init; } = ValueScale.Amount;
    public double BaseValue { get; init; } = 1;
    public double Min { get; init; } = 0.01;
    public double Max { get; init; } = 1000;

    /// <summary>
    /// Base cost at base value. For pre-triggers this is the base multiplier (D-009);
    /// for frequency modifiers it is the frequency weight (D-008).
    /// </summary>
    public double BaseCost { get; init; }

    /// <summary>Drawbacks have negative cost (design doc §3 "Negative genomes").</summary>
    public bool Drawback { get; init; }

    /// <summary>Actions that harm the monster or its side; the trait drops the trigger base cost.</summary>
    public bool Harmful { get; init; }

    /// <summary>Runtime behaviour key (triggers, pre-triggers, actions, bounce physicals).</summary>
    public string? Behavior { get; init; }

    /// <summary>Generic numeric effect key (physicals, passives, modifiers).</summary>
    public string? Effect { get; init; }

    public IReadOnlySet<string> Tags { get; init; } = new HashSet<string>();
    public string Family { get; init; } = "";
    public string? ConflictGroup { get; init; }
    public string? Opposite { get; init; }
    public bool FreeEligible { get; init; }
    public bool FrequencyModifier { get; init; }
    public IReadOnlyList<ListEntry> Whitelist { get; init; } = [];
    public IReadOnlyList<ListEntry> Blacklist { get; init; } = [];
    public IReadOnlyDictionary<string, string> Params { get; init; } = new Dictionary<string, string>();

    public bool IsChance => Scale == ValueScale.Percent && Tags.Contains("chance");
    public bool LowerIsBetter => Scale == ValueScale.Seconds;
    public bool HasValue => Scale != ValueScale.None;

    /// <summary>Clamps a value into the definition's range; chances never exceed 100 (FR-04).</summary>
    public double Clamp(double value)
    {
        if (!HasValue) return BaseValue;
        var max = IsChance ? Math.Min(Max, 100) : Max;
        return Math.Clamp(value, Min, max);
    }

    /// <summary>Cost ratio ρ: how many "base units" of benefit this value represents.</summary>
    public double Ratio(double value)
    {
        if (!HasValue || BaseValue == 0) return 1;
        return LowerIsBetter ? BaseValue / Math.Max(value, 1e-6) : value / BaseValue;
    }

    /// <summary>Converts a value into "better" space (higher is always better). Timers become activations/minute.</summary>
    public double ToGoodness(double value) => LowerIsBetter ? 60.0 / Math.Max(value, 1e-6) : value;

    public double FromGoodness(double goodness) => LowerIsBetter ? 60.0 / Math.Max(goodness, 1e-6) : goodness;

    public double ParamNumber(string key, double fallback) =>
        Params.TryGetValue(key, out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : fallback;

    public string? ParamString(string key) => Params.TryGetValue(key, out var s) ? s : null;

    public override string ToString() => Id;
}
