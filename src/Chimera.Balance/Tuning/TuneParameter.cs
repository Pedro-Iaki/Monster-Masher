using System.Globalization;
using Chimera.Core.Tuning;

namespace Chimera.Balance.Tuning;

/// <summary>Where a parameter's default is defined.</summary>
public enum TuneSource { Balance, Content, Code }

/// <summary>Result of checking a value against a parameter's ranges (D-053).</summary>
public enum TuneCheck { Ok, Unusual, Refused }

/// <summary>One tunable value found by <see cref="TuneCatalog"/>, with everything an editor needs to show it.</summary>
public sealed record TuneParameter
{
    /// <summary>Stable id used in profiles, e.g. <c>sim.defaultHp</c> or <c>species.minotaur.passives.vitality</c>.</summary>
    public required string Path { get; init; }
    public required string Name { get; init; }
    public string Help { get; init; } = "";
    public required TuneCategory Category { get; init; }
    public required TuneSource Source { get; init; }
    /// <summary>File (and line, for code) that holds the default.</summary>
    public required string Location { get; init; }
    public required TuneKind Kind { get; init; }
    public required TuneEditor Editor { get; init; }
    public required TuneValue Default { get; init; }

    public double Min { get; init; }
    public double Max { get; init; }
    public double NormalMin { get; init; }
    public double NormalMax { get; init; }
    public double Step { get; init; }
    public string Unit { get; init; } = "";
    public double DisplayScale { get; init; } = 1;
    public bool Advanced { get; init; }
    public IReadOnlyList<string> Options { get; init; } = [];

    /// <summary>The item this value belongs to (a genome, species or scenario); empty for global values.</summary>
    public string Item { get; init; } = "";
    /// <summary>Heading inside the item, e.g. the trait it belongs to.</summary>
    public string Section { get; init; } = "";

    /// <summary>Unique key shared by the values of one band.</summary>
    public string? Band { get; init; }
    public BandPart Part { get; init; }

    /// <summary>Set for cells of a small table: the table's path and name, and the cell's row and column.</summary>
    public string? Table { get; init; }
    public string TableName { get; init; } = "";
    public string TableHelp { get; init; } = "";
    public string Row { get; init; } = "";
    public string Column { get; init; } = "";

    /// <summary>Steps from the content root to the value: object keys and array indices.</summary>
    internal IReadOnlyList<object> Pointer { get; init; } = [];

    /// <summary>Name that makes sense outside its list: "Minotaur: Vitality", "Mutation, Low: Typical".</summary>
    public string FullName => Table is not null ? $"{TableName}, {Row}{(Column.Length > 0 ? ": " + Column : "")}"
        : Item.Length > 0 ? $"{Item}: {Name}" : Name;

    public bool IsNumeric => Kind is TuneKind.Number or TuneKind.Integer;

    public TuneCheck Check(TuneValue value)
    {
        if (!value.Matches(Kind)) return TuneCheck.Refused;
        if (Kind == TuneKind.Choice) return Options.Contains(value.Option!) ? TuneCheck.Ok : TuneCheck.Refused;
        if (Kind == TuneKind.Toggle) return TuneCheck.Ok;
        // A default outside its own range is a content choice, not a user mistake.
        if (value.Same(Default)) return TuneCheck.Ok;
        var slack = 1e-9 * Math.Max(1, Math.Abs(Max));
        if (!double.IsFinite(value.Number) || value.Number < Min - slack || value.Number > Max + slack) return TuneCheck.Refused;
        return value.Number < NormalMin - slack || value.Number > NormalMax + slack ? TuneCheck.Unusual : TuneCheck.Ok;
    }

    /// <summary>Why a value is refused, in the parameter's own units.</summary>
    public string RangeMessage => Kind switch
    {
        TuneKind.Choice => "Must be one of: " + string.Join(", ", Options.Select(Humanize)),
        TuneKind.Toggle => "Must be on or off",
        _ => $"Must be {Span(Min, Max)}",
    };

    public string Span(double low, double high) => $"{(Editor == TuneEditor.Multiplier ? "x" : "")}{Shown(low)} to {Format(high)}";

    /// <summary>Rounds away conversion noise and applies whole numbers.</summary>
    public TuneValue Clean(TuneValue value) =>
        !IsNumeric || !double.IsFinite(value.Number) ? value : Kind == TuneKind.Integer ? Math.Round(value.Number) : Math.Round(value.Number, 8);

    /// <summary>Snaps a dragged value to the step and keeps it inside the hard range.</summary>
    public double Snap(double value) => Math.Clamp(Clean(Math.Round(value / Step) * Step).Number, Min, Max);

    /// <summary>Designer text: "1.5 m/s", "40%", "x2", "On", "Crowd controller".</summary>
    public string Format(TuneValue value) => Kind switch
    {
        TuneKind.Toggle => value.Flag == true ? "On" : "Off",
        TuneKind.Choice => Humanize(value.Option ?? ""),
        _ => Editor == TuneEditor.Multiplier ? "x" + Shown(value.Number) : Shown(value.Number) + UnitSuffix,
    };

    public string UnitSuffix => Unit.Length == 0 ? "" : Unit[0] is '%' or '°' ? Unit : " " + Unit;

    /// <summary>Change from the default: "+50%", "+3", "changed". Empty when equal.</summary>
    public string FormatDelta(TuneValue value)
    {
        if (value.Same(Default)) return "";
        if (!IsNumeric) return "was " + Format(Default);
        var delta = value.Number - Default.Number;
        // A percentage of a percentage misleads, and a share of zero does not exist: show the plain difference.
        if (Unit == "%" || Default.Number == 0) return Signed(delta * DisplayScale) + (Unit == "%" ? " pts" : UnitSuffix);
        return Signed(delta / Math.Abs(Default.Number) * 100, "0") + "%";
    }

    /// <summary>Reads what a designer typed. Units, "x" and "%" are optional; a comma works as decimal point.</summary>
    public bool TryRead(string text, out TuneValue value, out string error)
    {
        value = Default;
        error = "";
        var t = text.Trim().Replace("deg", "°");
        if (Unit.Length > 0 && t.EndsWith(Unit, StringComparison.OrdinalIgnoreCase)) t = t[..^Unit.Length].TrimEnd();
        t = t.TrimStart('x', 'X').Trim();
        if (!t.Contains('.')) t = t.Replace(',', '.');
        if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var shown))
        {
            error = $"'{text}' is not a number.";
            return false;
        }
        value = Clean(shown / DisplayScale);
        if (Check(value) != TuneCheck.Refused) return true;
        error = RangeMessage + ".";
        return false;
    }

    private string Shown(double stored)
    {
        var v = stored * DisplayScale;
        var digits = Math.Abs(v) >= 100 || Unit == "°" ? 1 : Math.Abs(v) >= 1 ? 3 : 4;
        return (Math.Round(v, digits) + 0.0).ToString("0.####", CultureInfo.InvariantCulture);
    }

    private static string Signed(double v, string format = "0.##") => v.ToString($"+{format};-{format};0", CultureInfo.InvariantCulture);

    /// <summary>"CrowdController" -> "Crowd controller".</summary>
    public static string Humanize(string s) =>
        string.Concat(s.Select((c, i) => i > 0 && char.IsUpper(c) && !char.IsUpper(s[i - 1]) ? " " + char.ToLowerInvariant(c) : c.ToString()));
}
