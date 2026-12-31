using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using Chimera.Balance.Batches;
using Chimera.Balance.Profiles;
using Chimera.Balance.Reports;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Fusion;
using Chimera.Core.Monsters;

// Chimera Lab: headless balance experiments (FR-50, US-6). See .claude/skills/balance-lab/SKILL.md.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var opts = LabOptions.Parse(args);
if (opts.Help)
{
    Console.WriteLine(LabOptions.Usage);
    return 0;
}

var catalog = opts.Content is null ? TuneCatalog.LoadDefault() : new TuneCatalog(ContentLoader.ReadSource(opts.Content));
var profile = BalanceProfile.CreateDefault();
if (opts.Profile is not null)
{
    var warnings = new List<string>();
    var profiles = new ProfileStore(Workspace.ProfilesDir()).LoadAll(catalog, warnings);
    foreach (var w in warnings) Console.Error.WriteLine("warning: " + w);
    profile = profiles.FirstOrDefault(p => p.Name == opts.Profile);
    if (profile is null)
    {
        Console.Error.WriteLine($"No balance profile named '{opts.Profile}' in {Workspace.ProfilesDir()}. Available: {string.Join(", ", profiles.Select(p => p.Name))}");
        return 1;
    }
    Console.WriteLine($"Using balance profile '{profile.Name}' ({profile.Overrides.Count} overrides)");
}
var tuned = TuneOverrides.Apply(catalog, profile.Values);
foreach (var p in tuned.Problems) Console.Error.WriteLine((p.Blocking ? "error: " : "warning: ") + p.Message);
if (tuned.Content is not { } content) return 1;
if (opts.Record)
{
    // Same batch the app runs; the result shows up in the app's run reports.
    var data = BatchRunner.Run(catalog, profile, new BatchSettings(opts.Fusions, 2, opts.Seed));
    var info = new RunStore(Workspace.RunsDir()).Write(data);
    Console.WriteLine($"Recorded run {info.RunId} in {Workspace.RunsDir()}");
    return 0;
}
Directory.CreateDirectory(opts.Out);
var summary = new StringBuilder();
void Say(string line) { Console.WriteLine(line); summary.AppendLine(line); }

if (opts.SpeciesReport) SpeciesReport(content, opts, Say);
if (opts.Fusions > 0) FusionRuns(content, opts, Say);

File.WriteAllText(Path.Combine(opts.Out, "summary.txt"), summary.ToString());
Console.WriteLine($"\nWrote {Path.GetFullPath(opts.Out)}");
return 0;

static void SpeciesReport(ContentDatabase content, LabOptions o, Action<string> say)
{
    var evaluator = new OffspringEvaluator(content, o.Seed);
    say("== Species report (scenario score, 100 = benchmark) ==");
    say($"{"species",-16}" + string.Concat(content.Scenarios.Select(s => $"{s.Id,10}")) + $"{"best",10}  category");
    var rows = new List<SpeciesScoreRow>();
    var all = new List<Evaluation>();
    foreach (var sp in content.Species.Where(s => s.Role != SpeciesRole.Dev))
    {
        var e = evaluator.Evaluate(sp.CreateCopy());
        all.Add(e);
        say($"{sp.Id,-16}" + string.Concat(e.Scenarios.Select(s => $"{s.Score,10:0}")) + $"{e.FightScore,10:0}  {e.Category}");
        rows.AddRange(e.Scenarios.Select(x => new SpeciesScoreRow(sp.Id, x.ScenarioId, x.Score, x.DamageDealt, x.Support, x.Duration, x.DecidedRate, e.Category.ToString())));
    }
    ParquetTable.Write(Path.Combine(o.Out, "species.parquet"), rows);
    say("pacing (mean fight length / share of fights decided before the time limit):");
    foreach (var s in content.Scenarios)
    {
        var sc = all.Select(e => e.Scenarios.First(x => x.ScenarioId == s.Id)).ToList();
        say($"  {s.Id,-10} {sc.Average(x => x.Duration),5:0.0}s of {s.Duration:0}s, decided {sc.Average(x => x.DecidedRate):P0}");
    }
    say("");
}

