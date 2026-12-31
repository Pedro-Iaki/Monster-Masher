using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Economy;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion;

/// <summary>Mutable working state of one offspring while the fusion stages run.</summary>
public sealed class OffspringDraft
{
    public OffspringDraft(ContentDatabase content, FusionRequest request, int index)
    {
        Content = content;
        Request = request;
        Index = index;
        Rng = new Rng(Rng.Derive(request.Seed, 1001, index));
        Cost = new CostCalculator(content.Balance.Fusion);
        Depth = Math.Max(request.ParentA.FusionDepth, request.ParentB.FusionDepth) + 1;
        Slots = Balance.SlotsForDepth(Depth);
        ParentGenomeCount = request.ParentA.GenomeCount + request.ParentB.GenomeCount;
    }

    public ContentDatabase Content { get; }
    public FusionBalance Balance => Content.Balance.Fusion;
    public GenomeCatalog Catalog => Content.Genomes;
    public FusionRequest Request { get; }
    public FusionParameters Parameters => Request.Parameters;
    public MonsterBlueprint ParentA => Request.ParentA;
    public MonsterBlueprint ParentB => Request.ParentB;
    public MonsterBlueprint Parent(int i) => i == 0 ? ParentA : ParentB;
    public int Index { get; }
    public Rng Rng { get; }
    public CostCalculator Cost { get; }
    public int Depth { get; }
    public int Slots { get; }
    public int ParentGenomeCount { get; }

    public MonsterBlueprint Child { get; } = new();
    public List<PoolGenome> Pool { get; } = [];
    public List<TraitSeed> Seeds { get; } = [];
    /// <summary>Traits in generation order; nested into summon payloads at the end.</summary>
    public List<Trait> FlatTraits { get; } = [];
    /// <summary>Maps genomes placed on the child back to their pool entry.</summary>
    public Dictionary<Genome, PoolGenome> Origin { get; } = new(ReferenceEqualityComparer.Instance);

    public int MutatedCount { get; set; }
    public List<string> Notes { get; } = [];
    public List<string> Problems { get; } = [];
    /// <summary>Degrees of control that could not be honoured (reported, not fatal).</summary>
    public List<string> ControlFailures { get; } = [];
    public bool IsValid => Problems.Count == 0;

    /// <summary>Every non-free genome currently on the child (physicals, passives, trait parts).</summary>
    public IEnumerable<Genome> ChildGenomes =>
        Child.Physicals.Concat(Child.Passives).Concat(FlatTraits.SelectMany(t => t.Parts));

    public int ChildGenomeCount => ChildGenomes.Count();

    public Genome Take(PoolGenome pg)
    {
        pg.Used = true;
        Origin[pg.Genome] = pg;
        return pg.Genome;
    }

    public void Release(Genome g)
    {
        if (Origin.TryGetValue(g, out var pg)) pg.Used = false;
    }

    public void Note(string text) => Notes.Add(text);
}

/// <summary>One step of the fusion pipeline (.spec/design/fusion-algorithm.md §2).</summary>
public interface IFusionStage
{
    string Name { get; }
    void Run(OffspringDraft draft);
}
