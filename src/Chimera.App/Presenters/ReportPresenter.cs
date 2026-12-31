using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.Balance.Reports;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;

namespace Chimera.App.Presenters;

public sealed record ReportRunRowVm(string RunId, string Title, string Subtitle, bool IsShown, bool IsBaseline, bool IsDefaultProfile);

/// <summary>A change next to a value. Faded = it may be luck. Verdict only where a target exists.</summary>
public sealed record DeltaVm(string Text, double Change, Verdict Verdict, bool Likely);

/// <summary>Positions 0..1 on a small bar: the target zone, this run and the baseline.</summary>
public sealed record GaugeVm(double Low, double High, double Value, double? Before);

public sealed record FigureVm(string Name, string Value, string Was, DeltaVm? Delta, string Confidence, string Target, GaugeVm? Gauge, string Tooltip);
public sealed record ChangeVm(string Name, string Before, string After, DeltaVm Delta, string Tooltip);
public enum ScoreLevel { Weak, Normal, Strong, Outlier }
public sealed record CellVm(string Text, DeltaVm? Delta, ScoreLevel Level, string Tooltip);
public sealed record SpeciesVm(string Name, IReadOnlyList<CellVm?> Cells);
/// <summary>One line of the dot chart.</summary>
public sealed record DotVm(string Name, double Value, double? Before, DeltaVm? Delta, string Tooltip);
public sealed record PacingVm(string Scenario, string Length, DeltaVm? LengthDelta, string Decided, DeltaVm? DecidedDelta, GaugeVm Gauge, string Tooltip);
public sealed record BarVm(string Label, double Value, double? Before, string Text, DeltaVm? Delta, string Tooltip);
public sealed record BarGroupVm(string Title, string Help, double Max, IReadOnlyList<BarVm> Bars);
public sealed record SettingVm(string Name, string Before, string After, string Tooltip);

public sealed record ReportVm(
    IReadOnlyList<ReportRunRowVm> Runs, bool AutomaticBaseline,
    string Title, string Subtitle, string? BaselineTitle, string NoBaselineText, bool CanRunBaseline,
    bool Running, float Progress, string ProgressText,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<FigureVm> Figures,
    IReadOnlyList<ChangeVm> Changes, int MoreChanges,
    IReadOnlyList<Flag> Flags,
    IReadOnlyList<string> Columns, int Mode, IReadOnlyList<SpeciesVm> Species,
    IReadOnlyList<string> DotScenarios, int DotScenario, IReadOnlyList<DotVm> Dots, double DotMax,
    IReadOnlyList<PacingVm> Pacing,
    IReadOnlyList<FigureVm> Fusion, IReadOnlyList<BarGroupVm> FusionBars,
    IReadOnlyList<SettingVm> Settings,
    string? ConfirmDelete, string? Error);

public abstract record ReportIntent
{
    public sealed record Show(string RunId) : ReportIntent;
    /// <summary>Compares with this run; choosing the current baseline again returns to the automatic one.</summary>
    public sealed record SetBaseline(string RunId) : ReportIntent;
    public sealed record SetComparing(bool On) : ReportIntent;
    public sealed record RunBaseline : ReportIntent;
    public sealed record CancelBatch : ReportIntent;
    public sealed record SetMode(int Mode) : ReportIntent;
    public sealed record SetDotScenario(int Index) : ReportIntent;
    public sealed record Delete(string RunId) : ReportIntent;
    public sealed record AnswerDelete(bool Yes) : ReportIntent;
    public sealed record Back : ReportIntent;
}

/// <summary>Readable report of a batch run next to its baseline (FR-65, FR-74..76).</summary>
public sealed class ReportPresenter(AppServices s) : IPresenter<ReportVm, ReportIntent>
{
    private const int ShownChanges = 6;
    private string? _error;
    private string? _notice;
    private string? _deleting;
    private int _mode;
    private int _dotScenario;
    private (RunDigest run, RunDigest? baseline, RunComparison comparison)? _comparison;
    private BalanceController B => s.Balance;

    public void Update(float frameTime) => B.Poll();

