using System.Diagnostics;
using Chimera.Balance.Profiles;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Fusion;
using Chimera.Core.Monsters;
using Chimera.Core.Scenarios;

namespace Chimera.Balance.Batches;

public sealed record BatchSettings(int Fusions = 20, int RunsPerFight = 2, ulong Seed = 1);

/// <summary>Thread-safe progress polled by the UI.</summary>
public sealed class BatchProgress
{
    private int _done;
    public volatile string Stage = "Queued";
    public int Total;
    public int Done => Volatile.Read(ref _done);
    public void Step() => Interlocked.Increment(ref _done);
    public void Reset(string stage, int total) { Stage = stage; Total = total; Volatile.Write(ref _done, 0); }
    public double Fraction => Total <= 0 ? 0 : (double)Done / Total;
}

/// <summary>
/// Runs a simulation batch under a balance profile (FR-63, D-045): every non-dev species in every scenario,
/// then N random fusions. Seeds depend only on the batch seed, so two profiles with the same seed are comparable.
/// </summary>
public static class BatchRunner
{
    public static RunData Run(TuneCatalog catalog, BalanceProfile profile, BatchSettings settings,
        BatchProgress? progress = null, CancellationToken ct = default)
    {
        progress ??= new BatchProgress();
        var tuned = TuneOverrides.Apply(catalog, profile.Values);
        var content = tuned.Content ?? throw new ContentException(tuned.Blocking.Select(p => p.Message).ToList());
        var sw = Stopwatch.StartNew();

        var species = content.Species.Where(s => s.Role != SpeciesRole.Dev).ToList();
        var jobs = (from sp in species from sc in content.Scenarios from r in Enumerable.Range(0, settings.RunsPerFight) select (sp, sc, r)).ToList();
        progress.Reset("Species fights", jobs.Count);
        var fights = new FightRow[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { CancellationToken = ct }, i =>
        {
            var (sp, sc, r) = jobs[i];
            var key = StableHash.Of(sc.Id);
            var result = ScenarioRunner.Run(content, sc, sp.CreateCopy(), Rng.Derive(settings.Seed, key, r, 1), Rng.Derive(settings.Seed, key, r, 2));
            var s = result.Subject;
            fights[i] = new FightRow(sp.Id, sp.Role.ToString(), sc.Id, r, result.Duration, sc.Duration, result.Decided, result.TeamWon,
                s.DamageDealt, s.HealingAllies, s.ShieldGiven, s.Kills, result.AliveFraction,
                ScenarioRunner.Performance(result, content.Balance.Scoring));
            progress.Step();
        });

        progress.Reset("Fusions", settings.Fusions);
        var offspring = new List<OffspringRow>();
        var engine = new FusionEngine(content);
        var rng = new Rng(Rng.Derive(settings.Seed, 77));
        var pool = content.StandardSpecies.ToList();
        var levels = Enum.GetValues<MutationLevel>();
        for (var f = 0; f < settings.Fusions; f++)
        {
            ct.ThrowIfCancellationRequested();
            var a = rng.Pick(pool).CreateCopy();
            var b = rng.Pick(pool).CreateCopy();
            var p = new FusionParameters
            {
                Quality = rng.IntInclusive(1, 3),
                Mutation = levels[rng.Int(levels.Length)],
                Integrity = Math.Round(rng.NextDouble(), 2),
                GenomeCountPct = Math.Round(rng.Range(content.Balance.Fusion.MinGenomeCountPct, 1.0), 2),
            };
            var result = engine.Fuse(new FusionRequest(a, b, p, rng.NextULong()), ct: ct);
            var alternatives = result.Alternatives.Select(x => x.Index).ToHashSet();
            offspring.AddRange(result.All.Select(o => Row(f, 1, a, b, p, o, alternatives.Contains(o.Index))));
            progress.Step();
        }

        // Only what was really applied: paths that no longer exist changed nothing.
        var overrides = profile.Values.Where(o => catalog.Find(o.Key) is not null)
            .Select(o => new OverrideRow(o.Key, o.Value.ToString(), catalog[o.Key].Default.ToString())).ToList();
        var created = DateTime.UtcNow;
        var info = new RunInfo($"{created:yyyyMMdd-HHmmss}-{Sanitize(profile.Name)}", profile.Name, created, (long)settings.Seed,
            settings.Fusions, settings.RunsPerFight, sw.Elapsed.TotalSeconds, RunInfo.CurrentFormat, catalog.Fingerprint);
        progress.Reset("Done", 1);
        progress.Step();
        return new RunData(info, fights, offspring, overrides);
    }

    /// <summary>One offspring as a table row. Chimera Lab writes the same rows.</summary>
    public static OffspringRow Row(int fusion, int generation, MonsterBlueprint a, MonsterBlueprint b, FusionParameters p, OffspringReport o, bool alternative) =>
        new(fusion, a.Name, b.Name, p.Quality, p.Mutation.ToString(), p.Integrity, p.GenomeCountPct,
            o.Rank, alternative, o.Excluded, o.Evaluation?.Looped == true,
            o.FightScore, o.MaterialScore, o.FinalScore, o.Excluded ? "" : o.Category.ToString(), o.ChimericLevel,
            o.Blueprint.GenomeCount, o.Blueprint.AllTraits.Count(), o.MutatedCount, generation, o.ExclusionReason ?? "",
            o.Evaluation?.Scenarios.MaxBy(s => s.Score)?.ScenarioId ?? "");

    private static string Sanitize(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-'));
}
