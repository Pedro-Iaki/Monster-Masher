using System.Text.Json;
using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Traits;

namespace Chimera.Core.Persistence;

// Save format DTOs (versioned so the format can evolve).

public sealed class SavedGenome
{
    public string Id { get; set; } = "";
    public double Value { get; set; }
}

public sealed class SavedTrait
{
    public List<SavedGenome> PreTriggers { get; set; } = [];
    public SavedGenome Trigger { get; set; } = new();
    public SavedGenome Action { get; set; } = new();
    public List<SavedGenome> Modifiers { get; set; } = [];
    public List<SavedTrait> Payload { get; set; } = [];
}

public sealed class SavedMonster
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#8899AA";
    public string? SpeciesId { get; set; }
    public List<SavedGenome> Physicals { get; set; } = [];
    public List<SavedGenome> Passives { get; set; } = [];
    public List<SavedGenome> FreeGenomes { get; set; } = [];
    public List<SavedTrait> Traits { get; set; } = [];
    public int FusionDepth { get; set; }
    public int Wins { get; set; }
    public int LifespanRemaining { get; set; }
    public bool UsedInRun { get; set; }
    public List<Guid> Lineage { get; set; } = [];
    public List<ParentShare> ParentShares { get; set; } = [];
    public Dictionary<string, double> SpeciesShares { get; set; } = [];
}

public sealed class SavedCollection
{
    public int Version { get; set; } = 1;
    public List<SavedMonster> Monsters { get; set; } = [];
}

/// <summary>Reads and writes the player's collection as JSON (D-005).</summary>
public sealed class CollectionStore(string path)
{
    public string Path { get; } = path;

    public static string DefaultPath() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        "ChimeraPrototype", "collection.json");

    /// <summary>The stored monsters in their file form, not linked to any content.</summary>
    public List<SavedMonster> LoadRaw() =>
        File.Exists(Path) ? JsonSerializer.Deserialize<SavedCollection>(File.ReadAllText(Path), ContentLoader.JsonOptions)?.Monsters ?? [] : [];

    public List<MonsterBlueprint> Load(GenomeCatalog catalog, List<string>? warnings = null)
    {
        var result = new List<MonsterBlueprint>();
        foreach (var m in LoadRaw())
        {
            try { result.Add(FromSaved(m, catalog)); }
            catch (KeyNotFoundException e) { warnings?.Add($"Skipped '{m.Name}': {e.Message}"); }
        }
        return result;
    }

    public void Save(IEnumerable<MonsterBlueprint> monsters)
    {
        SaveRaw(monsters.Select(ToSaved));
    }

    /// <summary>Saves monsters in their file form, which keeps values the active content would limit.</summary>
    public void SaveRaw(IEnumerable<SavedMonster> monsters) =>
        AtomicFile.WriteAllText(Path, JsonSerializer.Serialize(new SavedCollection { Monsters = monsters.ToList() }, ContentLoader.JsonOptions));

    public static SavedMonster ToSaved(MonsterBlueprint bp) => new()
    {
        Id = bp.Id,
        Name = bp.Name,
        Color = $"#{bp.Color:X6}",
        SpeciesId = bp.SpeciesId,
        Physicals = bp.Physicals.Select(S).ToList(),
        Passives = bp.Passives.Select(S).ToList(),
        FreeGenomes = bp.FreeGenomes.Select(S).ToList(),
        Traits = bp.Traits.Select(ToSaved).ToList(),
        FusionDepth = bp.FusionDepth,
        Wins = bp.Wins,
        LifespanRemaining = bp.LifespanRemaining,
        UsedInRun = bp.UsedInRun,
        Lineage = bp.Lineage.ToList(),
        ParentShares = bp.ParentShares.ToList(),
        SpeciesShares = new Dictionary<string, double>(bp.SpeciesShares),
    };

    private static SavedGenome S(Genome g) => new() { Id = g.Id, Value = g.Value };

    private static SavedTrait ToSaved(Trait t) => new()
    {
        PreTriggers = t.PreTriggers.Select(S).ToList(),
        Trigger = S(t.Trigger),
        Action = S(t.Action),
        Modifiers = t.Modifiers.Select(S).ToList(),
        Payload = t.Payload.Select(ToSaved).ToList(),
    };

    public static MonsterBlueprint FromSaved(SavedMonster m, GenomeCatalog catalog)
    {
        Genome G(SavedGenome s, bool free = false)
        {
            var g = new Genome(catalog[s.Id], s.Value, free);
            if (free) g.SetValueUnbounded(s.Value); // free genomes may exceed the definition max
            return g;
        }
        Trait T(SavedTrait s)
        {
            var t = new Trait(G(s.Trigger), G(s.Action));
            t.PreTriggers.AddRange(s.PreTriggers.Select(p => G(p)));
            t.Modifiers.AddRange(s.Modifiers.Select(p => G(p)));
            t.Payload.AddRange(s.Payload.Select(T));
            return t;
        }
        var bp = new MonsterBlueprint
        {
            Id = m.Id,
            Name = m.Name,
            Color = ContentLoader.ParseColor(m.Color),
            SpeciesId = m.SpeciesId,
            FusionDepth = m.FusionDepth,
            Wins = m.Wins,
            LifespanRemaining = m.LifespanRemaining,
            UsedInRun = m.UsedInRun,
        };
        bp.Physicals.AddRange(m.Physicals.Select(p => G(p)));
        bp.Passives.AddRange(m.Passives.Select(p => G(p)));
        bp.FreeGenomes.AddRange(m.FreeGenomes.Select(p => G(p, free: true)));
        bp.Traits.AddRange(m.Traits.Select(T));
        bp.Lineage.AddRange(m.Lineage);
        bp.ParentShares.AddRange(m.ParentShares);
        foreach (var kv in m.SpeciesShares) bp.SpeciesShares[kv.Key] = kv.Value;
        bp.ReassignUids();
        return bp;
    }
}
