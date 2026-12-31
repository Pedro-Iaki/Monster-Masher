using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.Balance.Profiles;
using Chimera.Balance.Tuning;
using Chimera.Core.Tuning;

namespace Chimera.App.Presenters;

public sealed record ProfileRowVm(string Name, bool Active, bool Selected, int Changes, bool IsDefault, bool Broken);

/// <summary>A category, or an item inside one (a genome, species or scenario).</summary>
/// <param name="Index">What SetCategory or SetItem expects; rows can be hidden, so it is not the position in the list.</param>
public sealed record GroupRowVm(int Index, string Name, int Changes, bool Selected);

/// <summary>One line of the value list.</summary>
public abstract record EditorLine;
public sealed record HeaderLine(string Text) : EditorLine;
public sealed record ValueLine(ValueVm Value) : EditorLine;
/// <summary>Limits edited together: lowest, optional middle, highest.</summary>
public sealed record BandLine(string Name, IReadOnlyList<ValueVm> Parts) : EditorLine;
public sealed record TableHeadLine(string Name, string Help, IReadOnlyList<string> Columns, bool RowNames) : EditorLine;
public sealed record TableRowLine(string Name, IReadOnlyList<ValueVm> Cells) : EditorLine;

public sealed record ProblemVm(string Text, bool Blocking, string? Path, bool CanJump);

public sealed record BatchVm(int Fusions, int RunsPerFight, string Seed, bool WithBaseline,
    bool Running, float Progress, string ProgressText, string? Error, string? CannotRun, int StoredRuns, bool HasNewReport);

public sealed record ProfilesVm(
    IReadOnlyList<ProfileRowVm> Profiles,
    string Name, string Description, bool ReadOnly, bool IsActive, string ActiveName, int Changes, bool CanUndo,
    string Filter, bool OnlyChanged, bool ShowAdvanced, IReadOnlyList<string> Sources, int Source,
    IReadOnlyList<GroupRowVm> Categories, IReadOnlyList<GroupRowVm> Items,
    IReadOnlyList<EditorLine> Lines, string EmptyText, string? JumpTo,
    IReadOnlyList<ProblemVm> Problems,
    BatchVm Batch,
    string? ConfirmDelete, string? Clipboard, string Status);

public abstract record ProfilesIntent
{
    public sealed record Select(string Name) : ProfilesIntent;
    public sealed record New : ProfilesIntent;
    public sealed record Duplicate : ProfilesIntent;
    /// <summary>Asks first; <see cref="AnswerDelete"/> decides.</summary>
    public sealed record Delete : ProfilesIntent;
    public sealed record AnswerDelete(bool Yes) : ProfilesIntent;
    public sealed record Activate : ProfilesIntent;
    public sealed record Rename(string Name) : ProfilesIntent;
    public sealed record Describe(string Text) : ProfilesIntent;
    public sealed record Filter(string Text) : ProfilesIntent;
    public sealed record ToggleOnlyChanged : ProfilesIntent;
    public sealed record ToggleAdvanced : ProfilesIntent;
    public sealed record SetSource(int Index) : ProfilesIntent;
    public sealed record SetCategory(int Index) : ProfilesIntent;
    public sealed record SetItem(int Index) : ProfilesIntent;
    /// <summary>A value picked with a control, always inside the control's range.</summary>
    public sealed record SetValue(string Path, TuneValue Value) : ProfilesIntent;
    /// <summary>A value typed by the user; refused with a reason when it is not allowed.</summary>
    public sealed record TypeValue(string Path, string Text) : ProfilesIntent;
    public sealed record Reset(IReadOnlyList<string> Paths) : ProfilesIntent;
    public sealed record Undo : ProfilesIntent;
    public sealed record JumpTo(string Path) : ProfilesIntent;
    public sealed record CopyChanges : ProfilesIntent;
    public sealed record SetFusions(int Value) : ProfilesIntent;
    public sealed record SetRuns(int Value) : ProfilesIntent;
    public sealed record RerollSeed : ProfilesIntent;
    public sealed record ToggleBaseline : ProfilesIntent;
    public sealed record RunBatch : ProfilesIntent;
    public sealed record CancelBatch : ProfilesIntent;
    /// <summary>Opens the report of the selected profile's newest run.</summary>
    public sealed record OpenReport : ProfilesIntent;
    public sealed record Back : ProfilesIntent;
}

/// <summary>Balance profiles (FR-60..63, FR-66..73): edit values in the app, activate live, run batches.</summary>
public sealed class ProfilesPresenter(AppServices s) : IPresenter<ProfilesVm, ProfilesIntent>
{
    private static readonly TuneCategory[] Categories = Enum.GetValues<TuneCategory>();
    private static readonly string[] Sources = ["All files", "balance.json", "Content files", "Code"];

