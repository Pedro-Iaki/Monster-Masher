using System.Diagnostics;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Economy;

namespace Chimera.Core.Fusion;

/// <summary>
/// Facade for a complete fusion (doc §4 "Process"): generate K offspring, evaluate them in simulated
/// fights, add genetic material, rank, and draw the alternatives from the top % band.
/// </summary>
public sealed class FusionEngine(ContentDatabase content)
{
    private readonly OffspringGenerator _generator = new(content);
    private readonly CostCalculator _cost = new(content.Balance.Fusion);
    private readonly Lazy<MaterialScorer> _material = new(() => new MaterialScorer(content));

    public ContentDatabase Content => content;

    /// <summary>Checks a request against the rules; returns problems (empty when valid).</summary>
    public List<string> Validate(FusionRequest request)
    {
        var p = request.Parameters;
        var b = content.Balance.Fusion;
        var problems = new List<string>();
        if (request.ParentA.Id == request.ParentB.Id) problems.Add("A monster cannot be fused with itself.");
        if (p.GenomeCountPct < b.MinGenomeCountPct - 1e-9 || p.GenomeCountPct > 1) problems.Add($"Genome count must be within {b.MinGenomeCountPct:P0}..100%.");
        if (p.Quality < 1 || p.Quality > b.Quality.Count) problems.Add("Quality out of range.");
        if (p.OffspringChoices < 1 || p.OffspringChoices > b.MaxOffspringChoices) problems.Add("Offspring choices out of range.");
        if (p.Controls.Count > p.DegreesOfControl) problems.Add("More controlled genomes than degrees of control.");
        if (p.Integrity is < 0 or > 1) problems.Add("Integrity must be within 0..1.");
        return problems;
    }

    public FusionResult Fuse(FusionRequest request, FusionProgress? progress = null, CancellationToken ct = default)
    {
        var problems = Validate(request);
        if (problems.Count > 0) throw new ArgumentException(string.Join(" ", problems));
        var sw = Stopwatch.StartNew();
        progress ??= new FusionProgress();
        var quality = content.Balance.Fusion.QualityFor(request.Parameters.Quality);
        var count = quality.Offspring;

        progress.Reset(FusionStage.Generating, count);
        var reports = new OffspringReport[count];
        Parallel.For(0, count, new ParallelOptions { CancellationToken = ct }, i =>
        {
            var draft = _generator.Generate(request, i);
            reports[i] = new OffspringReport
            {
                Index = i,
                Blueprint = draft.Child,
                ChimericLevel = _cost.ChimericLevel(draft.Child),
                MutatedCount = draft.MutatedCount,
                Notes = draft.Notes,
                Problems = draft.Problems,
                ControlFailures = draft.ControlFailures,
            };
            progress.Increment();
        });

        progress.Reset(FusionStage.Calibrating, 1);
        var evaluator = new OffspringEvaluator(content, Rng.Derive(request.Seed, 2002));
        progress.Increment();

        var valid = reports.Where(r => !r.Invalid).ToList();
        progress.Reset(FusionStage.Simulating, valid.Count);
        var material = _material.Value;
        var parentGenomes = request.ParentA.GenomeCount + request.ParentB.GenomeCount;
        Parallel.ForEach(valid, new ParallelOptions { CancellationToken = ct }, r =>
        {
            r.Evaluation = evaluator.Evaluate(r.Blueprint);
            r.MaterialScore = material.Score(r.Blueprint, parentGenomes);
            r.FinalScore = r.Evaluation.Looped ? 0 : r.Evaluation.FightScore + content.Balance.Scoring.MaterialWeight * r.MaterialScore;
            progress.Increment();
        });

        progress.Reset(FusionStage.Ranking, 1);
        var ranked = reports.Where(r => !r.Excluded).OrderByDescending(r => r.FinalScore).ThenBy(r => r.Index).ToList();
        for (var i = 0; i < ranked.Count; i++) ranked[i].Rank = i + 1;
        var alternatives = DrawAlternatives(ranked, quality.TopPct, request.Parameters.OffspringChoices, new Rng(Rng.Derive(request.Seed, 3003)));
        progress.Reset(FusionStage.Done, 1);
        progress.Increment();

        return new FusionResult
        {
            Request = request,
            All = reports,
            Alternatives = alternatives,
            Elapsed = sw.Elapsed,
        };
    }

    /// <summary>Doc §4 "Quality and top %": each alternative is drawn at random from the top band.</summary>
    public static List<OffspringReport> DrawAlternatives(IReadOnlyList<OffspringReport> ranked, double topPct, int choices, Rng rng)
    {
        if (ranked.Count == 0) return [];
        var band = Math.Max(choices, (int)Math.Ceiling(topPct / 100.0 * ranked.Count));
        var pool = ranked.Take(Math.Min(band, ranked.Count)).ToList();
        var picks = new List<OffspringReport>();
        while (picks.Count < choices && pool.Count > 0)
        {
            var i = rng.Int(pool.Count);
            picks.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return picks.OrderBy(p => p.Rank).ToList();
    }
}
