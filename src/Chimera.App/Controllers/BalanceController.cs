using Chimera.Balance.Batches;
using Chimera.Balance.Profiles;
using Chimera.Balance.Reports;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;

namespace Chimera.App.Controllers;

public enum BatchState { Idle, Running, Failed }

/// <summary>Which run a report is compared with.</summary>
public enum BaselineMode { Automatic, None, Chosen }

/// <summary>
/// Balance profiles use cases (FB-14): create/edit/activate profiles, run batches in the background,
/// list stored runs and build digests.
/// </summary>
public sealed class BalanceController
{
    private readonly ContentProvider _provider;
    private readonly ProfileStore _profiles;
    private readonly List<(BalanceProfile profile, Dictionary<string, ProfileOverride> overrides)> _undo = [];
    private readonly Dictionary<BalanceProfile, IReadOnlyList<TuneProblem>> _problems = [];
    private readonly Dictionary<string, RunDigest> _digests = [];
    private Task<List<RunInfo>>? _batch;
    private CancellationTokenSource? _cancel;
    private List<RunInfo>? _runs;

    public BalanceController(ContentProvider provider, ProfileStore profiles, RunStore runs)
    {
        _provider = provider;
        _profiles = profiles;
        Runs = runs;
        Profiles = profiles.LoadAll(provider.Catalog, LoadWarnings);
        _provider.Activate(Profiles[0]);
    }

    public List<BalanceProfile> Profiles { get; }
    public RunStore Runs { get; }
    public TuneCatalog Catalog => _provider.Catalog;
    public BalanceProfile Active => _provider.Active;
    /// <summary>Profile files that could not be read.</summary>
    public List<string> LoadWarnings { get; } = [];
    /// <summary>Runs that could not be read, from the last listing.</summary>
    public List<string> RunWarnings { get; } = [];

    public BatchSettings Settings { get; set; } = new(Fusions: 20, RunsPerFight: 2, Seed: 1);
    /// <summary>Also run the Default profile with the same settings when no such run exists yet.</summary>
    public bool WithBaseline { get; set; } = true;
    public BatchState State { get; private set; }
    public BatchProgress Progress { get; private set; } = new();
    public string BatchProfile { get; private set; } = "";
    public string? Error { get; private set; }
    /// <summary>The run the user asked for last (not the baseline that ran with it).</summary>
    public RunInfo? LastCompleted { get; private set; }

    /// <summary>Run shown on the report screen, and what it is compared with.</summary>
    public string? ReportRun { get; set; }
    public BaselineMode BaselineMode { get; set; }
    public string? ChosenBaseline { get; set; }

    // ------------------------------------------------------------------ profiles

    public BalanceProfile Create(BalanceProfile? from)
    {
        var name = UniqueName(from is null || from.IsDefault ? "New profile" : from.Name + " copy");
        var p = from?.Copy(name) ?? new BalanceProfile { Name = name };
        if (from?.IsDefault == true) p.Description = "";
        _profiles.Save(p);
        Profiles.Add(p);
        return p;
    }

    public void Delete(BalanceProfile p)
    {
        if (p.IsDefault) return;
        _profiles.Delete(p.Name);
        Profiles.Remove(p);
        _undo.RemoveAll(u => ReferenceEquals(u.profile, p));
        _problems.Remove(p);
        if (ReferenceEquals(Active, p)) _provider.Activate(Profiles[0]);
    }

    public bool Rename(BalanceProfile p, string name)
    {
        name = name.Trim();
        if (p.IsDefault || name.Length == 0 || name == BalanceProfile.DefaultName || Profiles.Any(x => x != p && x.Name == name)) return false;
        _profiles.Rename(p, name);
        return true;
    }

    public void SetDescription(BalanceProfile p, string text)
    {
        if (p.IsDefault) return;
        p.Description = text;
        _profiles.Save(p);
    }

    public bool Activate(BalanceProfile p) => _provider.Activate(p);

    public TuneValue Value(BalanceProfile p, TuneParameter param) => p.Overrides.TryGetValue(param.Path, out var o) ? o.Value : param.Default;

    /// <summary>
    /// Sets values together (a band moves as one). Values equal to the default remove the override. Applies
    /// live if the profile is active and still valid. Values outside the hard range are for the caller to refuse.
    /// </summary>
    public void SetValues(BalanceProfile p, IEnumerable<(TuneParameter param, TuneValue value)> values) => Edit(p, () =>
    {
        foreach (var (param, value) in values) p.Set(param, value);
    });

    public void Reset(BalanceProfile p, IEnumerable<string> paths) => Edit(p, () =>
    {
        foreach (var path in paths) p.Overrides.Remove(path);
    });

    public bool CanUndo(BalanceProfile p) => _undo.Any(u => ReferenceEquals(u.profile, p));