    private BalanceProfile _selected = s.Balance.Active;
    private TuneCategory _category = TuneCategory.Movement;
    private readonly Dictionary<TuneCategory, string> _item = [];
    private string _filter = "";
    private bool _onlyChanged;
    private bool _advanced;
    private int _source;
    private string? _jumpTo;
    private string? _clipboard;
    private bool _confirmDelete;
    private bool _newReport;
    private string _status = string.Join("  ", s.Balance.LoadWarnings);
    private BalanceController B => s.Balance;

    public void Update(float frameTime)
    {
        var was = B.State;
        B.Poll();
        if (was != BatchState.Running || B.State == BatchState.Running) return;
        if (B.State == BatchState.Failed) _status = "The batch failed: " + B.Error;
        else if (B.LastCompleted is { } run && run.Profile == B.BatchProfile)
        {
            _newReport = true;
            _status = $"Batch of '{run.Profile}' finished in {run.ElapsedSeconds:0} s. Open the report to see the results.";
        }
        else _status = "Batch cancelled.";
    }

    // ------------------------------------------------------------------ view model

    public ProfilesVm BuildViewModel()
    {
        if (!B.Profiles.Contains(_selected)) _selected = B.Profiles[0];
        var profiles = B.Profiles.Select(p => new ProfileRowVm(p.Name, ReferenceEquals(p, B.Active), ReferenceEquals(p, _selected), p.Overrides.Count, p.IsDefault, B.IsBroken(p))).ToList();
        var changed = _selected.Overrides.Keys.Select(B.Catalog.Find).OfType<TuneParameter>().ToList();
        // Searching and "changed" look everywhere; the category list then only says where the changes are.
        var everywhere = _filter.Length > 0 || _onlyChanged;
        var visible = B.Catalog.Parameters.Where(Matches).ToList();
        var filled = visible.Select(p => p.Category).ToHashSet();
        var filtering = everywhere || _source > 0;
        if (filtering && !everywhere && filled.Count > 0 && !filled.Contains(_category)) _category = filled.Min(); // never stay on a hidden one
        var categories = Categories.Where(c => !filtering || filled.Contains(c)).Select(c => new GroupRowVm((int)c, TuneParameter.Humanize(c.ToString()), changed.Count(p => p.Category == c), !everywhere && c == _category)).ToList();

        var items = new List<GroupRowVm>();
        if (!everywhere)
        {
            visible.RemoveAll(p => p.Category != _category);
            var names = visible.Where(p => p.Item.Length > 0).Select(p => p.Item).Distinct().ToList();
            if (names.Count > 0)
            {
                var current = CurrentItem(names);
                items.AddRange(names.Select((n, i) => new GroupRowVm(i, n, changed.Count(p => p.Category == _category && p.Item == n), n == current)));
                visible.RemoveAll(p => p.Item != current);
            }
        }
        var problems = B.Problems(_selected).Select(p => new ProblemVm(p.Message, p.Blocking, p.Path, p.Path is not null && B.Catalog.Find(p.Path) is not null)).ToList();
        var vm = new ProfilesVm(profiles, _selected.Name, _selected.Description, _selected.IsDefault, ReferenceEquals(_selected, B.Active), B.Active.Name,
            _selected.Overrides.Count, B.CanUndo(_selected),
            _filter, _onlyChanged, _advanced, Sources, _source, categories, items,
            Lines(visible, everywhere), EmptyText(everywhere), _jumpTo, problems, Batch(problems),
            _confirmDelete ? $"Delete the profile '{_selected.Name}' and its {_selected.Overrides.Count} changed values? Its stored runs stay." : null,
            _clipboard, _status);
        _jumpTo = _clipboard = null; // one-shot
        return vm;
    }

    private BatchVm Batch(IReadOnlyList<ProblemVm> problems)
    {
        var st = B.Settings;
        var running = B.State == BatchState.Running;
        return new BatchVm(st.Fusions, st.RunsPerFight, st.Seed.ToString(), B.WithBaseline, running, (float)B.Progress.Fraction,
            running ? $"{B.BatchProfile}: {B.Progress.Stage} {B.Progress.Done}/{B.Progress.Total}" : "", B.Error,
            problems.Any(p => p.Blocking) ? "Fix the problems listed above first." : null,
            B.ListRuns().Count(r => r.Profile == _selected.Name), _newReport);
    }

    private bool Matches(TuneParameter p)
    {
        var changed = _selected.Overrides.ContainsKey(p.Path);
        if (_onlyChanged && !changed) return false;
        if (_source > 0 && (int)p.Source != _source - 1) return false;
        if (_filter.Length > 0) return new[] { p.FullName, p.Section, p.Help, p.TableHelp, p.Path }.Any(t => t.Contains(_filter, StringComparison.OrdinalIgnoreCase));
        return _advanced || !p.Advanced || changed; // a changed value is never hidden
    }

