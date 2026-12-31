using Chimera.Core.Content;
using Chimera.Core.Fusion;
using Chimera.Core.Monsters;

namespace Chimera.App.Controllers;

public enum FusionJobState { Idle, Running, Done, Failed }

/// <summary>
/// Owns the mixer's working state and runs fusions on a background task so the UI stays responsive.
/// </summary>
public sealed class FusionController(ContentProvider provider)
{
    private Task<FusionResult>? _task;
    private FusionEngine? _engine;
    private ContentDatabase _parentsContent = provider.Current;

    /// <summary>Engine for the active balance profile (rebuilt when the profile changes).</summary>
    public FusionEngine Engine => _engine is not null && ReferenceEquals(_engine.Content, provider.Current)
        ? _engine
        : _engine = new FusionEngine(provider.Current);

    // Mixer working state (survives navigation).
    public MonsterRef? RefA { get; set; }
    public MonsterRef? RefB { get; set; }
    public MonsterBlueprint? ParentA { get; set; }
    public MonsterBlueprint? ParentB { get; set; }
    public FusionParameters Parameters { get; set; } = new();
    public ulong Seed { get; set; } = (ulong)Environment.TickCount64;
    public bool ConsumeParents { get; set; } = true;

    public FusionJobState State { get; private set; }
    public FusionProgress Progress { get; private set; } = new();
    public FusionResult? Result { get; private set; }
    public string? Error { get; private set; }

    /// <summary>Links the picked parents to the active content after a profile change, keeping the control picks.</summary>
    public void RefreshParents(CollectionController collection)
    {
        if (ReferenceEquals(_parentsContent, provider.Current) || State == FusionJobState.Running) return;
        _parentsContent = provider.Current;
        MonsterBlueprint? Refresh(MonsterRef? r, MonsterBlueprint? old)
        {
            var fresh = r is null ? null : collection.Instantiate(r);
            if (old is null || fresh is null) return fresh;
            Parameters = Parameters with { Controls = Parameters.Controls.Select(c => c.ParentId == old.Id ? c with { ParentId = fresh.Id } : c).ToList() };
            return fresh;
        }
        ParentA = Refresh(RefA, ParentA);
        ParentB = Refresh(RefB, ParentB);
    }

    public List<string> Validate()
    {
        if (ParentA is null || ParentB is null) return ["Pick two parents."];
        return Engine.Validate(new FusionRequest(ParentA, ParentB, Parameters, Seed));
    }

    public bool Start()
    {
        if (State == FusionJobState.Running || ParentA is null || ParentB is null) return false;
        if (Validate().Count > 0) return false;
        var request = new FusionRequest(ParentA, ParentB, Parameters, Seed);
        Progress = new FusionProgress();
        Error = null;
        Result = null;
        State = FusionJobState.Running;
        var progress = Progress;
        _task = Task.Run(() => Engine.Fuse(request, progress));
        return true;
    }

    /// <summary>Called every frame; moves the job state forward when the task completes.</summary>
    public void Poll()
    {
        if (State != FusionJobState.Running || _task is null || !_task.IsCompleted) return;
        if (_task.IsCompletedSuccessfully) { Result = _task.Result; State = FusionJobState.Done; }
        else { Error = _task.Exception?.GetBaseException().Message ?? "Fusion failed"; State = FusionJobState.Failed; }
        _task = null;
    }

    public void RerollSeed() => Seed = (ulong)Random.Shared.NextInt64();

    public void Acknowledge() { if (State is FusionJobState.Done or FusionJobState.Failed) State = FusionJobState.Idle; }

    /// <summary>Parents that an adoption would consume (never base species, D-025).</summary>
    public IEnumerable<MonsterBlueprint> ConsumableParents(CollectionController collection) =>
        !ConsumeParents ? [] : new[] { ParentA, ParentB }.OfType<MonsterBlueprint>().Where(p => collection.IsSaved(p.Id));

    public void ClearParents()
    {
        RefA = RefB = null;
        ParentA = ParentB = null;
        Parameters = Parameters with { Controls = [] };
    }
}
