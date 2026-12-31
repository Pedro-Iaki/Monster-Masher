namespace Chimera.Core.Genomes;

/// <summary>A genome instance: a definition plus a value. Mutable only during fusion.</summary>
public sealed class Genome
{
    public Genome(GenomeDefinition definition, double? value = null, bool isFree = false)
    {
        Definition = definition;
        Value = definition.Clamp(value ?? definition.BaseValue);
        IsFree = isFree;
    }

    public GenomeDefinition Definition { get; private set; }
    public double Value { get; private set; }

    /// <summary>Free genomes cost nothing and are immune to variation/mutation (doc §6).</summary>
    public bool IsFree { get; init; }

    /// <summary>Unique within a blueprint; used by degrees of control and leftover bookkeeping.</summary>
    public int Uid { get; set; }

    public string Id => Definition.Id;
    public GenomeSlot Slot => Definition.Slot;
    public double Ratio => Definition.Ratio(Value);

    public void SetValue(double value) => Value = Definition.Clamp(value);

    /// <summary>Free genomes may grow past the definition maximum (doc §6: "values can keep growing").</summary>
    public void SetValueUnbounded(double value) => Value = Math.Max(Definition.Min, Definition.IsChance ? Math.Min(100, value) : value);

    /// <summary>Swaps the definition (mutation / opposite merge) keeping the given value.</summary>
    public void Redefine(GenomeDefinition definition, double value)
    {
        Definition = definition;
        Value = definition.Clamp(value);
    }

    public Genome Clone(bool? isFree = null) => new(Definition, Value, isFree ?? IsFree) { Uid = Uid };

    public override string ToString() => Definition.HasValue ? $"{Id}({Value:0.##})" : Id;
}
