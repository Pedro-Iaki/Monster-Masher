using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Persistence;

namespace Chimera.App.Controllers;

/// <summary>Identifies a monster the player can pick: a base species (infinite copies) or a saved chimera.</summary>
public sealed record MonsterRef(string? SpeciesId, Guid? ChimeraId)
{
    public static MonsterRef Species(string id) => new(id, null);
    public static MonsterRef Chimera(Guid id) => new(null, id);
    public bool IsSpecies => SpeciesId is not null;
}

/// <summary>Owns the player's collection and its persistence (US-5).</summary>
public sealed class CollectionController
{
    private readonly CollectionStore _store;
    // The saved form is the master copy: the active profile may limit values, and that must not reach the save file.
    private readonly List<SavedMonster> _saved;
    private List<MonsterBlueprint> _chimeras = [];
    private ContentDatabase? _linkedTo;
    private readonly Rng _devRng = new(Environment.TickCount);

    private readonly ContentProvider _provider;

    public CollectionController(ContentProvider provider, CollectionStore store)
    {
        _provider = provider;
        _store = store;
        _saved = store.LoadRaw();
        store.Load(provider.Current.Genomes, LoadWarnings); // reports monsters this version cannot show
    }

    public ContentDatabase Content => _provider.Current;
    public List<string> LoadWarnings { get; } = [];

    /// <summary>The player's chimeras, linked to the active content.</summary>
    public IReadOnlyList<MonsterBlueprint> Chimeras
    {
        get
        {
            if (ReferenceEquals(_linkedTo, Content)) return _chimeras;
            _linkedTo = Content;
            _chimeras = _saved.Where(m => CanLink(m)).Select(m => CollectionStore.FromSaved(m, Content.Genomes)).ToList();
            return _chimeras;
        }
    }

    private bool CanLink(SavedMonster m)
    {
        try { CollectionStore.FromSaved(m, Content.Genomes); return true; }
        catch (KeyNotFoundException) { return false; }
    }

    public IEnumerable<Species> Library => Content.Species.Where(s => s.Role != SpeciesRole.Benchmark);
    public string SavePath => _store.Path;

    /// <summary>Returns the stored blueprint (chimera) or the species template (read-only use).</summary>
    public MonsterBlueprint? Peek(MonsterRef r) =>
        r.IsSpecies ? Content.Species.FirstOrDefault(s => s.Id == r.SpeciesId)?.Template : Chimeras.FirstOrDefault(c => c.Id == r.ChimeraId);

    /// <summary>Returns an instance usable in a fusion or fight: a fresh copy for species, the chimera itself otherwise.</summary>
    public MonsterBlueprint? Instantiate(MonsterRef r) =>
        r.IsSpecies ? Content.Species.FirstOrDefault(s => s.Id == r.SpeciesId)?.CreateCopy() : Chimeras.FirstOrDefault(c => c.Id == r.ChimeraId);

    public void Adopt(MonsterBlueprint offspring, IEnumerable<MonsterBlueprint> consumedParents)
    {
        var consumed = consumedParents.Select(p => p.Id).ToHashSet();
        _saved.RemoveAll(c => consumed.Contains(c.Id));
        if (!IsSaved(offspring.Id)) _saved.Add(CollectionStore.ToSaved(offspring));
        Save();
    }

    public bool IsSaved(Guid id) => _saved.Any(c => c.Id == id);

    public void Delete(Guid id)
    {
        _saved.RemoveAll(c => c.Id == id);
        Save();
    }

    /// <summary>Dev tool (D-026): grants a random free-eligible genome compatible with the monster.</summary>
    public string? GrantFreeGenome(Guid id)
    {
        var bp = Chimeras.FirstOrDefault(c => c.Id == id);
        if (bp is null) return null;
        var saved = _saved.First(c => c.Id == id);
        var candidates = Content.Genomes.FreeEligible
            .Where(d => bp.FreeGenomes.All(f => Compatibility.Compatible(d, f.Definition) || f.Id == d.Id))
            .Where(d => bp.AllGenomes.All(g => Compatibility.AllowedByFree(g.Definition, [new Genome(d, null, true)])))
            .ToList();
        if (candidates.Count == 0) return null;
        var pick = _devRng.Pick(candidates);
        var existing = saved.FreeGenomes.FirstOrDefault(f => f.Id == pick.Id);
        if (existing is not null) existing.Value += pick.BaseValue;
        else if (bp.FreeGenomes.Count < Content.Balance.Fusion.FreeGenomeLimit) saved.FreeGenomes.Add(new SavedGenome { Id = pick.Id, Value = pick.BaseValue });
        else return null;
        Save();
        return pick.Name;
    }

    public void Save()
    {
        _linkedTo = null; // the list changed: link it again on next use
        _store.SaveRaw(_saved);
    }
}
