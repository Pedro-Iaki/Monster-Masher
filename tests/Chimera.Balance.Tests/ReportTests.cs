using System.Text.Json;
using Chimera.Balance.Batches;
using Chimera.Balance.Profiles;
using Chimera.Balance.Reports;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using static Chimera.Balance.Tests.TestCatalog;

namespace Chimera.Balance.Tests;

public class ReportTests
{
    private static readonly RunStore Recorded = new(Path.Combine(AppContext.BaseDirectory, "TestData", "runs"));

    /// <summary>AC-10: five runs written by DuckDB, with the figures its SQL gave.</summary>
    [Fact]
    public void RecordedRunsGiveTheSameDigestAsBefore()
    {
        using var golden = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "recorded-digests.json")));
        var runs = Recorded.ListRuns();
        Assert.Equal(5, runs.Count);
        foreach (var g in golden.RootElement.EnumerateArray())
        {
            var info = runs.Single(r => r.RunId == g.GetProperty("runId").GetString());
            var d = RunDigestBuilder.Build(Recorded, info, Catalog);
            Assert.Equal(g.GetProperty("profile").GetString(), info.Profile);
            Assert.Equal(g.GetProperty("overrides").GetString(), string.Join("; ", d.Overrides.Select(o => $"{o.Key}={o.Value}")));

            var pacing = g.GetProperty("pacing").EnumerateArray().ToList();
            Assert.Equal(pacing.Select(p => p.GetProperty("scenario").GetString()), d.Scenarios);
            foreach (var (e, a) in pacing.Zip(d.Pacing))
            {
                Same(e, "avgDuration", a.Duration.Value);
                Same(e, "timeLimit", a.TimeLimit);
                Same(e, "decidedRate", a.Decided.Value);
            }

            var species = g.GetProperty("species").EnumerateArray().ToList();
            Assert.Equal(species.Count, d.Species.Count);
            foreach (var e in species)
            {
                var a = d.Species.Single(s => s.Species == e.GetProperty("species").GetString());
                Same(e, "best", a.Best);
                Assert.Equal(e.GetProperty("bestScenario").GetString(), a.BestScenario);
                foreach (var score in e.GetProperty("scores").EnumerateObject()) Assert.Equal(score.Value.GetDouble(), a.Scores[score.Name].Value, 6);
            }

            var f = g.GetProperty("fusion");
            Assert.Equal(f.GetProperty("offspring").GetInt32(), d.Fusion!.Offspring);
            Same(f, "validRate", d.Fusion.ValidRate.Value);
            Same(f, "loopRate", d.Fusion.LoopRate.Value);
            Same(f, "meanFight", d.Fusion.MeanFight.Value);
            Same(f, "meanFinal", d.Fusion.MeanFinal.Value);
            Same(f, "levelFightCorrelation", d.Fusion.LevelFightCorrelation.Value);
            Shares(f, "categories", d.Fusion.Categories);
            Shares(f, "fightByMutation", d.Fusion.FightByMutation);
            Shares(f, "fightByLevel", d.Fusion.FightByLevel);
        }
    }

    private static void Same(JsonElement e, string name, double actual) => Assert.Equal(e.GetProperty(name).GetDouble(), actual, 6);

    private static void Shares(JsonElement e, string name, IReadOnlyList<ShareRow> actual)
    {
        var expected = e.GetProperty(name).EnumerateArray().Select(s => (s.GetProperty("name").GetString()!, Math.Round(s.GetProperty("value").GetDouble(), 6), s.GetProperty("count").GetInt32()));
        Assert.Equal(expected.Order(), actual.Select(s => (s.Name, Math.Round(s.Value.Value, 6), s.Count)).Order());
    }

    [Fact]
    public void DamagedAndInterruptedRunsDoNotHideTheOthers()
    {
        var store = new RunStore(TempDir());
        foreach (var id in new[] { "good", "damaged", "interrupted" })
        {
            Directory.CreateDirectory(store.RunDir(id));
            File.Copy(Directory.GetFiles(Recorded.Directory, "run.parquet", SearchOption.AllDirectories)[0], store.File(id, id == "interrupted" ? "fights" : "run"));
        }
        File.WriteAllText(store.File("damaged", "run"), "not parquet");
        var warnings = new List<string>();
        Assert.Equal("good", Assert.Single(store.ListRuns(warnings)).RunId);
        Assert.Contains("damaged", Assert.Single(warnings));
    }

    // ------------------------------------------------------------------ comparison

    /// <summary>A run where every score, length and decision is chosen by the test.</summary>
    private static RunDigest Digest(string profile, Func<string, int, double> performance, ulong seed = 1, IReadOnlyList<OverrideRow>? overrides = null)
    {
        var fights = from s in new[] { "bench", "ant", "bee", "cat" }
                     from r in Enumerable.Range(0, 3)
                     select new FightRow(s, s == "bench" ? "Benchmark" : "Standard", "duel", r, 20 + r, 30, r > 0, true, 0, 0, 0, 0, 1, performance(s, r));
        var info = new RunInfo(profile + seed, profile, DateTime.UtcNow, (long)seed, 0, 3, 1, RunInfo.CurrentFormat, "same");
        return RunDigestBuilder.Build(new RunData(info, fights.ToList(), [], overrides ?? []), new ReportTargets());
    }

    [Fact]
    public void ClearChangesAreHeadlinesAndSmallOnesAreNot()
    {
        var before = Digest("Default", (_, r) => 100 + r);
        var after = Digest("Test", (s, r) => (s switch { "ant" => 200, "bee" => 101, _ => 100 }) + r);
        var c = RunComparison.Build(after, before, Catalog);
        var change = Assert.Single(c.BiggestChanges);
        Assert.Equal(("ant", "duel"), (change.Species, change.Scenario));
        Assert.True(change.Delta.Change > 90);
        Assert.Equal(Confidence.Unclear, new Delta(before.Species.Single(s => s.Species == "bee").Scores["duel"], after.Species.Single(s => s.Species == "bee").Scores["duel"]).Confidence(2));
        Assert.Empty(c.Warnings);
    }

    /// <summary>AC-15: the same profile with two seeds differs only by luck, so it must not make headlines.</summary>
    [Fact]
    public void LuckRarelyMakesHeadlines()
    {
        var runs = Enumerable.Range(1, 8).Select(seed => RunDigestBuilder.Build(
            BatchRunner.Run(Catalog, BalanceProfile.CreateDefault(), new BatchSettings(0, 2, (ulong)seed)), new ReportTargets())).ToList();
        var pairs = (from a in runs from b in runs where a.Info.Seed < b.Info.Seed select RunComparison.Build(a, b, Catalog)).ToList();
        var quiet = pairs.Count(c => c.BiggestChanges.Count == 0 && c.KeyFigures.All(k => k.Delta!.Value.Confidence(c.Run.Targets.HeadlineSigmas) != Confidence.Likely));
        Assert.True(quiet >= 0.9 * pairs.Count, $"{pairs.Count - quiet} of {pairs.Count} comparisons claimed a change");
    }

    [Fact]
    public void WithoutRepeatsNothingIsClaimed()
    {
        Assert.Null(new Delta(Estimate.Unknown(1, 1), Estimate.Unknown(100, 1)).Sigmas);
        Assert.Equal(Confidence.Unknown, new Delta(Estimate.Unknown(1, 1), Estimate.Unknown(100, 1)).Confidence(2));
    }

    [Fact]
    public void SettingsDiffUsesDefaultsForValuesOnlyOneRunChanged()
    {
        var before = Digest("Default", (_, _) => 100);
        var after = Digest("Test", (_, _) => 100, overrides: [new OverrideRow("sim.defaultHp", "45", "60")]);
        var s = Assert.Single(RunComparison.Build(after, before, Catalog).Settings);
        Assert.Equal((60d, 45d, "sim.defaultHp"), (s.Before!.Value.Number, s.After!.Value.Number, s.Parameter!.Path));
    }

    [Fact]
    public void UnfairComparisonsAreExplainedAndTheFairBaselineIsPreferred()
    {
        var run = new RunInfo("r", "Test", DateTime.UtcNow, 7, 20, 2, 1, 2, "aaa");
        Assert.Empty(RunComparison.ComparabilityWarnings(run, run));
        Assert.Equal(4, RunComparison.ComparabilityWarnings(run, new RunInfo("b", "Default", DateTime.UtcNow, 8, 10, 3, 1, 2, "bbb")).Count);

        var fair = run with { RunId = "fair", Profile = "Default" };
        RunInfo[] runs = [run, fair, fair with { RunId = "newer, other content", Fingerprint = "bbb", CreatedUtc = DateTime.UtcNow.AddDays(1) }, fair with { RunId = "other seed", Seed = 1 }];
        Assert.Equal("fair", RunComparison.FindBaseline(run, runs)!.RunId);
        Assert.Null(RunComparison.FindBaseline(run, runs.Where(r => r.RunId != "fair")));
    }

    [Fact]
    public void ChangesAreJudgedByDistanceToTheTarget()
    {
        var target = new TargetRange(0.6, 0.9);
        static Delta D(double before, double after) => new(Estimate.Unknown(before, 1), Estimate.Unknown(after, 1));
        Assert.Equal(Verdict.Better, target.Judge(D(0.3, 0.5)));
        Assert.Equal(Verdict.Worse, target.Judge(D(0.8, 1.0)));
        Assert.Equal(Verdict.Neutral, target.Judge(D(0.65, 0.85)));
    }
}
