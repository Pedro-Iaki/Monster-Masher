using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using Chimera.Core.Fusion;

namespace Chimera.Balance.Reports;

public sealed record PacingRow(string Scenario, Estimate Duration, double TimeLimit, Estimate Decided);
public sealed record SpeciesRow(string Species, double Best, string BestScenario, IReadOnlyDictionary<string, Estimate> Scores)
{
    /// <summary>Mean score over the scenarios, for comparing species in one number.</summary>
    public Estimate Average { get; } = new(Scores.Values.Average(s => s.Value), Scores.Values.Sum(s => s.Variance) / (Scores.Count * (double)Scores.Count),
        Scores.Values.Sum(s => s.Freedom), Scores.Values.Sum(s => s.Samples));
}
public sealed record ShareRow(string Name, Estimate Value, int Count);

public sealed record FusionSummary(
    int Fusions, int Offspring, Estimate ValidRate, Estimate LoopRate, Estimate MeanFight, Estimate MeanFinal,
    Estimate LevelFightCorrelation, IReadOnlyList<ShareRow> Categories, IReadOnlyList<ShareRow> FightByMutation,
    IReadOnlyList<ShareRow> FightByLevel);

public enum FlagKind { Ok, Warning }
public sealed record Flag(FlagKind Kind, string Text);

/// <summary>Readable summary of one run (FR-65).</summary>
public sealed record RunDigest(
    RunInfo Info,
    IReadOnlyDictionary<string, TuneValue> Overrides,
    ReportTargets Targets,
    IReadOnlyList<PacingRow> Pacing,
    Estimate Decided,
    Estimate Duration,
    IReadOnlyList<SpeciesRow> Species,
    FusionSummary? Fusion,
    IReadOnlyList<Flag> Flags)
{
    public IEnumerable<string> Scenarios => Pacing.Select(p => p.Scenario);
}

public static class RunDigestBuilder
{
    /// <summary>Scores below this get the error of this score: relative errors mean nothing near zero.</summary>
    private const double SmallScore = 10;

    /// <summary>Digest of a stored run, judged by the targets of the profile it ran with.</summary>
    public static RunDigest Build(RunStore store, RunInfo info, TuneCatalog catalog)
    {
        var run = store.Read(info);
        var names = catalog.Base.Species.Select(s => (s.Id, s.Name)).Concat(catalog.Base.Scenarios.Select(s => (s.Id, s.Name))).ToDictionary(n => n.Id, n => n.Name);
        return Build(run, TuneOverrides.Group<ReportTargets>(catalog, Values(run)), id => names.GetValueOrDefault(id, id));
    }

    /// <param name="name">Designer name of a species or scenario id, for the flags.</param>
    public static RunDigest Build(RunData run, ReportTargets targets, Func<string, string>? name = null)
    {
        var scenarios = run.Fights.GroupBy(f => f.Scenario).OrderBy(g => g.Min(f => f.TimeLimit)).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
        var pacing = scenarios.Select(s => new PacingRow(s.Key, ByRun([s], f => f.Duration), s.Max(f => f.TimeLimit), Decided([s]))).ToList();
        var species = Species(scenarios);
        var fusion = run.Offspring.Count > 0 && run.Info.Fusions > 0 ? Fusion(run) : null;
        return new RunDigest(run.Info, Values(run), targets, pacing,
            scenarios.Count == 0 ? Estimate.Unknown(0, 0) : Decided(scenarios),
            scenarios.Count == 0 ? Estimate.Unknown(0, 0) : ByRun(scenarios, f => f.Duration),
            species, fusion, Flags(targets, pacing, species, fusion, name ?? (id => id)));
    }

    private static Dictionary<string, TuneValue> Values(RunData run) => run.Overrides.ToDictionary(o => o.Path, o => TuneValue.Parse(o.Value));

    // ------------------------------------------------------------------ fights

    /// <summary>All species meet the same opponents in run n of a scenario, so that run is one cluster.</summary>
    private static Estimate ByRun(IEnumerable<IGrouping<string, FightRow>> scenarios, Func<FightRow, double> value)
    {
        var strata = scenarios.Select(s => (IReadOnlyList<double>)s.GroupBy(f => f.RunIndex).Select(r => r.Average(value)).ToList()).ToList();
        return Statistics.ClusterMean(strata, scenarios.Sum(s => s.Count()));
    }