    public ReportVm BuildViewModel()
    {
        var runs = B.ListRuns();
        var shown = runs.FirstOrDefault(r => r.RunId == B.ReportRun) ?? runs.FirstOrDefault();
        B.ReportRun = shown?.RunId;
        var baselineInfo = shown is null ? null : B.BaselineFor(shown);
        var rows = runs.Select(r => new ReportRunRowVm(r.RunId, r.Profile, $"{r.CreatedUtc.ToLocalTime():MMM d HH:mm}, seed {r.Seed}", r.RunId == shown?.RunId, r.RunId == baselineInfo?.RunId, r.Profile == Balance.Profiles.BalanceProfile.DefaultName)).ToList();

        RunComparison? c = null;
        try
        {
            if (shown is not null) c = Compare(B.Digest(shown), baselineInfo is null ? null : B.Digest(baselineInfo));
            _error = null;
        }
        // Parquet.Net reports damaged files with many exception types; the other runs must stay usable.
        catch (Exception e) { _error = "Could not read this run: " + e.Message; }

        var running = B.State == BatchState.Running;
        var warnings = B.RunWarnings.ToList();
        if (_notice is not null) warnings.Add(_notice);
        if (B.State == BatchState.Failed) warnings.Add("The last batch failed: " + B.Error);
        var deleting = runs.FirstOrDefault(r => r.RunId == _deleting);
        var empty = new ReportVm(rows, B.BaselineMode == BaselineMode.Automatic, shown?.Profile ?? "No runs yet", shown is null ? "Run a batch from the Balance profiles screen." : "", null, "", false,
            running, (float)B.Progress.Fraction, running ? $"{B.BatchProfile}: {B.Progress.Stage} {B.Progress.Done}/{B.Progress.Total}" : "",
            warnings, [], [], 0, [], [], _mode, [], [], 0, [], 1, [], [], [], [],
            deleting is null ? null : $"Delete the run of '{deleting.Profile}' from {deleting.CreatedUtc.ToLocalTime():MMM d HH:mm}? Its data is removed from disk.", _error);
        if (c is null || _error is not null) return empty;

        var info = c.Run.Info;
        var b = c.Baseline?.Info;
        warnings.AddRange(c.Warnings);
        var isDefault = info.Profile == Balance.Profiles.BalanceProfile.DefaultName;
        var dots = Dots(c);
        return empty with
        {
            Title = info.Profile,
            Subtitle = $"{info.CreatedUtc.ToLocalTime():MMM d yyyy, HH:mm}   |   seed {info.Seed}   |   {info.RunsPerFight} fights per species and scenario   |   {info.Fusions} fusions   |   took {info.ElapsedSeconds:0} s",
            BaselineTitle = b is null ? null : $"compared with {b.Profile} ({b.CreatedUtc.ToLocalTime():MMM d HH:mm}, seed {b.Seed})",
            NoBaselineText = B.BaselineMode == BaselineMode.None ? "Comparison is off." : isDefault ? "This is the Default profile. Choose another run on the left to compare it with."
                : "No Default run has the same seed, size and default values, so there is nothing fair to compare with.",
            CanRunBaseline = !isDefault && !running && B.BaselineMode != BaselineMode.None && (b is null || c.Warnings.Count > 0),
            Warnings = warnings,
            Figures = c.KeyFigures.Select(f => Figure(f, c.Run.Targets)).ToList(),
            Changes = c.BiggestChanges.Take(ShownChanges).Select(x => new ChangeVm($"{SpeciesName(x.Species)}, {ScenarioName(x.Scenario).ToLowerInvariant()}",
                $"{x.Delta.Before.Value:0}", $"{x.Delta.After.Value:0}", Delta(x.Delta, Points, c.Run.Targets.LikelySigmas)!,
                ScoreTooltip(x.Delta.After, x.Delta, c.Run.Targets.LikelySigmas))).ToList(),
            MoreChanges = Math.Max(0, c.BiggestChanges.Count - ShownChanges),
            Flags = c.Run.Flags,
            Columns = ["Best", .. c.Run.Scenarios.Select(ScenarioName)],
            Species = c.Run.Species.Select(r => SpeciesRow(r, c)).ToList(),
            DotScenarios = ["All scenarios", .. c.Run.Scenarios.Select(ScenarioName)],
            DotScenario = _dotScenario,
            Dots = dots,
            DotMax = Math.Max(150, dots.Select(d => Math.Max(d.Value, d.Before ?? 0)).DefaultIfEmpty(0).Max() * 1.05),
            Pacing = c.Run.Pacing.Select(p => Pacing(p, c)).ToList(),
            Fusion = FusionFigures(c),
            FusionBars = FusionBars(c),
            Settings = c.Settings.Select(Setting).ToList(),
        };
    }

