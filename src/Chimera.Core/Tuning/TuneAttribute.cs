using System.Runtime.CompilerServices;

namespace Chimera.Core.Tuning;

/// <summary>Where a tunable value appears in the balance editor: what a designer is thinking about, not which class holds it.</summary>
public enum TuneCategory { Movement, Combat, Projectiles, Weapons, Abilities, Summons, Arena, Fusion, Scoring, Genomes, Species, Scenarios, Report, Safety }

/// <summary>Which editor suits a value. <see cref="Auto"/> picks one from the value's type and unit.</summary>
public enum TuneEditor { Auto, Slider, Multiplier, Percent, Angle, Toggle, Choice }

/// <summary>Position of a value inside a band (a set of limits edited together).</summary>
public enum BandPart { None, Low, Middle, High }

/// <summary>
/// Marks a value as tunable from balance profiles and describes it for designers (FR-66, D-049). This is the
/// only registration a value needs: <c>Chimera.Balance</c> finds it by reflection, and Core never reads it.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class TuneAttribute(string name, TuneCategory category, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0) : Attribute
{
    public string Name { get; } = name;
    public TuneCategory Category { get; } = category;
    /// <summary>Source position of the value ("DamageSystem.cs:13"), filled in by the compiler.</summary>
    public string Location { get; } = $"{Path.GetFileName(file)}:{line}";

    /// <summary>Tooltip: what the value changes, what 0/1 mean, and how it interacts with related values.</summary>
    public string Help { get; init; } = "";

    /// <summary>Hard range, in stored units: values outside it are refused (D-053).</summary>
    public double Min { get; init; }
    public double Max { get; init; } = double.NaN;

    /// <summary>Span of the slider. Values outside it but inside the hard range are allowed and marked as unusual.</summary>
    public double NormalMin { get; init; } = double.NaN;
    public double NormalMax { get; init; } = double.NaN;

    public string Unit { get; init; } = "";
    /// <summary>Shown value = stored value x this (100 for shares shown as %, 180/pi for radians shown as degrees).</summary>
    public double DisplayScale { get; init; } = 1;
    /// <summary>Rounding step in stored units. 0 = chosen from the slider span.</summary>
    public double Step { get; init; }
    public TuneEditor Editor { get; init; }

    /// <summary>Values of the same class that share this name are edited as one band and must stay in order.</summary>
    public string? Band { get; init; }
    public BandPart Part { get; init; }

    /// <summary>Hidden until "Show advanced" is on.</summary>
    public bool Advanced { get; init; }
    /// <summary>Never editable (it would break determinism or units).</summary>
    public bool Locked { get; init; }

    /// <summary>Factor for shares stored as 0..1 and shown as a percentage.</summary>
    public const double Percent = 100;
    /// <summary>Factor for angles stored in radians and shown in degrees.</summary>
    public const double Degrees = 180 / Math.PI;
}

/// <summary>Describes one numeric key of a free-form parameter dictionary (genome "params").</summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public sealed class TuneKeyAttribute(string key, string name, TuneCategory category, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    : TuneAttribute(name, category, file, line)
{
    public string Key { get; } = key;
}

/// <summary>
/// Marks a class of tunable values that live beside the code that uses them (D-050). The class needs a public
/// parameterless constructor and init-only properties; each content database carries its own instance.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class TuneGroupAttribute(string id) : Attribute
{
    /// <summary>Path segment: <c>code.{id}.{property}</c>.</summary>
    public string Id { get; } = id;
}
