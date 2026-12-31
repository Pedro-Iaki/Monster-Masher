using Chimera.Balance.Batches;
using Chimera.Balance.Profiles;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;

namespace Chimera.Balance.Reports;

/// <summary>Whether a change moved a figure toward its target.</summary>
public enum Verdict { Neutral, Better, Worse }

/// <summary>Healthy range of a figure; infinite where one side is open.</summary>
public sealed record TargetRange(double Low, double High)
{
    public bool Contains(double v) => v >= Low && v <= High;
    private double Distance(double v) => v < Low ? Low - v : v > High ? v - High : 0;
    public Verdict Judge(Delta d) => Math.Sign(Distance(d.Before.Value) - Distance(d.After.Value)) switch { > 0 => Verdict.Better, < 0 => Verdict.Worse, _ => Verdict.Neutral };
}

public enum FigureKind { Decided, Duration, Spread, CostModel }

/// <summary>One headline number of the report (FR-74).</summary>
public sealed record KeyFigure(FigureKind Kind, Estimate Value, Delta? Delta, TargetRange? Target);

/// <summary>One species and scenario whose score clearly changed.</summary>
public sealed record ScoreChange(string Species, string Scenario, Delta Delta);

/// <summary>A setting that differs between the two runs.</summary>
public sealed record SettingChange(string Path, TuneParameter? Parameter, TuneValue? Before, TuneValue? After);

/// <summary>A run next to its baseline: key figures, clear changes, and whether comparing them is fair (FR-74..76).</summary>
public sealed record RunComparison(
    RunDigest Run,
    RunDigest? Baseline,
    IReadOnlyList<KeyFigure> KeyFigures,
    IReadOnlyList<ScoreChange> BiggestChanges,
    IReadOnlyList<SettingChange> Settings,
    IReadOnlyList<string> Warnings)
{
    public static RunComparison Build(RunDigest run, RunDigest? baseline, TuneCatalog catalog) => new(
        run, baseline, Figures(run, baseline), Changes(run, baseline), Differences(run, baseline, catalog),
        baseline is null ? [] : ComparabilityWarnings(run.Info, baseline.Info));

    public static Delta? Compare(Estimate after, Estimate? before) => before is { } b ? new Delta(b, after) : null;

    private static List<KeyFigure> Figures(RunDigest run, RunDigest? baseline)
    {
        var t = run.Targets;
        var figures = new List<KeyFigure>
        {
            new(FigureKind.Decided, run.Decided, Compare(run.Decided, baseline?.Decided), new TargetRange(t.DecidedMin, t.DecidedMax)),
            new(FigureKind.Duration, run.Duration, Compare(run.Duration, baseline?.Duration), null),
        };
        if (Spread(run) is { } spread) figures.Add(new KeyFigure(FigureKind.Spread, spread, Compare(spread, baseline is null ? null : Spread(baseline)), null));
        if (run.Fusion?.LevelFightCorrelation is { } r)
            figures.Add(new KeyFigure(FigureKind.CostModel, r, Compare(r, baseline?.Fusion?.LevelFightCorrelation), new TargetRange(t.CostCorrelationMin, double.PositiveInfinity)));
        return figures;
    }

    /// <summary>Best score of the strongest species divided by that of the weakest: 1 = everyone is equal.</summary>
    private static Estimate? Spread(RunDigest run)
    {
        if (run.Species.Count < 2) return null;
        var (top, bottom) = (run.Species[0], run.Species[^1]);
        var (a, b) = (top.Scores[top.BestScenario], bottom.Scores[bottom.BestScenario]);
        if (b.Value < 1) return null;
        var ratio = a.Value / b.Value;
        return new Estimate(ratio, ratio * ratio * (a.Variance / (a.Value * a.Value) + b.Variance / (b.Value * b.Value)), Math.Min(a.Freedom, b.Freedom), a.Samples + b.Samples);
    }

    private static List<ScoreChange> Changes(RunDigest run, RunDigest? baseline)
    {
        if (baseline is null) return [];
        var before = baseline.Species.ToDictionary(s => s.Species);
        return (from s in run.Species
                where before.ContainsKey(s.Species)
                from cell in s.Scores
                where before[s.Species].Scores.ContainsKey(cell.Key)
                let delta = new Delta(before[s.Species].Scores[cell.Key], cell.Value)
                where delta.Confidence(run.Targets.HeadlineSigmas) == Confidence.Likely
                orderby Math.Abs(delta.Change) descending
                select new ScoreChange(s.Species, cell.Key, delta)).ToList();
    }

    private static List<SettingChange> Differences(RunDigest run, RunDigest? baseline, TuneCatalog catalog)
    {
        var before = baseline?.Overrides ?? new Dictionary<string, TuneValue>();
        return run.Overrides.Keys.Union(before.Keys).Order(StringComparer.Ordinal)
            .Select(path => (path, p: catalog.Find(path)))
            .Select(x => new SettingChange(x.path, x.p, Value(before, x.path) ?? x.p?.Default, Value(run.Overrides, x.path) ?? x.p?.Default))
            .Where(c => c.Before is not { } b || c.After is not { } a || !a.Same(b)).ToList();

        static TuneValue? Value(IReadOnlyDictionary<string, TuneValue> values, string path) => values.TryGetValue(path, out var v) ? v : null;
    }

    // ------------------------------------------------------------------ fairness

    /// <summary>Why two runs may differ for reasons other than their settings. Empty = a fair comparison.</summary>
    public static List<string> ComparabilityWarnings(RunInfo run, RunInfo baseline)
    {
        var w = new List<string>();
        if (run.Seed != baseline.Seed) w.Add($"Different seeds ({run.Seed} and {baseline.Seed}): the monsters met different opponents, so small differences may be luck.");
        if (run.RunsPerFight != baseline.RunsPerFight) w.Add($"Different numbers of fights per scenario ({run.RunsPerFight} and {baseline.RunsPerFight}): the smaller run is less exact.");
        if (run.Fusions != baseline.Fusions) w.Add($"Different numbers of fusions ({run.Fusions} and {baseline.Fusions}): fusion figures come from different parents.");
        if (run.Fingerprint.Length == 0 || baseline.Fingerprint.Length == 0) w.Add("One run is from before default values were recorded: they may have changed in between.");
        else if (run.Fingerprint != baseline.Fingerprint) w.Add("The game's default values changed between these runs, not only the profile.");
        return w;
    }

    /// <summary>The newest run of the Default profile that is fair to compare with, or null.</summary>
    public static RunInfo? FindBaseline(RunInfo run, IEnumerable<RunInfo> runs) =>
        Matching(run, runs).FirstOrDefault(r => r.Fingerprint == run.Fingerprint) ?? Matching(run, runs).FirstOrDefault(r => r.Fingerprint.Length == 0 || run.Fingerprint.Length == 0);

    private static IEnumerable<RunInfo> Matching(RunInfo run, IEnumerable<RunInfo> runs) => runs
        .Where(r => r.RunId != run.RunId && r.Profile == BalanceProfile.DefaultName && r.Seed == run.Seed && r.Fusions == run.Fusions && r.RunsPerFight == run.RunsPerFight)
        .OrderByDescending(r => r.CreatedUtc);

    public static BatchSettings SettingsOf(RunInfo run) => new(run.Fusions, run.RunsPerFight, (ulong)run.Seed);
}