    private RunComparison Compare(RunDigest run, RunDigest? baseline)
    {
        if (_comparison is { } known && ReferenceEquals(known.run, run) && ReferenceEquals(known.baseline, baseline)) return known.comparison;
        var c = RunComparison.Build(run, baseline, B.Catalog);
        _comparison = (run, baseline, c);
        return c;
    }

    private string SpeciesName(string id) => B.Catalog.Base.Species.FirstOrDefault(x => x.Id == id)?.Name ?? id;
    private string ScenarioName(string id) => B.Catalog.Base.Scenarios.FirstOrDefault(x => x.Id == id)?.Name ?? id;

    // ------------------------------------------------------------------ text

    private static string Points(double v) => v.ToString("+0;-0;0");
    private static string SharePoints(double v) => (v * 100).ToString("+0.#;-0.#;0") + " pts";
    private static string Seconds(double v) => v.ToString("+0.0;-0.0;0.0") + " s";

    private static DeltaVm? Delta(Delta? d, Func<double, string> text, double sigmas, TargetRange? target = null) =>
        d is not { } x ? null : new DeltaVm(text(x.Change), x.Change, target?.Judge(x) ?? Verdict.Neutral, x.Confidence(sigmas) == Confidence.Likely);

    private static string ConfidenceText(Delta? d, double sigmas) => d?.Confidence(sigmas) switch
    {
        null => "",
        _ when d.Value.Change == 0 => "no change",
        Confidence.Likely => "likely",
        Confidence.Unclear => "may be luck",
        _ => "too few fights to tell",
    };

    /// <summary>The numbers behind a figure: now, before, change, how sure, how many samples.</summary>
    private static string Numbers(Estimate now, Delta? d, Func<double, string> value, Func<double, string> change, double sigmas, string unit)
    {
        string Line(Estimate e) => value(e.Value) + (e.HasError ? $"  (give or take {value(2 * e.StandardError)}, {e.Samples} {unit})" : $"  ({e.Samples} {unit})");
        if (d is not { } x) return "\nThis run  " + Line(now);
        var percent = x.Percent is { } p ? $", {p:+0;-0;0}%" : "";
        var how = x.Confidence(sigmas) switch
        {
            _ when x.Change == 0 => "No change.",
            Confidence.Likely => "Likely a real change: it is clearly larger than the luck between runs.",
            Confidence.Unclear => "May be luck: runs of the same profile differ this much. More fights per scenario would tell.",
            _ => "Unknown: with one fight per scenario there is no way to tell change from luck.",
        };
        return $"\nThis run  {Line(now)}\nBaseline  {Line(x.Before)}\nChange  {change(x.Change)}{percent}\n{how}";
    }

    private static string ScoreTooltip(Estimate now, Delta? d, double sigmas) =>
        "Damage, healing, kills, survival and wins combined. 100 = the benchmark monster in the same scenario." + "\n" + Numbers(now, d, v => $"{v:0}", Points, sigmas, "fights");

    // ------------------------------------------------------------------ sections

    private sealed record FigureText(string Name, string Help, Func<double, string> Value, Func<double, string> Change, double GaugeMax = 0);

