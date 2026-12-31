using Chimera.Core.Monsters;
using Chimera.Core.Scenarios;

namespace Chimera.Core.Fusion;

/// <summary>Everything known about one generated offspring (US-2).</summary>
public sealed class OffspringReport
{
    public required int Index { get; init; }
    public required MonsterBlueprint Blueprint { get; init; }
    public required double ChimericLevel { get; init; }
    public required int MutatedCount { get; init; }
    public required IReadOnlyList<string> Notes { get; init; }
    public IReadOnlyList<string> Problems { get; init; } = [];
    public IReadOnlyList<string> ControlFailures { get; init; } = [];
    public Evaluation? Evaluation { get; set; }
    public double MaterialScore { get; set; }
    public double FinalScore { get; set; }
    public int Rank { get; set; }

    public bool Invalid => Problems.Count > 0;
    public bool Excluded => Invalid || Evaluation is { Looped: true };
    public string? ExclusionReason =>
        Invalid ? "invalid: " + string.Join("; ", Problems) :
        Evaluation is { Looped: true } e ? $"infinite loop ({e.LoopScenario})" : null;
    public double FightScore => Evaluation?.FightScore ?? 0;
    public MonsterCategory Category => Evaluation?.Category ?? MonsterCategory.Duelist;
}

public sealed class FusionResult
{
    public required FusionRequest Request { get; init; }
    public required IReadOnlyList<OffspringReport> All { get; init; }
    public required IReadOnlyList<OffspringReport> Alternatives { get; init; }
    public required TimeSpan Elapsed { get; init; }
    public int Generated => All.Count;
    public int Valid => All.Count(o => !o.Excluded);
    public int ExcludedLoops => All.Count(o => o.Evaluation is { Looped: true });
    public int DiscardedInvalid => All.Count(o => o.Invalid);
}

public enum FusionStage { Queued, Generating, Calibrating, Simulating, Ranking, Done, Failed }

/// <summary>Thread-safe progress snapshot polled by the UI.</summary>
public sealed class FusionProgress
{
    private int _completed;
    public volatile FusionStage Stage = FusionStage.Queued;
    public int Total;
    public int Completed => Volatile.Read(ref _completed);
    public void Increment() => Interlocked.Increment(ref _completed);
    public void Reset(FusionStage stage, int total) { Stage = stage; Total = total; Volatile.Write(ref _completed, 0); }
    public double Fraction => Total <= 0 ? 0 : (double)Completed / Total;
}
