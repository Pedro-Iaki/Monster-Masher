using Chimera.Core.Monsters;

namespace Chimera.Core.Fusion.Stages;

/// <summary>Doc §6: lifespan, wins, shares, lineage; plus name and colour (D-027).</summary>
public sealed class InheritanceStage : IFusionStage
{
    public string Name => "Inheritance";

    public void Run(OffspringDraft d)
    {
        var a = d.ParentA;
        var b = d.ParentB;
        var c = d.Child;
        c.LifespanRemaining = Math.Min(a.LifespanRemaining, b.LifespanRemaining);
        c.Wins = Math.Max(a.Wins, b.Wins);

        var (shareA, shareB) = Shares(a, b);
        c.ParentShares.Add(new ParentShare(a.Id, a.Name, shareA));
        c.ParentShares.Add(new ParentShare(b.Id, b.Name, shareB));
        foreach (var (parent, share) in new[] { (a, shareA), (b, shareB) })
        foreach (var kv in parent.SpeciesShares)
            c.SpeciesShares[kv.Key] = c.SpeciesShares.GetValueOrDefault(kv.Key) + kv.Value * share;

        foreach (var id in a.Lineage.Concat(b.Lineage).Append(a.Id).Append(b.Id))
            if (!c.Lineage.Contains(id)) c.Lineage.Add(id);

        c.Name = NameGenerator.Blend(a.Name, b.Name, d.Rng);
        c.Color = BlendColor(a.Color, b.Color, shareA);
    }

    /// <summary>Doc §6 "Fusion and wins".</summary>
    public static (double a, double b) Shares(MonsterBlueprint a, MonsterBlueprint b)
    {
        if (a.UsedInRun && !b.UsedInRun) return (1, 0);
        if (b.UsedInRun && !a.UsedInRun) return (0, 1);
        var total = a.Wins + b.Wins;
        if (total == 0) return (0.5, 0.5);
        return ((double)a.Wins / total, (double)b.Wins / total);
    }

    private static uint BlendColor(uint a, uint b, double shareA)
    {
        var t = Math.Clamp(0.5 + (shareA - 0.5) * 0.5, 0.25, 0.75);
        uint Channel(int shift) => (uint)Math.Round(((a >> shift) & 0xFF) * t + ((b >> shift) & 0xFF) * (1 - t)) << shift;
        return Channel(16) | Channel(8) | Channel(0);
    }
}