    private static Estimate Decided(IReadOnlyList<IGrouping<string, FightRow>> scenarios)
    {
        var share = ByRun(scenarios, f => f.Decided ? 1 : 0);
        return Statistics.ShareFloor(share, share.Samples);
    }

    /// <summary>Scenario score = 100 x mean performance / benchmark's mean performance in the same run (D-022, D-045).</summary>
    private static List<SpeciesRow> Species(IEnumerable<IGrouping<string, FightRow>> scenarios)
    {
        var cells = new List<(string species, string scenario, Estimate score)>();
        foreach (var scenario in scenarios)
        {
            var monsters = scenario.GroupBy(f => (f.Species, f.Role)).Select(g => (g.Key, perf: g.Select(f => f.Performance).ToList())).ToList();
            var benchmark = monsters.Where(m => m.Key.Role == "Benchmark").SelectMany(m => m.perf).ToList();
            if (benchmark.Count == 0) continue;
            var reference = Math.Max(1, benchmark.Average());
            // 2-3 fights say little about one monster's spread, so it is pooled over all monsters, relative to their mean.
            var usable = monsters.Where(m => m.perf.Count > 1 && m.perf.Average() >= 1).ToList();
            var freedom = usable.Sum(m => m.perf.Count - 1);
            var spread = freedom == 0 ? double.NaN : usable.Sum(m => Statistics.SquaredDeviations(m.perf) / Math.Pow(m.perf.Average(), 2)) / freedom;
            foreach (var (key, perf) in monsters.Where(m => m.Key.Role != "Benchmark"))
            {
                var score = 100 * perf.Average() / reference;
                var size = Math.Max(score, SmallScore);
                cells.Add((key.Species, scenario.Key, new Estimate(score, size * size * spread * (1.0 / perf.Count + 1.0 / benchmark.Count), freedom, perf.Count)));
            }
        }
        return cells.GroupBy(c => c.species).Select(g =>
        {
            var best = g.MaxBy(c => c.score.Value);
            return new SpeciesRow(g.Key, best.score.Value, best.scenario, g.ToDictionary(c => c.scenario, c => c.score));
        }).OrderByDescending(s => s.Best).ThenBy(s => s.Species, StringComparer.Ordinal).ToList();
    }

    // ------------------------------------------------------------------ fusions

    private static FusionSummary Fusion(RunData run)
    {
        var all = Groups(run.Offspring);
        var valid = Groups(run.Offspring.Where(o => !o.Excluded));
        static double Mean(IReadOnlyList<OffspringRow> rows, Func<OffspringRow, double> value) => rows.Count == 0 ? 0 : rows.Average(value);
        static double Correlation(IReadOnlyList<OffspringRow> rows) =>
            Statistics.Pearson(rows.Select(o => o.ChimericLevel).ToList(), rows.Select(o => o.Fight).ToList());

        Estimate Rate(IReadOnlyList<IReadOnlyList<OffspringRow>> groups, Func<OffspringRow, bool> test) =>
            Statistics.ShareFloor(Statistics.Jackknife(groups, r => Mean(r, o => test(o) ? 1 : 0)), Math.Max(1, groups.Count));
        List<ShareRow> FightBy<TKey>(Func<OffspringRow, TKey> key, Func<TKey, string> name) => valid.SelectMany(g => g).GroupBy(key).OrderBy(g => g.Key)
            .Select(g => new ShareRow(name(g.Key), Statistics.Jackknife(Groups(g), r => Mean(r, o => o.Fight)), g.Count())).ToList();

        var categories = valid.SelectMany(g => g).GroupBy(o => o.Category)
            .Select(g => new ShareRow(g.Key, Rate(valid, o => o.Category == g.Key), g.Count()))
            .OrderByDescending(c => c.Count).ThenBy(c => c.Name, StringComparer.Ordinal).ToList();
        return new FusionSummary(run.Info.Fusions, run.Offspring.Count,
            Rate(all, o => !o.Excluded), Rate(all, o => o.Looped),
            Statistics.Jackknife(valid, r => Mean(r, o => o.Fight)), Statistics.Jackknife(valid, r => Mean(r, o => o.Final)),
            Statistics.Jackknife(valid, Correlation), categories,
            FightBy(o => Enum.TryParse<MutationLevel>(o.Mutation, out var m) ? (int)m : int.MaxValue, k => k == int.MaxValue ? "Other" : ((MutationLevel)k).ToString()),
            FightBy(o => (int)Math.Floor(o.ChimericLevel / 20) * 20, k => $"{k}+"));
    }

