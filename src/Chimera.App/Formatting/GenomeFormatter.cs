using System.Globalization;
using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.App.Formatting;

/// <summary>Human-readable text for genomes and traits.</summary>
public static class GenomeFormatter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Value(Genome g) => g.Definition.Scale switch
    {
        ValueScale.Percent => g.Value.ToString("0", Inv) + "%",
        ValueScale.Seconds => g.Value.ToString("0.0#", Inv) + "s",
        ValueScale.Amount => g.Value.ToString("0.#", Inv),
        ValueScale.Intensity => "x" + g.Value.ToString("0.0#", Inv),
        _ => "",
    };

    /// <summary>"Every X seconds" → "Every 3.5 seconds"; otherwise "Name value".</summary>
    public static string Describe(Genome g)
    {
        var name = g.Definition.Name;
        var raw = g.Definition.Scale switch
        {
            ValueScale.Seconds => g.Value.ToString("0.0#", Inv),
            ValueScale.None => "",
            _ => g.Value.ToString("0.#", Inv),
        };
        string text;
        if (name.Contains(" X ") || name.EndsWith(" X") || name.StartsWith("X "))
            text = (" " + name + " ").Replace(" X ", " " + raw + " ").Trim();
        else
            text = g.Definition.HasValue ? $"{name} {Value(g)}" : name;
        if (g.Definition.Drawback) text += " (-)";
        if (g.IsFree) text += " [free]";
        return text;
    }

    public static string TraitLine(Trait t)
    {
        var pre = t.PreTriggers.Count > 0 ? string.Join(" > ", t.PreTriggers.Select(Describe)) + " > " : "";
        var mods = t.Modifiers.Count > 0 ? "  [" + string.Join(", ", t.Modifiers.Select(Describe)) + "]" : "";
        return $"{pre}{Describe(t.Trigger)} → {Describe(t.Action)}{mods}";
    }

    public static string SlotLabel(GenomeSlot slot) => slot switch
    {
        GenomeSlot.PreTrigger => "Pre",
        GenomeSlot.Trigger => "Trigger",
        GenomeSlot.Action => "Action",
        GenomeSlot.TriggerModifier => "T-mod",
        GenomeSlot.ActionModifier => "A-mod",
        GenomeSlot.Physical => "Physical",
        _ => "Passive",
    };

    public static string Tooltip(Genome g)
    {
        var d = g.Definition;
        var lines = new List<string> { $"{d.Name}  ({d.Slot}, family '{d.Family}')" };
        if (!string.IsNullOrEmpty(d.Description)) lines.Add(d.Description);
        if (d.HasValue) lines.Add($"Value {Value(g)}  (base {d.BaseValue.ToString("0.##", Inv)})");
        if (d.Drawback) lines.Add("Drawback: negative cost");
        if (d.Whitelist.Count > 0) lines.Add("Only with: " + string.Join(", ", d.Whitelist));
        if (d.Blacklist.Count > 0) lines.Add("Never with: " + string.Join(", ", d.Blacklist));
        if (g.IsFree) lines.Add("Free genome: no cost, immune to variation and mutation");
        return string.Join("\n", lines);
    }

    public static string Num(double v, string format = "0.#") => v.ToString(format, Inv);
}