    /// <summary>Takes back the last value edit of a profile (this session only).</summary>
    public bool Undo(BalanceProfile p)
    {
        var last = _undo.FindLastIndex(u => ReferenceEquals(u.profile, p));
        if (last < 0) return false;
        p.Overrides.Clear();
        foreach (var (path, o) in _undo[last].overrides) p.Overrides[path] = o;
        _undo.RemoveAt(last);
        Apply(p);
        return true;
    }

    private void Edit(BalanceProfile p, Action change)
    {
        if (p.IsDefault) return;
        var before = new Dictionary<string, ProfileOverride>(p.Overrides);
        change();
        if (before.Count == p.Overrides.Count && before.All(o => p.Overrides.TryGetValue(o.Key, out var now) && now == o.Value)) return;
        _undo.Add((p, before));
        Apply(p);
    }

    private void Apply(BalanceProfile p)
    {
        _problems.Remove(p);
        _profiles.Save(p);
        if (ReferenceEquals(p, Active)) _provider.Activate(p);
    }

    /// <summary>What is wrong with a profile. Blocking problems prevent activating and running it.</summary>
    public IReadOnlyList<TuneProblem> Problems(BalanceProfile p) =>
        _problems.TryGetValue(p, out var known) ? known : _problems[p] = TuneOverrides.Apply(Catalog, p.Values).Problems;

    public bool IsBroken(BalanceProfile p) => Problems(p).Any(x => x.Blocking);

    private string UniqueName(string stem)
    {
        var name = stem;
        for (var i = 2; Profiles.Any(p => p.Name == name); i++) name = $"{stem} {i}";
        return name;
    }

    // ------------------------------------------------------------------ batches and runs

    public bool StartBatch(BalanceProfile p)
    {
        if (IsBroken(p)) return false;
        var wanted = new RunInfo("", p.Name, default, (long)Settings.Seed, Settings.Fusions, Settings.RunsPerFight, 0, RunInfo.CurrentFormat, Catalog.Fingerprint);
        var addBaseline = WithBaseline && !p.IsDefault && RunComparison.FindBaseline(wanted, ListRuns().Where(r => r.Fingerprint == Catalog.Fingerprint)) is null;
        return Start(addBaseline ? [Profiles[0], p] : [p], Settings);
    }

    /// <summary>Runs the Default profile with the settings of an existing run, so the two compare fairly.</summary>
    public bool StartBaseline(RunInfo run) => Start([Profiles[0]], RunComparison.SettingsOf(run), report: false);

    private bool Start(IReadOnlyList<BalanceProfile> profiles, BatchSettings settings, bool report = true)
    {
        if (State == BatchState.Running) return false;
        var snapshots = profiles.Select(p => p.Copy(p.Name)).ToList(); // later edits don't leak into a running batch
        var progress = Progress = new BatchProgress();
        var ct = (_cancel = new CancellationTokenSource()).Token;
        BatchProfile = snapshots[0].Name;
        Error = null;
        State = BatchState.Running;
        _reportWhenDone = report;
        _batch = Task.Run(() =>
        {
            var done = new List<RunInfo>();
            foreach (var p in snapshots)
            {
                BatchProfile = p.Name;
                done.Add(Runs.Write(BatchRunner.Run(Catalog, p, settings, progress, ct)));
            }
            return done;
        });
        return true;
    }

    private bool _reportWhenDone;

    public void CancelBatch() => _cancel?.Cancel();

    public void Poll()
    {
        if (State != BatchState.Running || _batch is not { IsCompleted: true }) return;
        State = BatchState.Idle;
        if (_batch.IsCompletedSuccessfully) { if (_reportWhenDone) LastCompleted = _batch.Result[^1]; }
        else if (_cancel is not { IsCancellationRequested: true })
        {
            Error = _batch.Exception?.GetBaseException().Message ?? "Batch failed";
            State = BatchState.Failed;
        }
        _batch = null;
        _runs = null;
    }

    public IReadOnlyList<RunInfo> ListRuns()
    {
        if (_runs is not null) return _runs;
        RunWarnings.Clear();
        return _runs = Runs.ListRuns(RunWarnings);
    }

    public void DeleteRun(string runId)
    {
        Runs.Delete(runId);
        _digests.Remove(runId);
        _runs = null;
    }

    public RunDigest Digest(RunInfo info) =>
        _digests.TryGetValue(info.RunId, out var d) ? d : _digests[info.RunId] = RunDigestBuilder.Build(Runs, info, Catalog);

    /// <summary>The run that a report compares with, following <see cref="BaselineMode"/>.</summary>
    public RunInfo? BaselineFor(RunInfo run) => BaselineMode switch
    {
        BaselineMode.None => null,
        BaselineMode.Chosen => ListRuns().FirstOrDefault(r => r.RunId == ChosenBaseline && r.RunId != run.RunId),
        _ => RunComparison.FindBaseline(run, ListRuns()),
    };
}
