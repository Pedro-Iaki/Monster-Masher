using System.Text.Json.Serialization;

namespace Chimera.Balance.Runs;

// Rows of the run tables. Column names are explicit so renaming a property never breaks stored runs.

/// <summary>Metadata of one batch run (the only row of run.parquet).</summary>
public sealed record RunInfo(
    [property: JsonPropertyName("run_id")] string RunId,
    [property: JsonPropertyName("profile")] string Profile,
    [property: JsonPropertyName("created")] DateTime CreatedUtc,
    [property: JsonPropertyName("seed")] long Seed,
    [property: JsonPropertyName("fusions")] int Fusions,
    [property: JsonPropertyName("runs_per_fight")] int RunsPerFight,
    [property: JsonPropertyName("elapsed_s")] double ElapsedSeconds,
    [property: JsonPropertyName("format")] int Format = 0,
    [property: JsonPropertyName("fingerprint")] string Fingerprint = "")
{
    /// <summary>2 = written by Parquet.Net with an overrides table and a fingerprint. 0 = older runs.</summary>
    public const int CurrentFormat = 2;
}

/// <summary>One scenario fight of a species (one row in fights.parquet).</summary>
public sealed record FightRow(
    [property: JsonPropertyName("species")] string Species,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("scenario")] string Scenario,
    [property: JsonPropertyName("run_index")] int RunIndex,
    [property: JsonPropertyName("duration")] double Duration,
    [property: JsonPropertyName("time_limit")] double TimeLimit,
    [property: JsonPropertyName("decided")] bool Decided,
    [property: JsonPropertyName("won")] bool Won,
    [property: JsonPropertyName("damage")] double Damage,
    [property: JsonPropertyName("healing_allies")] double HealingAllies,
    [property: JsonPropertyName("shield")] double Shield,
    [property: JsonPropertyName("kills")] int Kills,
    [property: JsonPropertyName("alive_fraction")] double AliveFraction,
    [property: JsonPropertyName("perf")] double Performance);

/// <summary>One generated offspring (one row in offspring.parquet).</summary>
public sealed record OffspringRow(
    [property: JsonPropertyName("fusion")] int Fusion,
    [property: JsonPropertyName("parent_a")] string ParentA,
    [property: JsonPropertyName("parent_b")] string ParentB,
    [property: JsonPropertyName("quality")] int Quality,
    [property: JsonPropertyName("mutation")] string Mutation,
    [property: JsonPropertyName("integrity")] double Integrity,
    [property: JsonPropertyName("genome_count_pct")] double GenomeCountPct,
    [property: JsonPropertyName("rank")] int Rank,
    [property: JsonPropertyName("alternative")] bool Alternative,
    [property: JsonPropertyName("excluded")] bool Excluded,
    [property: JsonPropertyName("looped")] bool Looped,
    [property: JsonPropertyName("fight")] double Fight,
    [property: JsonPropertyName("material")] double Material,
    [property: JsonPropertyName("final")] double Final,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("chimeric_level")] double ChimericLevel,
    [property: JsonPropertyName("genomes")] int Genomes,
    [property: JsonPropertyName("traits")] int Traits,
    [property: JsonPropertyName("mutated")] int Mutated,
    [property: JsonPropertyName("generation")] int Generation = 1,
    [property: JsonPropertyName("reason")] string Reason = "",
    [property: JsonPropertyName("best_scenario")] string BestScenario = "");

/// <summary>One value the run's profile changed (one row in overrides.parquet). Values are storage text.</summary>
public sealed record OverrideRow(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("value")] string Value,
    [property: JsonPropertyName("default")] string Default);

public sealed record RunData(RunInfo Info, IReadOnlyList<FightRow> Fights, IReadOnlyList<OffspringRow> Offspring, IReadOnlyList<OverrideRow> Overrides);
