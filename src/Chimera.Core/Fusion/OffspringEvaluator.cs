using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Monsters;
using Chimera.Core.Scenarios;

namespace Chimera.Core.Fusion;

public sealed record ScenarioScore(string ScenarioId, double Score, double Performance, double DamageDealt, double Support, int Kills,
    double AliveFraction, bool Won, double Duration = 0, double DecidedRate = 0);

public sealed record Evaluation(
    IReadOnlyList<ScenarioScore> Scenarios,
    double FightScore,
    MonsterCategory Category,
    bool Looped,
    string? LoopScenario);

/// <summary>
/// Scores a monster through headless scenarios (doc §4 "Simulated fights"). Every monster evaluated by the
/// same evaluator meets the same rosters and world seeds (common random numbers), and scores are normalised
/// against the benchmark species (D-022). Thread-safe after construction.
/// </summary>
public sealed class OffspringEvaluator
{
    private readonly ContentDatabase _content;
    private readonly ulong _seed;
    private readonly Dictionary<string, double> _baseline = [];

    public OffspringEvaluator(ContentDatabase content, ulong seed)
    {
        _content = content;
        _seed = seed;
        var benchmark = content.Benchmark.CreateCopy();
        foreach (var s in content.Scenarios)
            _baseline[s.Id] = Math.Max(1, Enumerable.Range(0, Runs).Average(r => Performance(s, benchmark, r).perf));
    }

    private int Runs => Math.Max(1, _content.Balance.Scoring.RunsPerScenario);

    public double Baseline(string scenarioId) => _baseline[scenarioId];

    public Evaluation Evaluate(MonsterBlueprint subject)
    {
        var scores = new List<ScenarioScore>();
        foreach (var scenario in _content.Scenarios)
        {
            var perfs = new List<(double perf, ScenarioRunResult r)>();
            for (var run = 0; run < Runs; run++)
            {
                var p = Performance(scenario, subject, run);
                if (p.r.Looped) return new Evaluation(scores, 0, MonsterCategory.Duelist, true, scenario.Id);
                perfs.Add(p);
            }
            var mean = perfs.Average(p => p.perf);
            scores.Add(new ScenarioScore(
                scenario.Id,
                100 * mean / _baseline[scenario.Id],
                mean,
                perfs.Average(p => p.r.Subject.DamageDealt),
                perfs.Average(p => (double)p.r.Subject.HealingAllies), // support = help given to others, not self-shields
                (int)Math.Round(perfs.Average(p => p.r.Subject.Kills)),
                perfs.Average(p => p.r.AliveFraction),
                perfs.Count(p => p.r.TeamWon) * 2 >= perfs.Count,
                perfs.Average(p => p.r.Duration),
                perfs.Count(p => p.r.Decided) / (double)perfs.Count));
        }
        var best = scores.MaxBy(s => s.Score)!;
        return new Evaluation(scores, best.Score, Categorize(best, scores), false, null);
    }

    private (double perf, ScenarioRunResult r) Performance(ScenarioDefinition scenario, MonsterBlueprint subject, int run)
    {
        var key = StableHash.Of(scenario.Id);
        var rosterSeed = Rng.Derive(_seed, key, run, 1);
        var worldSeed = Rng.Derive(_seed, key, run, 2);
        var r = ScenarioRunner.Run(_content, scenario, subject, rosterSeed, worldSeed);
        return (ScenarioRunner.Performance(r, _content.Balance.Scoring), r);
    }

    private MonsterCategory Categorize(ScenarioScore best, IReadOnlyList<ScenarioScore> all)
    {
        if (all.Any(s => s.Support > s.DamageDealt && s.Support > 5)) return MonsterCategory.Support;
        var category = _content.GetScenario(best.ScenarioId).Category;
        if (category == MonsterCategory.Support && best.Support < _content.Balance.Scoring.SupportShareForCarry * best.Performance)
            return MonsterCategory.Carry;
        return category;
    }
}