    private string EmptyText(bool everywhere) =>
        _onlyChanged && _filter.Length == 0 ? "This profile changes nothing yet."
        : everywhere ? "No values match. Search covers names, descriptions and file paths."
        : _source > 0 ? $"No {TuneParameter.Humanize(_category.ToString()).ToLowerInvariant()} values come from this source."
        : "Only advanced values here. Turn on 'Advanced' to see them.";

    private string CurrentItem(List<string> names) => _item.TryGetValue(_category, out var i) && names.Contains(i) ? i : names[0];

    /// <summary>Turns parameters into lines: bands and tables take several parameters each.</summary>
    private List<EditorLine> Lines(IReadOnlyList<TuneParameter> visible, bool everywhere)
    {
        var lines = new List<EditorLine>();
        var done = new HashSet<string>();
        string? heading = null, table = null;
        foreach (var p in visible)
        {
            if (!done.Add(p.Path)) continue;
            var h = everywhere ? string.Join(": ", new[] { TuneParameter.Humanize(p.Category.ToString()), p.Item, p.Section }.Where(t => t.Length > 0)) : p.Section;
            if (h != heading && h.Length > 0) lines.Add(new HeaderLine(h));
            heading = h;

            var band = p.Band is null ? [] : B.Catalog.Parameters.Where(x => x.Band == p.Band).OrderBy(x => x.Part).ToList();
            if (p.Table is null)
            {
                if (band.Count > 1) lines.Add(new BandLine(BandName(band, everywhere), Take(band)));
                else lines.Add(new ValueLine(Vm(p)));
                continue;
            }
            // Tables always show whole rows, so a filtered cell keeps its context.
            var cells = B.Catalog.Parameters.Where(x => x.Table == p.Table).ToList();
            var rows = cells.GroupBy(x => x.Row).ToList();
            if (table != p.Table)
            {
                table = p.Table;
                var oneColumn = rows[0].Count() == 1;
                lines.Add(new TableHeadLine(p.TableName, p.TableHelp,
                    band.Count > 1 ? [] : oneColumn ? rows.Select(r => r.Key).ToList() : rows[0].Select(x => x.Column).ToList(), !oneColumn));
            }
            if (band.Count > 1) lines.Add(new BandLine(p.Row, Take(band)));
            else if (rows[0].Count() == 1) lines.Add(new TableRowLine("", Take(cells))); // one column reads better as one row
            else lines.Add(new TableRowLine(p.Row, Take(cells.Where(x => x.Row == p.Row))));
        }
        return lines;

        List<ValueVm> Take(IEnumerable<TuneParameter> ps)
        {
            var list = ps.Select(Vm).ToList();
            foreach (var v in list) done.Add(v.Param.Path);
            return list;
        }
    }

    /// <summary>A band is named after its first part; genome bands after what they limit.</summary>
    private static string BandName(IReadOnlyList<TuneParameter> band, bool everywhere) =>
        band[0].Category == TuneCategory.Genomes ? "Value range" : everywhere || band[0].Item.Length == 0 ? band[0].Name : band[0].FullName;

    private ValueVm Vm(TuneParameter p)
    {
        var value = B.Value(_selected, p);
        var changed = _selected.Overrides.TryGetValue(p.Path, out var o);
        var check = p.Check(value);
        var note = check switch
        {
            TuneCheck.Refused => p.RangeMessage + ".",
            TuneCheck.Unusual => "Unusual: outside the range that normally makes sense.",
            _ => null,
        };
        if (o?.Default is { } then && !then.Same(p.Default)) note = (note is null ? "" : note + " ") + $"The default was {p.Format(then)} when this was changed.";
        return new ValueVm(p, value, changed, check, note);
    }

    // ------------------------------------------------------------------ intents

