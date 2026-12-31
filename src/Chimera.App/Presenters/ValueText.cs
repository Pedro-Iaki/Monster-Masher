using Chimera.Balance.Tuning;

namespace Chimera.App.Presenters;

/// <summary>
/// One tunable value as shown in the profile editor. <see cref="TuneParameter"/> is a read-only description
/// (name, range, unit), so views use it directly to format and snap a value while it is being dragged.
/// </summary>
public sealed record ValueVm(TuneParameter Param, TuneValue Value, bool Changed, TuneCheck Check, string? Note)
{
    public string Text => Param.Format(Value);
    public string Delta => Param.FormatDelta(Value);
}

/// <summary>Tooltip text of tunable values. Same order everywhere: what it does, the numbers, where it lives.</summary>
public static class ValueText
{
    public static string Tooltip(ValueVm v)
    {
        var p = v.Param;
        var lines = new List<string>();
        if (p.TableHelp.Length > 0) lines.Add(p.TableHelp);
        if (p.Help.Length > 0 && p.Help != p.TableHelp) lines.Add(p.Help);
        lines.Add("");
        lines.Add($"Now {v.Text}   |   Default {p.Format(p.Default)}");
        if (p.IsNumeric)
            lines.Add(p.NormalMin == p.Min && p.NormalMax == p.Max ? $"Allowed {p.Span(p.Min, p.Max)}" : $"Usual {p.Span(p.NormalMin, p.NormalMax)}   |   Allowed {p.Span(p.Min, p.Max)}");
        else if (p.Kind == TuneKind.Choice) lines.Add("Options: " + string.Join(", ", p.Options.Select(TuneParameter.Humanize)));
        if (v.Note is not null) lines.Add(v.Note);
        lines.Add($"Defined in {p.Location}   |   {p.Path}");
        return string.Join("\n", lines);
    }
}
