using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Persistence;
using Chimera.Core.Scenarios;
using Chimera.Core.Tuning;

namespace Chimera.Core.Content;

/// <summary>Immutable, thread-safe bundle of everything loaded from content/.</summary>
public sealed class ContentDatabase
{
    public ContentDatabase(GenomeCatalog genomes, IReadOnlyList<Species> species, BalanceConfig balance,
        IReadOnlyList<ScenarioDefinition>? scenarios = null, TuningSet? tuning = null)
    {
        Genomes = genomes;
        Species = species;
        Balance = balance;
        Scenarios = scenarios ?? [];
        Tuning = tuning ?? TuningSet.Defaults;
    }

    public GenomeCatalog Genomes { get; }
    public IReadOnlyList<Species> Species { get; }
    public BalanceConfig Balance { get; }
    public IReadOnlyList<ScenarioDefinition> Scenarios { get; }
    /// <summary>Tunable values that live in code ([TuneGroup] classes), read with <c>Tuning.Get&lt;T&gt;()</c>.</summary>
    public TuningSet Tuning { get; }

    public ScenarioDefinition GetScenario(string id) =>
        Scenarios.FirstOrDefault(s => s.Id == id) ?? throw new KeyNotFoundException($"Unknown scenario '{id}'");

    public Species GetSpecies(string id) =>
        Species.FirstOrDefault(s => s.Id == id) ?? throw new KeyNotFoundException($"Unknown species '{id}'");

    /// <summary>Species usable as fusion material and scenario opponents.</summary>
    public IEnumerable<Species> StandardSpecies => Species.Where(s => s.Role == SpeciesRole.Standard);

    public Species Benchmark => GetSpecies(Balance.Scoring.BenchmarkSpeciesId);

    /// <summary>
    /// The same monster linked to this content. Monsters hold their genome definitions, so one created under
    /// another balance profile must be relinked to feel this profile's genome changes. Species get their values
    /// from this content; chimeras keep their own.
    /// </summary>
    public MonsterBlueprint Relink(MonsterBlueprint monster) =>
        monster.IsBaseSpecies && Species.FirstOrDefault(s => s.Id == monster.SpeciesId) is { } species
            ? species.CreateCopy()
            : CollectionStore.FromSaved(CollectionStore.ToSaved(monster), Genomes);
}
