using Chimera.App.Formatting;
using Chimera.App.Framework;
using Chimera.Core.Fusion;

namespace Chimera.App.Presenters;

public sealed record ScenarioBarVm(string Name, double Score, bool Best);

public sealed record AlternativeVm(int Index, int Rank, string Category, double Final, double Fight, double Material, double MaterialWeight,
    double Level, int Mutated, IReadOnlyList<ScenarioBarVm> Scenarios, MonsterCardVm Card);

public sealed record OffspringRowVm(int Index, string Rank, string Name, string Final, string Fight, string Material,
    string Category, string Level, string Mutated, string? Excluded, bool IsAlternative);

public sealed record FusionResultsVm(
    string Summary,
    IReadOnlyList<AlternativeVm> Alternatives,
    bool ShowAll,
    IReadOnlyList<OffspringRowVm> Rows,
    AlternativeVm? Inspected,
    IReadOnlyList<string> InspectedNotes,
    int? AdoptedIndex,
    string Status);

public abstract record ResultsIntent
{
    public sealed record Adopt(int Index) : ResultsIntent;
    public sealed record Test(int Index) : ResultsIntent;
    public sealed record ToggleAll : ResultsIntent;
    public sealed record Inspect(int Index) : ResultsIntent;
    public sealed record Back : ResultsIntent;
    public sealed record ToHub : ResultsIntent;
}

/// <summary>Fusion results (FR-42, US-2): alternatives, every offspring, adopt, test in arena.</summary>
public sealed class FusionResultsPresenter(AppServices s) : IPresenter<FusionResultsVm, ResultsIntent>
{
    private bool _showAll;
    private int? _inspected;
    private int? _adopted;
    private string _status = "";
    private FusionResult? _result;

    public void OnEnter()
    {
        if (!ReferenceEquals(_result, s.Fusion.Result))
        {
            _result = s.Fusion.Result;
            _adopted = null;
            _inspected = null;
            _status = "";
        }
    }

    public FusionResultsVm BuildViewModel()
    {
        var r = _result;
        if (r is null) return new FusionResultsVm("No fusion yet.", [], false, [], null, [], null, "");
        var summary = $"{r.Request.ParentA.Name} + {r.Request.ParentB.Name}:  {r.Generated} generated, {r.Valid} valid, " +
                      $"{r.ExcludedLoops} excluded for infinite loops, {r.DiscardedInvalid} invalid  |  {r.Elapsed.TotalSeconds:0.0}s  |  " +
                      $"quality {r.Request.Parameters.Quality}, mutation {r.Request.Parameters.Mutation}, integrity {r.Request.Parameters.Integrity:P0}, count {r.Request.Parameters.GenomeCountPct:P0}";
        var alternatives = r.Alternatives.Select(Alt).ToList();
        var altIdx = r.Alternatives.Select(a => a.Index).ToHashSet();
        var rows = r.All.OrderBy(o => o.Excluded).ThenBy(o => o.Rank == 0 ? int.MaxValue : o.Rank).Select(o => new OffspringRowVm(
            o.Index, o.Excluded ? "-" : o.Rank.ToString(), o.Blueprint.Name,
            GenomeFormatter.Num(o.FinalScore, "0"), GenomeFormatter.Num(o.FightScore, "0"), GenomeFormatter.Num(o.MaterialScore, "0"),
            o.Excluded ? "-" : o.Category.ToString(), GenomeFormatter.Num(o.ChimericLevel, "0.0"), o.MutatedCount.ToString(),
            o.ExclusionReason, altIdx.Contains(o.Index))).ToList();
        var inspected = _inspected is { } i ? r.All.FirstOrDefault(o => o.Index == i) : null;
        return new FusionResultsVm(summary, alternatives, _showAll, rows,
            inspected is null ? null : Alt(inspected), inspected?.Notes ?? [], _adopted, _status);
    }

    private AlternativeVm Alt(OffspringReport o)
    {
        var bars = new List<ScenarioBarVm>();
        if (o.Evaluation is { } e)
        {
            var best = e.Scenarios.Count > 0 ? e.Scenarios.MaxBy(x => x.Score)!.ScenarioId : "";
            bars.AddRange(e.Scenarios.Select(x => new ScenarioBarVm(s.Content.GetScenario(x.ScenarioId).Name, x.Score, x.ScenarioId == best)));
        }
        return new AlternativeVm(o.Index, o.Rank, o.Excluded ? "Excluded" : o.Category.ToString(), o.FinalScore, o.FightScore, o.MaterialScore,
            s.Content.Balance.Scoring.MaterialWeight,
            o.ChimericLevel, o.MutatedCount, bars, s.Cards.Build(o.Blueprint));
    }

    public void Handle(ResultsIntent intent)
    {
        var r = _result;
        switch (intent)
        {
            case ResultsIntent.Adopt a when r is not null && _adopted is null:
                var offspring = r.All.First(o => o.Index == a.Index).Blueprint;
                var consumed = s.Fusion.ConsumableParents(s.Collection).ToList();
                s.Collection.Adopt(offspring, consumed);
                if (consumed.Any(c => c.Id == s.Fusion.ParentA?.Id)) { s.Fusion.RefA = null; s.Fusion.ParentA = null; }
                if (consumed.Any(c => c.Id == s.Fusion.ParentB?.Id)) { s.Fusion.RefB = null; s.Fusion.ParentB = null; }
                s.Fusion.Parameters = s.Fusion.Parameters with { Controls = [] };
                _adopted = a.Index;
                _status = $"{offspring.Name} joined your collection" + (consumed.Count > 0 ? $"; consumed {string.Join(", ", consumed.Select(c => c.Name))}." : ".");
                break;
            case ResultsIntent.Test t when r is not null:
                var subject = r.All.First(o => o.Index == t.Index).Blueprint;
                s.Arena.UseScenario(s.Content.GetScenario("duel"), subject, s.Arena.Seed);
                s.Navigator.Push(ScreenId.ArenaSetup);
                break;
            case ResultsIntent.ToggleAll:
                _showAll = !_showAll;
                break;
            case ResultsIntent.Inspect i:
                _inspected = _inspected == i.Index ? null : i.Index;
                break;
            case ResultsIntent.Back:
                s.Navigator.Back();
                break;
            case ResultsIntent.ToHub:
                s.Navigator.Back();
                s.Navigator.Back();
                break;
        }
    }
}