    public void Handle(ProfilesIntent intent)
    {
        switch (intent)
        {
            case ProfilesIntent.Select sel:
                _selected = B.Profiles.FirstOrDefault(p => p.Name == sel.Name) ?? _selected;
                _newReport = false;
                _status = "";
                break;
            case ProfilesIntent.New:
                Try(() => _selected = B.Create(null), () => $"Created '{_selected.Name}'. Click the name to rename it.");
                break;
            case ProfilesIntent.Duplicate:
                Try(() => _selected = B.Create(_selected), () => $"Created '{_selected.Name}'.");
                break;
            case ProfilesIntent.Delete when !_selected.IsDefault:
                _confirmDelete = true;
                break;
            case ProfilesIntent.AnswerDelete answer when _confirmDelete:
                _confirmDelete = false;
                if (!answer.Yes) break;
                var name = _selected.Name;
                Try(() => { B.Delete(_selected); _selected = B.Profiles[0]; }, () => $"Deleted '{name}'.");
                break;
            case ProfilesIntent.Activate:
                _status = B.Activate(_selected)
                    ? $"'{_selected.Name}' is now active: new fusions and (re)started fights use it."
                    : "This profile has problems, so it cannot be active. They are listed above the values.";
                break;
            case ProfilesIntent.Rename r:
                Try(() => { if (!B.Rename(_selected, r.Name) && r.Name.Trim() != _selected.Name) _status = "That name is empty or already taken."; });
                break;
            case ProfilesIntent.Describe d:
                Try(() => B.SetDescription(_selected, d.Text));
                break;
            case ProfilesIntent.Filter f: _filter = f.Text.Trim(); break;
            case ProfilesIntent.ToggleOnlyChanged: _onlyChanged = !_onlyChanged; break;
            case ProfilesIntent.ToggleAdvanced: _advanced = !_advanced; break;
            case ProfilesIntent.SetSource src: _source = src.Index; break;
            case ProfilesIntent.SetCategory c:
                _category = Categories[c.Index];
                _filter = "";
                _onlyChanged = false;
                break;
            case ProfilesIntent.SetItem i:
                _item[_category] = B.Catalog.Parameters.Where(p => p.Category == _category && Matches(p)).Select(p => p.Item).Distinct().ElementAt(i.Index);
                break;
            case ProfilesIntent.SetValue v:
                Set(B.Catalog[v.Path], v.Value);
                break;
            case ProfilesIntent.TypeValue v:
                var param = B.Catalog[v.Path];
                if (param.TryRead(v.Text, out var typed, out var error)) Set(param, typed);
                else _status = $"{param.FullName}: {error} It stays {param.Format(B.Value(_selected, param))}.";
                break;
            case ProfilesIntent.Reset rs:
                Try(() => B.Reset(_selected, rs.Paths));
                break;
            case ProfilesIntent.Undo:
                Try(() => _status = B.Undo(_selected) ? "Undid the last change." : "Nothing to undo.");
                break;
            case ProfilesIntent.JumpTo j when B.Catalog.Find(j.Path) is { } target:
                _category = target.Category;
                if (target.Item.Length > 0) _item[_category] = target.Item;
                (_filter, _onlyChanged, _source, _jumpTo) = ("", false, 0, target.Path);
                _advanced |= target.Advanced;
                break;
            case ProfilesIntent.CopyChanges:
                _clipboard = string.Join("\n", _selected.Overrides.Select(o => B.Catalog.Find(o.Key) is { } p
                    ? $"{p.Location}  {p.Path}  {p.Default} -> {o.Value.Value}   ({p.FullName})" : $"(no longer exists)  {o.Key}  {o.Value.Value}"));
                _status = $"Copied {_selected.Overrides.Count} changes, with the file that holds each default.";
                break;
            case ProfilesIntent.SetFusions f: B.Settings = B.Settings with { Fusions = f.Value }; break;
            case ProfilesIntent.SetRuns rr: B.Settings = B.Settings with { RunsPerFight = rr.Value }; break;
            case ProfilesIntent.RerollSeed: B.Settings = B.Settings with { Seed = (ulong)Random.Shared.Next(1, 100_000) }; break;
            case ProfilesIntent.ToggleBaseline: B.WithBaseline = !B.WithBaseline; break;
            case ProfilesIntent.RunBatch:
                _newReport = false;
                _status = B.StartBatch(_selected) ? "" : B.IsBroken(_selected) ? "Fix the problems listed above first." : "A batch is already running.";
                break;
            case ProfilesIntent.CancelBatch: B.CancelBatch(); break;
            case ProfilesIntent.OpenReport:
                _newReport = false;
                B.ReportRun = B.ListRuns().FirstOrDefault(r => r.Profile == _selected.Name)?.RunId;
                B.BaselineMode = BaselineMode.Automatic;
                s.Navigator.Push(ScreenId.Report);
                break;
            case ProfilesIntent.Back:
                s.Navigator.Back();
                break;
        }
    }

    private void Set(TuneParameter p, TuneValue value)
    {
        if (_selected.IsDefault) { _status = "The Default profile is read-only. Duplicate it to make changes."; return; }
        if (p.Check(value) == TuneCheck.Refused) { _status = $"{p.FullName}: {p.RangeMessage}."; return; }
        Try(() => B.SetValues(_selected, [(p, value)]));
        if (B.IsBroken(_selected)) _status = ReferenceEquals(_selected, B.Active) ? "The game keeps using the last version of this profile that worked." : "";
    }

    /// <summary>Profile files can be locked, read-only or on a full disk: say so instead of closing the app.</summary>
    private void Try(Action action, Func<string>? done = null)
    {
        _status = "";
        try
        {
            action();
            if (done is not null) _status = done();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _status = "Could not save the profile: " + e.Message; }
    }
}