    private static List<IReadOnlyList<OffspringRow>> Groups(IEnumerable<OffspringRow> rows) =>
        rows.GroupBy(o => o.Fusion).Select(g => (IReadOnlyList<OffspringRow>)g.ToList()).ToList();

    // ------------------------------------------------------------------ flags

    /// <summary>Plain-language observations, judged by the report targets.</summary>
    public static List<Flag> Flags(ReportTargets t, IReadOnlyList<PacingRow> pacing, IReadOnlyList<SpeciesRow> species, FusionSummary? fusion, Func<string, string> name)
    {
        var flags = new List<Flag>();
        void Warn(string text) => flags.Add(new Flag(FlagKind.Warning, text));
        void Ok(string text) => flags.Add(new Flag(FlagKind.Ok, text));
        var target = $"target {t.DecidedMin:P0} to {t.DecidedMax:P0}";

        foreach (var p in pacing)
        {
            if (p.Decided.Value < t.DecidedMin) Warn($"Slow: only {p.Decided.Value:P0} of {name(p.Scenario)} fights finish before the {p.TimeLimit:0} s limit ({target}).");
            else if (p.Decided.Value > t.DecidedMax) Warn($"Fast: {p.Decided.Value:P0} of {name(p.Scenario)} fights finish, after {p.Duration.Value:0.0} s on average ({target}).");
        }
        if (pacing.Count > 0 && flags.Count == 0) Ok($"Pacing: every scenario finishes {t.DecidedMin:P0} to {t.DecidedMax:P0} of its fights.");
        string Named(IEnumerable<SpeciesRow> rows) => Few(rows.Select(s => $"{name(s.Species)} ({s.Best:0} in {name(s.BestScenario)})").ToList());
        if (species.Any(s => s.Best > t.OutlierScore)) Warn($"Outliers, far above the benchmark's 100: {Named(species.Where(s => s.Best > t.OutlierScore))}.");
        if (species.Any(s => s.Best < t.WeakScore)) Warn($"Weak even in their best scenario: {Named(species.Where(s => s.Best < t.WeakScore).Reverse())}.");
        if (fusion is null) return flags;

        var r = fusion.LevelFightCorrelation.Value;
        if (r < t.CostCorrelationMin) Warn($"Cost model: chimeric level barely predicts fight score (r = {r:0.00}).");
        else Ok($"Cost model: chimeric level tracks fight score (r = {r:0.00}).");
        if (fusion.LoopRate.Value > t.LoopRateMax) Warn($"Loops: {fusion.LoopRate.Value:P1} of offspring were excluded as infinite loops.");
        if (fusion.Categories.FirstOrDefault() is { } top && top.Value.Value > t.DominantCategory) Warn($"Dominant type: {top.Value.Value:P0} of offspring are {TuneParameter.Humanize(top.Name)}.");
        var rare = fusion.Categories.Where(c => c.Value.Value < t.RareCategory).Select(c => $"{TuneParameter.Humanize(c.Name)} ({c.Value.Value:P1} of offspring)").ToList();
        if (rare.Count > 0) Warn($"Rare types: {Few(rare)}.");
        return flags;
    }

    /// <summary>A flag is one line to read, not a list: the tables below it have the rest.</summary>
    private static string Few(IReadOnlyList<string> names, int shown = 3) =>
        string.Join(", ", names.Take(shown)) + (names.Count > shown ? $" and {names.Count - shown} more" : "");
}