    private static readonly Dictionary<FigureKind, FigureText> KeyFigures = new()
    {
        [FigureKind.Decided] = new("Fights decided in time", "Share of fights with a winner before the time limit, over all scenarios.", v => $"{v:P0}", SharePoints, 1),
        [FigureKind.Duration] = new("Average fight length", "Average length of a fight over all scenarios. Undecided fights count with their full time limit.", v => $"{v:0.0} s", Seconds),
        [FigureKind.Spread] = new("Strongest vs weakest", "Best score of the strongest species divided by that of the weakest. x1 = all species are equally strong.", v => $"x{v:0.0}", v => v.ToString("+0.0;-0.0;0.0")),
        [FigureKind.CostModel] = new("Cost predicts power", "Correlation between the chimeric level of offspring and their fight score. 0 = the cost says nothing about strength, 1 = it says everything.", v => $"{v:0.00}", v => v.ToString("+0.00;-0.00;0.00"), 1),
    };

    private static FigureVm Figure(KeyFigure f, ReportTargets targets) =>
        Figure(KeyFigures[f.Kind], f.Value, f.Delta, f.Target, targets.HeadlineSigmas, f.Kind == FigureKind.CostModel ? "offspring" : "fights");

    private static FigureVm Figure(FigureText t, Estimate value, Delta? d, TargetRange? target, double sigmas, string unit)
    {
        var targetText = target is null ? "" : double.IsInfinity(target.High) ? $"target above {t.Value(target.Low)}" : target.Low <= 0 ? $"target below {t.Value(target.High)}" : $"target {t.Value(target.Low)} to {t.Value(target.High)}";
        var gauge = target is null || t.GaugeMax <= 0 ? null
            : new GaugeVm(target.Low / t.GaugeMax, Math.Min(1, target.High / t.GaugeMax), value.Value / t.GaugeMax, d?.Before.Value / t.GaugeMax);
        return new FigureVm(t.Name, t.Value(value.Value), d is { } x ? "was " + t.Value(x.Before.Value) : "", Delta(d, t.Change, sigmas, target), ConfidenceText(d, sigmas),
            targetText, gauge, t.Help + (targetText.Length > 0 ? $"\nHealthy: {targetText["target ".Length..]}. Change targets under 'Report' in a profile." : "") + "\n" + Numbers(value, d, t.Value, t.Change, sigmas, unit));
    }

    private SpeciesVm SpeciesRow(SpeciesRow r, RunComparison c)
    {
        var t = c.Run.Targets;
        var before = c.Baseline?.Species.FirstOrDefault(x => x.Species == r.Species);
        var cells = new List<CellVm?>
        {
            // No delta: the best scenario may differ between runs, and comparing across scenarios misleads.
            new($"{r.Best:0}", null, Level(r.Best, t), $"Highest score of {SpeciesName(r.Species)}, in {ScenarioName(r.BestScenario)}. 100 = the benchmark monster."),
        };
        foreach (var scenario in c.Run.Scenarios)
        {
            if (!r.Scores.TryGetValue(scenario, out var score)) { cells.Add(null); continue; }
            var d = before is not null && before.Scores.TryGetValue(scenario, out var old) ? new Delta(old, score) : (Delta?)null;
            var delta = Delta(d, Points, t.LikelySigmas);
            var tip = $"{SpeciesName(r.Species)} in {ScenarioName(scenario)}\n" + ScoreTooltip(score, d, t.LikelySigmas);
            cells.Add(_mode switch
            {
                1 when d is not null => new CellVm(delta!.Text, delta with { Text = "" }, Level(score.Value, t), tip),
                2 when d is { } x => new CellVm(x.Percent is { } p ? $"{p:+0;-0;0}%" : "-", delta! with { Text = "" }, Level(score.Value, t), tip),
                _ => new CellVm($"{score.Value:0}", delta, Level(score.Value, t), tip),
            });
        }
        return new SpeciesVm(SpeciesName(r.Species), cells);
    }

    private static ScoreLevel Level(double v, ReportTargets t) =>
        v > t.OutlierScore ? ScoreLevel.Outlier : v > t.StrongScore ? ScoreLevel.Strong : v < t.WeakScore ? ScoreLevel.Weak : ScoreLevel.Normal;

