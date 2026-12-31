using Chimera.App.Formatting;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Economy;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation.Behaviors;

namespace Chimera.App.Presenters;

public enum LineKind { Section, Genome, TraitHeader, Info }
public enum ControlMark { None, Include, Exclude }

public sealed record CardLine(LineKind Kind, string Text, int Indent = 0, int Uid = 0, ControlMark Mark = ControlMark.None,
    string? Tooltip = null, bool Drawback = false, bool Free = false);

/// <summary>Everything a monster card needs to draw; built by presenters, drawn by MonsterCardView.</summary>
public sealed record MonsterCardVm(
    string Name,
    uint Color,
    string Subtitle,
    IReadOnlyList<(string Label, string Value, string Help)> Stats,
    IReadOnlyList<CardLine> Lines,
    Guid Id);

/// <summary>Builds monster card view models from blueprints (presentation logic, no drawing).</summary>
public sealed class MonsterCardBuilder(Chimera.App.Controllers.ContentProvider provider)
{
    private ContentDatabase Content => provider.Current;
    private CostCalculator _cost = new(provider.Current.Balance.Fusion);

    public MonsterCardVm Build(MonsterBlueprint bp, Func<int, ControlMark>? marks = null, string? subtitleOverride = null)
    {
        _cost = new CostCalculator(Content.Balance.Fusion); // follows the active balance profile
        marks ??= _ => ControlMark.None;
        var stats = StatBlockBuilder.Build(bp.FreeGenomes.Concat(bp.Physicals).Concat(bp.Passives), Content, out var bounce);
        var slots = _cost.TraitSlots(bp.FusionDepth);
        var kind = bp.IsBaseSpecies ? "Base monster" : $"Chimera, depth {bp.FusionDepth}";
        var subtitle = subtitleOverride ?? $"{kind}  |  level {GenomeFormatter.Num(_cost.ChimericLevel(bp), "0.0")}  |  slots {bp.SlotsUsed}/{slots}  |  {bp.GenomeCount} genomes";
        var statList = new List<(string, string, string)>
        {
            ("HP", GenomeFormatter.Num(stats.MaxHp, "0"), "Damage it survives."),
            ("Speed", GenomeFormatter.Num(stats.Speed / MathUtil.UnitsPerMeter, "0.0") + " m/s", "Speed it returns to after pushes and bounces."),
            ("Size", GenomeFormatter.Num(stats.Radius / MathUtil.UnitsPerMeter, "0.00") + " m", "Body radius. Larger monsters are easier to hit."),
            ("Mass", GenomeFormatter.Num(stats.Mass, "0.0"), "Resistance to being pushed."),
        };
        if (stats.Armor > 0) statList.Add(("Armor", GenomeFormatter.Num(stats.Armor), "Subtracted from every hit it takes."));
        if (stats.Regen > 0) statList.Add(("Regen", GenomeFormatter.Num(stats.Regen) + "/s", "Health restored per second."));
        if (stats.DodgePct > 0) statList.Add(("Dodge", GenomeFormatter.Num(stats.DodgePct, "0") + "%", "Chance to avoid a hit completely."));
        if (stats.LifestealPct > 0) statList.Add(("Lifesteal", GenomeFormatter.Num(stats.LifestealPct, "0") + "%", "Share of damage dealt that heals it."));
        if (stats.Thorns > 0) statList.Add(("Thorns", GenomeFormatter.Num(stats.Thorns), "Damage returned to melee and contact attackers."));
        if (stats.DamageTakenMult != 1) statList.Add(("Dmg taken", "x" + GenomeFormatter.Num(stats.DamageTakenMult, "0.00"), "Multiplies damage it takes. Above x1 = takes more."));
        if (stats.Decay > 0) statList.Add(("Decay", GenomeFormatter.Num(stats.Decay) + "/s", "Health lost per second."));

        var lines = new List<CardLine>();
        CardLine Line(Genome g, int indent, string? prefix = null) => new(LineKind.Genome,
            (prefix is null ? "" : prefix + ": ") + GenomeFormatter.Describe(g) + CostSuffix(g), indent, g.Uid, marks(g.Uid),
            GenomeFormatter.Tooltip(g), g.Definition.Drawback, g.IsFree);

        if (bp.FreeGenomes.Count > 0)
        {
            lines.Add(new CardLine(LineKind.Section, "Free genomes"));
            lines.AddRange(bp.FreeGenomes.Select(g => Line(g, 1)));
        }
        if (bp.Physicals.Count > 0)
        {
            lines.Add(new CardLine(LineKind.Section, "Physical"));
            lines.AddRange(bp.Physicals.Select(g => Line(g, 1)));
        }
        if (bp.Passives.Count > 0)
        {
            lines.Add(new CardLine(LineKind.Section, "Passive"));
            lines.AddRange(bp.Passives.Select(g => Line(g, 1)));
        }
        lines.Add(new CardLine(LineKind.Section, "Traits"));
        var n = 1;
        void AddTrait(Chimera.Core.Traits.Trait t, int indent, string label)
        {
            var cost = GenomeFormatter.Num(_cost.TraitCost(t), "0.0");
            lines.Add(new CardLine(LineKind.TraitHeader, $"{label}  (cost {cost}{(t.IsSummon ? ", no slot" : "")})", indent, Tooltip: GenomeFormatter.TraitLine(t)));
            foreach (var p in t.PreTriggers) lines.Add(Line(p, indent + 1, "Pre"));
            lines.Add(Line(t.Trigger, indent + 1, "Trigger"));
            lines.Add(Line(t.Action, indent + 1, "Action"));
            foreach (var m in t.Modifiers) lines.Add(Line(m, indent + 1, "Mod"));
            var pn = 1;
            foreach (var p in t.Payload) AddTrait(p, indent + 1, $"Carried by summon #{pn++}");
        }
        foreach (var t in bp.Traits) AddTrait(t, 0, $"Trait {n++}");
        if (bp.Traits.Count == 0) lines.Add(new CardLine(LineKind.Info, "(none)", 1));

        if (!bp.IsBaseSpecies)
        {
            lines.Add(new CardLine(LineKind.Section, "Legacy"));
            lines.Add(new CardLine(LineKind.Info, $"Wins {bp.Wins}  |  lifespan {bp.LifespanRemaining} runs  |  lineage {bp.Lineage.Count}", 1));
            foreach (var s in bp.ParentShares) lines.Add(new CardLine(LineKind.Info, $"{s.ParentName}: {s.Share:P0} share", 1));
            var species = string.Join(", ", bp.SpeciesShares.OrderByDescending(k => k.Value).Select(k => $"{Content.Species.FirstOrDefault(s => s.Id == k.Key)?.Name ?? k.Key} {k.Value:P0}"));
            if (species.Length > 0) lines.Add(new CardLine(LineKind.Info, "Made of: " + species, 1));
        }
        if (bounce.GetType().Name != "ElasticBounce") statList.Add(("Bounce", bounce.GetType().Name.Replace("Bounce", ""), "How it bounces off walls."));
        return new MonsterCardVm(bp.Name, bp.Color, subtitle, statList, lines, bp.Id);
    }

    private string CostSuffix(Genome g)
    {
        if (g.IsFree) return "";
        if (g.Slot is GenomeSlot.Physical or GenomeSlot.Passive)
            return $"  ({GenomeFormatter.Num(_cost.GenomeCost(g), "0.0")})";
        return "";
    }
}
