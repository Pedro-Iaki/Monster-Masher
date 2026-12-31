using Chimera.Core.Tuning;

namespace Chimera.Balance.Reports;

/// <summary>What the run report calls healthy (D-055, D-056). Changes how results are judged, never the results.</summary>
[TuneGroup(GroupId)]
public sealed class ReportTargets
{
    public const string GroupId = "report";

    [Tune("Fights that should finish", TuneCategory.Report, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Band = "decided", Part = BandPart.Low,
        Help = "Pacing target: the share of fights that end before the time limit. Fewer = fights are too slow.")]
    public double DecidedMin { get; init; } = 0.6;

    [Tune("Fights that should finish, at most", TuneCategory.Report, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Band = "decided", Part = BandPart.High,
        Help = "Above this almost every fight ends early, which usually means fights are too fast.")]
    public double DecidedMax { get; init; } = 0.9;

    [Tune("Weak below", TuneCategory.Report, Max = 1000, NormalMax = 400, Band = "score", Part = BandPart.Low,
        Help = "A species whose best scenario score is below this is reported as weak. The benchmark monster scores 100.")]
    public double WeakScore { get; init; } = 80;

    [Tune("Strong above", TuneCategory.Report, Max = 1000, NormalMax = 400, Band = "score", Part = BandPart.Middle,
        Help = "Scores above this are highlighted as strong in the species table.")]
    public double StrongScore { get; init; } = 130;

    [Tune("Outlier above", TuneCategory.Report, Max = 1000, NormalMax = 400, Band = "score", Part = BandPart.High,
        Help = "A species whose best scenario score is above this is reported as an outlier.")]
    public double OutlierScore { get; init; } = 250;

    [Tune("Cost must predict power", TuneCategory.Report, Max = 1, Help = "Lowest healthy correlation between an offspring's chimeric level and its fight score. 0 = the cost says nothing, 1 = it says everything.")]
    public double CostCorrelationMin { get; init; } = 0.2;

    [Tune("Loops allowed", TuneCategory.Report, Max = 1, NormalMax = 0.3, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Help = "Highest healthy share of offspring excluded as infinite loops.")]
    public double LoopRateMax { get; init; } = 0.05;

    [Tune("Rare type below", TuneCategory.Report, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Band = "category", Part = BandPart.Low,
        Help = "A monster type with a smaller share of the offspring than this is reported as rare.")]
    public double RareCategory { get; init; } = 0.03;

    [Tune("Dominant type above", TuneCategory.Report, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Band = "category", Part = BandPart.High,
        Help = "A monster type with a larger share than this is reported as crowding out the others.")]
    public double DominantCategory { get; init; } = 0.5;

    [Tune("Likely change from", TuneCategory.Report, Min = 0.5, Max = 10, NormalMin = 1, NormalMax = 5, Unit = "margins", Band = "confidence", Part = BandPart.Low, Advanced = true,
        Help = "How many standard errors a difference needs before it is called likely. Higher = fewer false alarms, more real changes missed.")]
    public double LikelySigmas { get; init; } = 2;

    [Tune("Headline change from", TuneCategory.Report, Min = 0.5, Max = 10, NormalMin = 1, NormalMax = 5, Unit = "margins", Band = "confidence", Part = BandPart.High, Advanced = true,
        Help = "Standard errors a change needs to be called likely in the key figures, or to appear under 'Biggest changes'. Stricter, because many numbers are compared at once and some differ by luck.")]
    public double HeadlineSigmas { get; init; } = 3;
}