    private List<DotVm> Dots(RunComparison c)
    {
        var scenarios = c.Run.Scenarios.ToList();
        if (_dotScenario > scenarios.Count) _dotScenario = 0;
        Estimate? Score(SpeciesRow? r) => r is null ? null : _dotScenario == 0 ? r.Average : r.Scores.TryGetValue(scenarios[_dotScenario - 1], out var e) ? e : null;
        var sigmas = c.Run.Targets.LikelySigmas;
        return c.Run.Species.Select(r => (r, now: Score(r), before: Score(c.Baseline?.Species.FirstOrDefault(x => x.Species == r.Species))))
            .Where(x => x.now is not null)
            .Select(x => (x.r, now: x.now!.Value, d: RunComparison.Compare(x.now!.Value, x.before)))
            .OrderByDescending(x => x.d is { } d ? Math.Abs(d.Change) : x.now.Value)
            .Select(x => new DotVm(SpeciesName(x.r.Species), x.now.Value, x.d?.Before.Value, Delta(x.d, Points, sigmas),
                $"{SpeciesName(x.r.Species)}, {(_dotScenario == 0 ? "average of all scenarios" : ScenarioName(scenarios[_dotScenario - 1]))}\n" + ScoreTooltip(x.now, x.d, sigmas))).ToList();
    }

    private PacingVm Pacing(PacingRow p, RunComparison c)
    {
        var t = c.Run.Targets;
        var target = new TargetRange(t.DecidedMin, t.DecidedMax);
        var q = c.Baseline?.Pacing.FirstOrDefault(x => x.Scenario == p.Scenario);
        var length = RunComparison.Compare(p.Duration, q?.Duration);
        var decided = RunComparison.Compare(p.Decided, q?.Decided);
        static string Share(double v) => $"{v:P0}";
        return new PacingVm(ScenarioName(p.Scenario), $"{p.Duration.Value:0.0} of {p.TimeLimit:0} s", Delta(length, Seconds, t.LikelySigmas),
            Share(p.Decided.Value), Delta(decided, SharePoints, t.LikelySigmas, target),
            new GaugeVm(t.DecidedMin, t.DecidedMax, p.Decided.Value, q?.Decided.Value),
            $"Share of {ScenarioName(p.Scenario)} fights with a winner before the {p.TimeLimit:0} s limit. Healthy: {t.DecidedMin:P0} to {t.DecidedMax:P0}.\n"
            + Numbers(p.Decided, decided, Share, SharePoints, t.LikelySigmas, "fights") + "\n\nFight length" + Numbers(p.Duration, length, v => $"{v:0.0} s", Seconds, t.LikelySigmas, "fights"));
    }

    private static List<FigureVm> FusionFigures(RunComparison c)
    {
        if (c.Run.Fusion is not { } f) return [];
        var g = c.Baseline?.Fusion;
        var t = c.Run.Targets;
        FigureVm Make(FigureText text, Estimate now, Estimate? before, TargetRange? target = null) =>
            Figure(text, now, RunComparison.Compare(now, before), target, t.LikelySigmas, "offspring");
        return
        [
            Make(new("Valid offspring", "Share of generated offspring that could be used. The rest broke a rule or looped forever.", v => $"{v:P0}", SharePoints), f.ValidRate, g?.ValidRate),
            Make(new("Infinite loops", "Share of offspring excluded because their traits trigger each other without end.", v => $"{v:P1}", SharePoints), f.LoopRate, g?.LoopRate, new TargetRange(0, t.LoopRateMax)),
            Make(new("Average fight score", "Average best scenario score of valid offspring. 100 = the benchmark monster.", v => $"{v:0}", Points), f.MeanFight, g?.MeanFight),
            Make(new("Average final score", "Fight score plus genetic material: what the mixer ranks offspring by.", v => $"{v:0}", Points), f.MeanFinal, g?.MeanFinal),
        ];
    }

