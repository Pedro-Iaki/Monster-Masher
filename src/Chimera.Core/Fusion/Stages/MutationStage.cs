using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Doc §4 "Mutation": a guaranteed minimum share mutates, the rest rolls a normalised chance toward the
/// average, capped at the maximum share. A mutation swaps a genome for a compatible family member.
/// </summary>
public sealed class MutationStage : IFusionStage
{
    public string Name => "Mutation";

    public void Run(OffspringDraft d)
    {
        var range = d.Balance.MutationFor(d.Parameters.Mutation.ToString());
        if (range.Max <= 0) return;
        // Genomes the player forced in with a degree of control are protected from mutation (D-039).
        var genomes = d.ChildGenomes.Where(g => !(d.Origin.TryGetValue(g, out var o) && o.Forced)).ToList();
        var n = genomes.Count;
        if (n == 0) return;
        var guaranteed = (int)Math.Ceiling(range.Min * n);
        // Stochastic rounding so small offspring still reach the level's intended rate (floor gave 0 for n < 10 at Low).
        var cap = Math.Max(guaranteed, (int)Math.Floor(range.Max * n + d.Rng.NextDouble()));
        var p = range.Min >= 1 ? 0 : Math.Clamp((range.Avg - range.Min) / (1 - range.Min), 0, 1);
        d.Rng.Shuffle(genomes);
        var mutated = 0;
        foreach (var g in genomes)
        {
            if (mutated >= cap) break;
            if (mutated >= guaranteed && !d.Rng.Chance(p)) continue;
            if (Mutate(d, g)) mutated++;
        }
        d.MutatedCount = mutated;
    }

    private static bool Mutate(OffspringDraft d, Genome g)
    {
        var before = g.ToString();
        var trait = d.FlatTraits.FirstOrDefault(t => t.Parts.Any(part => ReferenceEquals(part, g)));
        var candidates = d.Catalog.FamilyMembers(g.Definition)
            .Where(c => Compatibility.AllowedByFree(c, d.Child.FreeGenomes))
            .Where(c => trait is not null ? Accepts(trait, c, g) : MonsterLevelAccepts(d, c, g))
            .ToList();
        if (candidates.Count > 0)
        {
            var pick = d.Rng.Pick(candidates);
            // Keep the value's ratio to base so a strong genome stays strong after mutating.
            var ratio = g.Ratio;
            var value = !pick.HasValue ? pick.BaseValue : pick.LowerIsBetter ? pick.BaseValue / ratio : pick.BaseValue * ratio;
            g.Redefine(pick, value);
        }
        else if (g.Definition.HasValue)
        {
            g.SetValue(g.Value * d.Rng.Range(d.Balance.MutationValueRerollMin, d.Balance.MutationValueRerollMax));
        }
        else return false;
        d.Note($"mutation: {before} -> {g}");
        return true;
    }

    private static bool Accepts(Trait trait, GenomeDefinition candidate, Genome replacing)
    {
        if (!trait.Accepts(candidate, ignoring: replacing)) return false;
        // A summon action keeps being a summon (payload structure), and vice versa.
        if (replacing.Slot == GenomeSlot.Action &&
            (candidate.Behavior == Trait.SummonBehavior) != (replacing.Definition.Behavior == Trait.SummonBehavior)) return false;
        return true;
    }

    private static bool MonsterLevelAccepts(OffspringDraft d, GenomeDefinition candidate, Genome replacing) =>
        d.Child.Physicals.Concat(d.Child.Passives)
            .Where(o => !ReferenceEquals(o, replacing))
            .All(o => Compatibility.Compatible(candidate, o.Definition));
}
