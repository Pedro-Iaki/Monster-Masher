using System.Text.Json;
using System.Text.Json.Nodes;
using Chimera.Core.Content;
using Chimera.Core.Monsters;
using Chimera.Core.Scenarios;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Tuning;

namespace Chimera.Balance.Tuning;

/// <summary>Something wrong with a set of overrides. Blocking problems prevent activation and batches.</summary>
public sealed record TuneProblem(string? Path, string Message, bool Blocking);

/// <summary>Content with overrides applied, or null when a blocking problem was found.</summary>
public sealed record TuneResult(ContentDatabase? Content, IReadOnlyList<TuneProblem> Problems)
{
    public IEnumerable<TuneProblem> Blocking => Problems.Where(p => p.Blocking);
}

/// <summary>
/// Applies overrides to the content before it is built (D-051), so they are linked and validated like the files.
/// The catalog is never modified: every call returns new content, and profiles can run side by side.
/// </summary>
public static class TuneOverrides
{
    public static TuneResult Apply(TuneCatalog catalog, IReadOnlyDictionary<string, TuneValue> overrides)
    {
        var problems = new List<TuneProblem>();
        var changes = new Dictionary<TuneParameter, TuneValue>();
        foreach (var (path, value) in overrides)
        {
            if (catalog.Find(path) is not { } p) problems.Add(new TuneProblem(path, $"'{path}' no longer exists and is ignored.", false));
            else if (p.Check(value) == TuneCheck.Refused) problems.Add(new TuneProblem(path, $"{p.FullName} is {p.Format(value)}. {p.RangeMessage}.", true));
            else changes[p] = p.Clean(value);
        }
        CheckBands(catalog, changes, problems);
        CheckArenaFits(catalog, changes, problems);
        if (problems.Any(p => p.Blocking)) return new TuneResult(null, problems);
        if (changes.Count == 0) return new TuneResult(catalog.Base, problems);

        try { return new TuneResult(ContentLoader.Build(Patch(catalog, changes)), problems); }
        catch (ContentException e)
        {
            problems.AddRange(e.Problems.Select(m => new TuneProblem(null, m, true)));
            return new TuneResult(null, problems);
        }
    }

    /// <summary>A [TuneGroup] class with overrides applied, for tools that do not need the whole content.</summary>
    public static T Group<T>(TuneCatalog catalog, IReadOnlyDictionary<string, TuneValue> overrides) where T : class, new()
    {
        var changes = overrides.Select(o => (p: catalog.Find(o.Key), o.Value))
            .Where(o => o.p?.Source == TuneSource.Code && o.p.Check(o.Value) != TuneCheck.Refused).ToDictionary(o => o.p!, o => o.Value);
        return changes.Count == 0 ? new T() : Patch(catalog, changes).Tuning.Get<T>();
    }

    private static ContentSource Patch(TuneCatalog catalog, Dictionary<TuneParameter, TuneValue> changes)
    {
        var source = catalog.Source;
        foreach (var section in changes.GroupBy(c => (string)c.Key.Pointer[0]))
        {
            var tree = catalog.Root[section.Key]!.DeepClone();
            foreach (var (p, value) in section)
            {
                var parent = tree;
                for (var i = 1; i < p.Pointer.Count - 1; i++) parent = Step(parent, p.Pointer[i])!;
                var node = value.Flag is { } f ? JsonValue.Create(f) : value.Option is { } o ? JsonValue.Create(o)
                    : p.Kind == TuneKind.Integer ? JsonValue.Create((int)value.Number) : JsonValue.Create(value.Number);
                if (p.Pointer[^1] is int index) parent[index] = node;
                else parent[(string)p.Pointer[^1]] = node;
            }
            source = section.Key switch
            {
                TuneCatalog.BalanceRoot => source with { Balance = Read<BalanceConfig>(tree) },
                TuneCatalog.GenomesRoot => source with { Genomes = new GenomeFileDto { Genomes = Read<List<GenomeDto>>(tree) } },
                TuneCatalog.SpeciesRoot => source with { Species = new SpeciesFileDto { Species = Read<List<SpeciesDto>>(tree) } },
                TuneCatalog.ScenariosRoot => source with { Scenarios = new ScenarioFileDto { Scenarios = Read<List<ScenarioDefinition>>(tree) } },
                _ => source with { Tuning = new TuningSet(catalog.Groups.Select(g => tree[g.Key].Deserialize(g.Value, ContentLoader.JsonOptions)!)) },
            };
        }
        return source;
    }

    private static JsonNode? Step(JsonNode node, object step) => step is int i ? node[i] : node[(string)step];
    private static T Read<T>(JsonNode node) => node.Deserialize<T>(ContentLoader.JsonOptions)!;

    // ------------------------------------------------------------------ checks between values

    private static void CheckBands(TuneCatalog catalog, Dictionary<TuneParameter, TuneValue> changes, List<TuneProblem> problems)
    {
        foreach (var band in changes.Keys.Where(p => p.Band is not null).Select(p => p.Band).Distinct())
        {
            var parts = catalog.Parameters.Where(p => p.Band == band).OrderBy(p => p.Part).ToList();
            for (var i = 0; i + 1 < parts.Count; i++)
            {
                var (low, high) = (Value(parts[i], changes), Value(parts[i + 1], changes));
                if (low.Number > high.Number + 1e-9)
                    problems.Add(new TuneProblem(changes.ContainsKey(parts[i]) ? parts[i].Path : parts[i + 1].Path,
                        $"{parts[i].FullName} ({parts[i].Format(low)}) is above {parts[i + 1].FullName} ({parts[i + 1].Format(high)}).", true));
            }
        }
    }

    /// <summary>The biggest possible monster must fit between the walls, or spawning fails.</summary>
    private static void CheckArenaFits(TuneCatalog catalog, Dictionary<TuneParameter, TuneValue> changes, List<TuneProblem> problems)
    {
        var (radius, width, height) = (catalog["sim.defaultRadiusM"], catalog["sim.arenaWidthM"], catalog["sim.arenaHeightM"]);
        var largest = Value(radius, changes).Number * StatBlockBuilder.MaxRadiusFactor * 2;
        var smallest = Value(width, changes).Number < Value(height, changes).Number ? width : height;
        if (largest > Value(smallest, changes).Number)
            problems.Add(new TuneProblem(changes.ContainsKey(radius) ? radius.Path : smallest.Path,
                $"The largest monsters ({largest:0.#} m across: {radius.Name} x{StatBlockBuilder.MaxRadiusFactor:0} at most) do not fit in the arena ({smallest.Name} {smallest.Format(Value(smallest, changes))}).", true));
    }

    private static TuneValue Value(TuneParameter p, Dictionary<TuneParameter, TuneValue> changes) => changes.TryGetValue(p, out var v) ? v : p.Default;
}
