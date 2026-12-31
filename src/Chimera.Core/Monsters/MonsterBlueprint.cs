using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Monsters;

/// <summary>Who holds which share of a monster (doc §6 "Fusion and wins").</summary>
public sealed record ParentShare(Guid ParentId, string ParentName, double Share);

/// <summary>
/// The persistent genetic description of a monster. Never holds runtime state; the simulation
/// instantiates it through the MonsterSpawner.
/// </summary>
public sealed class MonsterBlueprint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Unnamed";

    /// <summary>0xRRGGBB identity colour.</summary>
    public uint Color { get; set; } = 0x8899AA;

    /// <summary>Species id when this blueprint is a base monster copy, otherwise null.</summary>
    public string? SpeciesId { get; set; }

    public List<Genome> Physicals { get; } = [];
    public List<Genome> Passives { get; } = [];

    /// <summary>Free genomes (physical or passive), doc §6.</summary>
    public List<Genome> FreeGenomes { get; } = [];

    /// <summary>Top-level traits in order. Summon payloads are nested.</summary>
    public List<Trait> Traits { get; } = [];

    public int FusionDepth { get; set; }
    public int Wins { get; set; }
    public int LifespanRemaining { get; set; } = 5;
    public bool UsedInRun { get; set; }
    public List<Guid> Lineage { get; } = [];
    public List<ParentShare> ParentShares { get; } = [];

    /// <summary>Which base species this monster is made of, by share (used by future eggs).</summary>
    public Dictionary<string, double> SpeciesShares { get; } = new();

    public bool IsBaseSpecies => SpeciesId is not null && FusionDepth == 0;

    /// <summary>Every trait including summon payloads, in generation order.</summary>
    public IEnumerable<Trait> AllTraits => Traits.SelectMany(t => t.SelfAndPayload());

    /// <summary>Traits that use a slot (summon traits do not, doc §3 "Summon actions").</summary>
    public int SlotsUsed => AllTraits.Count(t => !t.IsSummon);

    /// <summary>All non-free genomes: physicals, passives and every trait part.</summary>
    public IEnumerable<Genome> AllGenomes =>
        Physicals.Concat(Passives).Concat(AllTraits.SelectMany(t => t.Parts));

    /// <summary>Every genome including free ones.</summary>
    public IEnumerable<Genome> EveryGenome => FreeGenomes.Concat(AllGenomes);

    public int GenomeCount => AllGenomes.Count();

    public IEnumerable<Genome> MonsterLevelGenomes => FreeGenomes.Concat(Physicals).Concat(Passives);

    public void ReassignUids()
    {
        var uid = 1;
        foreach (var g in EveryGenome) g.Uid = uid++;
    }

    public Genome? FindByUid(int uid) => EveryGenome.FirstOrDefault(g => g.Uid == uid);

    public MonsterBlueprint DeepClone(bool newIdentity = false)
    {
        var c = new MonsterBlueprint
        {
            Id = newIdentity ? Guid.NewGuid() : Id,
            Name = Name,
            Color = Color,
            SpeciesId = SpeciesId,
            FusionDepth = FusionDepth,
            Wins = Wins,
            LifespanRemaining = LifespanRemaining,
            UsedInRun = UsedInRun,
        };
        c.Physicals.AddRange(Physicals.Select(g => g.Clone()));
        c.Passives.AddRange(Passives.Select(g => g.Clone()));
        c.FreeGenomes.AddRange(FreeGenomes.Select(g => g.Clone()));
        c.Traits.AddRange(Traits.Select(t => t.DeepClone()));
        c.Lineage.AddRange(Lineage);
        c.ParentShares.AddRange(ParentShares);
        foreach (var kv in SpeciesShares) c.SpeciesShares[kv.Key] = kv.Value;
        return c;
    }

    /// <summary>Returns the list of rule violations (empty when valid).</summary>
    public List<string> Validate(int slots)
    {
        var problems = new List<string>();
        foreach (var t in Traits)
        {
            var r = t.Validate();
            if (r is not null) problems.Add($"trait {t}: {r}");
        }
        if (SlotsUsed > slots) problems.Add($"uses {SlotsUsed} slots but has {slots}");
        var level = Physicals.Concat(Passives).ToList();
        if (level.Any(g => !g.Slot.IsMonsterLevel())) problems.Add("non physical/passive genome at monster level");
        for (var i = 0; i < level.Count; i++)
        for (var j = i + 1; j < level.Count; j++)
            if (!Compatibility.Compatible(level[i].Definition, level[j].Definition))
                problems.Add($"{level[i].Id} incompatible with {level[j].Id}");
        foreach (var g in AllGenomes)
            if (!Compatibility.AllowedByFree(g.Definition, FreeGenomes))
                problems.Add($"{g.Id} is forbidden by a free genome");
        foreach (var g in EveryGenome)
            if (g.Definition.IsChance && g.Value > 100) problems.Add($"{g.Id} chance above 100");
        return problems;
    }

    public override string ToString() => $"{Name} (depth {FusionDepth})";
}