static void FusionRuns(ContentDatabase content, LabOptions o, Action<string> say)
{
    var engine = new FusionEngine(content);
    var rng = new Rng(o.Seed);
    var pool = (o.Species ?? content.StandardSpecies.Select(s => s.Id).ToList()).Select(content.GetSpecies).ToList();
    var table = new List<OffspringRow>();
    var rows = new List<(int gen, MutationLevel mut, double integrity, OffspringReport r)>();
    var sw = Stopwatch.StartNew();
    var fusionId = 0;
    for (var i = 0; i < o.Fusions; i++)
    {
        MonsterBlueprint a = rng.Pick(pool).CreateCopy();
        for (var gen = 1; gen <= o.Depth; gen++)
        {
            var b = rng.Pick(pool).CreateCopy();
            var levels = Enum.GetValues<MutationLevel>();
            var p = new FusionParameters
            {
                Quality = o.Quality ?? rng.IntInclusive(1, 3),
                Mutation = o.Mutation ?? levels[rng.Int(levels.Length)],
                Integrity = o.Integrity ?? Math.Round(rng.NextDouble(), 2),
                GenomeCountPct = o.Count ?? Math.Round(rng.Range(content.Balance.Fusion.MinGenomeCountPct, 1.0), 2),
                OffspringChoices = 3,
            };
            var result = engine.Fuse(new FusionRequest(a, b, p, rng.NextULong()));
            fusionId++;
            var alternatives = result.Alternatives.Select(x => x.Index).ToHashSet();
            foreach (var r in result.All)
            {
                rows.Add((gen, p.Mutation, p.Integrity, r));
                table.Add(BatchRunner.Row(fusionId, gen, a, b, p, r, alternatives.Contains(r.Index)));
            }
            Console.Write($"\rfusion {fusionId} ({a.Name} + {b.Name}) valid {result.Valid}/{result.Generated} in {result.Elapsed.TotalSeconds:0.0}s          ");
            if (result.Alternatives.Count == 0) break;
            a = result.Alternatives[0].Blueprint; // chain: the chosen child fuses again
        }
    }
    Console.WriteLine();
    ParquetTable.Write(Path.Combine(o.Out, "offspring.parquet"), table);

    var all = rows.Select(x => x.r).ToList();
    var valid = rows.Where(x => !x.r.Excluded).ToList();
    say($"== Fusion runs: {fusionId} fusions, {all.Count} offspring in {sw.Elapsed.TotalSeconds:0.0}s ==");
    say($"valid {valid.Count} ({Pct(valid.Count, all.Count)}), loops {all.Count(r => r.Evaluation is { Looped: true })} ({Pct(all.Count(r => r.Evaluation is { Looped: true }), all.Count)}), invalid {all.Count(r => r.Invalid)}");
    if (valid.Count == 0) return;
    double Correlation(Func<(int gen, MutationLevel mut, double integrity, OffspringReport r), double> x) =>
        Statistics.Pearson(valid.Select(x).ToList(), valid.Select(v => v.r.FightScore).ToList());
    say($"fight score: mean {valid.Average(x => x.r.FightScore):0.0}, median {Statistics.Median(valid.Select(x => x.r.FightScore)):0.0}, max {valid.Max(x => x.r.FightScore):0.0}");
    say($"corr(chimeric level, fight score) = {Correlation(x => x.r.ChimericLevel):0.00}   (should be clearly positive)");
    say($"corr(genome count, fight score)   = {Correlation(x => x.r.Blueprint.GenomeCount):0.00}");
    say("category distribution: " + string.Join(", ", valid.GroupBy(x => x.r.Category).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {Pct(g.Count(), valid.Count)}")));
    say("mean fight by mutation: " + string.Join(", ", valid.GroupBy(x => x.mut).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Average(x => x.r.FightScore):0}")));
    say("mean fight by integrity: " + string.Join(", ", valid.GroupBy(x => x.integrity < 0.34 ? "low" : x.integrity < 0.67 ? "mid" : "high").Select(g => $"{g.Key} {g.Average(x => x.r.FightScore):0}")));
    if (o.Depth > 1) say("mean fight by generation: " + string.Join(", ", valid.GroupBy(x => x.gen).OrderBy(g => g.Key).Select(g => $"g{g.Key} {g.Average(x => x.r.FightScore):0} (lvl {g.Average(x => x.r.ChimericLevel):0})")));
    say("level buckets (chimeric level -> mean fight): " + string.Join(", ", valid.GroupBy(x => (int)(x.r.ChimericLevel / 20) * 20).OrderBy(g => g.Key).Select(g => $"{g.Key}+: {g.Average(x => x.r.FightScore):0} (n={g.Count()})")));
    say("top offspring:");
    foreach (var x in valid.OrderByDescending(x => x.r.FinalScore).Take(5))
        say($"  {x.r.Blueprint.Name,-14} final {x.r.FinalScore,6:0} fight {x.r.FightScore,6:0} lvl {x.r.ChimericLevel,6:0.0} {x.r.Category}");
}

static string Pct(int n, int total) => total == 0 ? "0%" : $"{100.0 * n / total:0.#}%";

/// <summary>Score of one species in one scenario (one row of species.parquet).</summary>
sealed record SpeciesScoreRow(
    [property: JsonPropertyName("species")] string Species,
    [property: JsonPropertyName("scenario")] string Scenario,
    [property: JsonPropertyName("score")] double Score,
    [property: JsonPropertyName("damage")] double Damage,
    [property: JsonPropertyName("support")] double Support,
    [property: JsonPropertyName("duration")] double Duration,
    [property: JsonPropertyName("decided_rate")] double DecidedRate,
    [property: JsonPropertyName("category")] string Category);

sealed class LabOptions
{
    public int Fusions = 20;
    public ulong Seed = 1;
    public string Out = "lab-out";
    public int? Quality;
    public MutationLevel? Mutation;
    public double? Integrity;
    public double? Count;
    public int Depth = 1;
    public List<string>? Species;
    public bool SpeciesReport;
    public bool Help;
    public string? Content;
    public string? Profile;
    public bool Record;

    public const string Usage = """
        Chimera Lab - headless balance experiments
          --fusions N          number of fusion chains (default 20; 0 = none)
          --seed N             master seed (default 1)
          --out DIR            output folder: summary.txt and Parquet tables (default lab-out)
          --quality 1..5       fixed quality (default random 1-3)
          --mutation LEVEL     None|Low|Medium|High|Extreme (default random)
          --integrity 0..1     fixed integrity (default random)
          --count 0.4..1       fixed final genome count (default random)
          --depth N            generations per chain: the best child fuses again (default 1)
          --species a,b,...    restrict parents to these species ids
          --species-report     score every species in every scenario
          --content DIR        use another content folder (balance experiments)
          --profile NAME       apply a balance profile made in the app
          --record             run the app's batch (species fights + --fusions) and store it as Parquet
        """;

    public static LabOptions Parse(string[] args)
    {
        var o = new LabOptions();
        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
            switch (args[i])
            {
                case "--fusions": o.Fusions = int.Parse(Next()); break;
                case "--seed": o.Seed = ulong.Parse(Next()); break;
                case "--out": o.Out = Next(); break;
                case "--quality": o.Quality = int.Parse(Next()); break;
                case "--mutation": o.Mutation = Enum.Parse<MutationLevel>(Next(), true); break;
                case "--integrity": o.Integrity = double.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--count": o.Count = double.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--depth": o.Depth = Math.Max(1, int.Parse(Next())); break;
                case "--species": o.Species = Next().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(); break;
                case "--species-report": o.SpeciesReport = true; break;
                case "--content": o.Content = Next(); break;
                case "--profile": o.Profile = Next(); break;
                case "--record": o.Record = true; break;
                case "--help" or "-h": o.Help = true; break;
                default: throw new ArgumentException($"Unknown option {args[i]}\n{Usage}");
            }
        }
        return o;
    }
}