    private static List<BarGroupVm> FusionBars(RunComparison c)
    {
        if (c.Run.Fusion is not { } f) return [];
        var g = c.Baseline?.Fusion;
        var sigmas = c.Run.Targets.LikelySigmas;
        List<BarVm> Bars(IReadOnlyList<ShareRow> rows, IReadOnlyList<ShareRow>? old, Func<string, string> label, Func<double, string> value, Func<double, string> change, bool share)
        {
            // A type that vanished still belongs in the picture, as an empty bar.
            var names = rows.Select(r => r.Name).Concat(share && old is not null ? old.Select(r => r.Name).Except(rows.Select(r => r.Name)) : []);
            return names.Select(n =>
            {
                var now = rows.FirstOrDefault(r => r.Name == n);
                var before = old?.FirstOrDefault(r => r.Name == n);
                var estimate = now?.Value ?? Estimate.Unknown(0, 0);
                var d = RunComparison.Compare(estimate, before?.Value ?? (share && old is not null ? Estimate.Unknown(0, 0) : null));
                return new BarVm(label(n), estimate.Value, d?.Before.Value, value(estimate.Value), Delta(d, change, sigmas),
                    $"{label(n)}\n" + Numbers(estimate, d, value, change, sigmas, "offspring"));
            }).ToList();
        }
        var types = Bars(f.Categories, g?.Categories, TuneParameter.Humanize, v => $"{v:P0}", SharePoints, true);
        var mutation = Bars(f.FightByMutation, g?.FightByMutation, n => n, v => $"{v:0}", Points, false);
        var level = Bars(f.FightByLevel, g?.FightByLevel, n => n.TrimEnd('+') + " and up", v => $"{v:0}", Points, false);
        static double Max(IEnumerable<BarVm> bars) => bars.Select(b => Math.Max(b.Value, b.Before ?? 0)).Append(1e-6).Max();
        var fight = Max(mutation.Concat(level));
        return
        [
            new("Monster types", "Share of valid offspring of each type. The type is the one of the scenario they score best in.", Max(types), types),
            new("Fight score by mutation", "Average fight score of offspring for each mutation setting.", fight, mutation),
            new("Fight score by chimeric level", "Average fight score of offspring by chimeric level. It should rise: more expensive monsters should be stronger.", fight, level),
        ];
    }

    private static SettingVm Setting(SettingChange x)
    {
        string Text(TuneValue? v) => v is null ? "default" : x.Parameter?.Format(v.Value) ?? v.Value.ToString();
        return new SettingVm(x.Parameter?.FullName ?? x.Path, Text(x.Before), Text(x.After),
            x.Parameter is { } p ? $"{(p.Help.Length > 0 ? p.Help : p.TableHelp)}\n\nDefined in {p.Location}   |   {p.Path}" : "This value no longer exists in the game.");
    }

    // ------------------------------------------------------------------ intents

    public void Handle(ReportIntent intent)
    {
        _notice = null;
        switch (intent)
        {
            case ReportIntent.Show show:
                B.ReportRun = show.RunId;
                if (B.ChosenBaseline == show.RunId) B.BaselineMode = BaselineMode.Automatic;
                break;
            case ReportIntent.SetBaseline baseline:
                var again = B.BaselineMode == BaselineMode.Chosen && B.ChosenBaseline == baseline.RunId;
                (B.BaselineMode, B.ChosenBaseline) = again ? (BaselineMode.Automatic, null) : (BaselineMode.Chosen, baseline.RunId);
                break;
            case ReportIntent.SetComparing on:
                B.BaselineMode = on.On ? BaselineMode.Automatic : BaselineMode.None;
                break;
            case ReportIntent.RunBaseline when B.ListRuns().FirstOrDefault(r => r.RunId == B.ReportRun) is { } run:
                B.BaselineMode = BaselineMode.Automatic;
                B.StartBaseline(run);
                break;
            case ReportIntent.CancelBatch: B.CancelBatch(); break;
            case ReportIntent.SetMode m: _mode = m.Mode; break;
            case ReportIntent.SetDotScenario d: _dotScenario = d.Index; break;
            case ReportIntent.Delete d: _deleting = d.RunId; break;
            case ReportIntent.AnswerDelete answer when _deleting is { } id:
                _deleting = null;
                if (!answer.Yes) break;
                try { B.DeleteRun(id); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _notice = "Could not delete the run: " + e.Message; }
                break;
            case ReportIntent.Back: s.Navigator.Back(); break;
        }
    }
}
