using Chimera.Core.Content;
using Chimera.Core.Economy;
using Chimera.Core.Monsters;

namespace Chimera.Core.Fusion;

/// <summary>
/// Genetic material score (doc §4): cost of the top trait + average cost of the top X genomes outside
/// traits, normalised so the average base species scores 100.
/// </summary>
public sealed class MaterialScorer
{
    private readonly ContentDatabase _content;
    private readonly CostCalculator _cost;
    private readonly double _reference;

    public MaterialScorer(ContentDatabase content)
    {
        _content = content;
        _cost = new CostCalculator(content.Balance.Fusion);
        var species = content.StandardSpecies.Select(s => s.Template).ToList();
        _reference = Math.Max(1, species.Average(s => Raw(s, TopX(s.GenomeCount * 2))));
    }

    public int TopX(int parentGenomeCount) =>
        Math.Max(1, (int)Math.Round(parentGenomeCount * _content.Balance.Scoring.MaterialTopXPerGenome));

    public double Raw(MonsterBlueprint bp, int x)
    {
        var topTrait = bp.AllTraits.Select(_cost.TraitCost).DefaultIfEmpty(0).Max();
        var outside = bp.Physicals.Concat(bp.Passives).Select(_cost.GenomeCost).OrderByDescending(c => c).Take(x).ToList();
        var avg = outside.Sum() / x;
        return Math.Max(0, topTrait) + Math.Max(0, avg);
    }

    public double Score(MonsterBlueprint bp, int parentGenomeCount) => 100 * Raw(bp, TopX(parentGenomeCount)) / _reference;
}
