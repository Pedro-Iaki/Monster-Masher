using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.Core.Fusion;

namespace Chimera.App.Presenters;

public sealed record MixerParamsVm(
    float GenomeCountPct, float MinGenomeCountPct,
    int Quality, int MaxQuality, string QualityInfo,
    int Degrees, int DegreesUsed, int MaxDegrees,
    int Mutation, IReadOnlyList<string> MutationNames, string MutationInfo,
    float Integrity, int Choices, int MaxChoices,
    string Seed, bool ConsumeParents);

public sealed record MixerVm(
    IReadOnlyList<PickerEntry> LibraryA, IReadOnlyList<PickerEntry> ChimerasA,
    IReadOnlyList<PickerEntry> LibraryB, IReadOnlyList<PickerEntry> ChimerasB,
    MonsterCardVm? CardA, MonsterCardVm? CardB,
    MixerParamsVm Params,
    string Preview,
    IReadOnlyList<string> Problems,
    bool Running, float Progress, string ProgressText, string? Error, string Status);

public abstract record MixerIntent
{
    public sealed record Pick(int Slot, MonsterRef Ref) : MixerIntent;
    public sealed record ToggleGenome(int Slot, int Uid) : MixerIntent;
    public sealed record SetCount(float Value) : MixerIntent;
    public sealed record SetQuality(int Value) : MixerIntent;
    public sealed record SetDegrees(int Value) : MixerIntent;
    public sealed record SetMutation(int Value) : MixerIntent;
    public sealed record SetIntegrity(float Value) : MixerIntent;
    public sealed record SetChoices(int Value) : MixerIntent;
    public sealed record SetConsume(bool Value) : MixerIntent;
    public sealed record RerollSeed : MixerIntent;
    public sealed record Swap : MixerIntent;
    public sealed record Fuse : MixerIntent;
    public sealed record Back : MixerIntent;
}

/// <summary>Monster mixer (FR-41): parents, parameters, degrees of control, background fusion.</summary>
public sealed class MixerPresenter(AppServices s) : IPresenter<MixerVm, MixerIntent>
{
    private string _status = "";
    private FusionController F => s.Fusion;

    public void OnEnter() => F.RefreshParents(s.Collection);

    public void Update(float frameTime)
    {
        F.Poll();
        if (F.State == FusionJobState.Done)
        {
            F.Acknowledge();
            s.Navigator.Push(ScreenId.FusionResults);
        }
    }

    public MixerVm BuildViewModel()
    {
        var p = F.Parameters;
        var b = s.Content.Balance.Fusion;
        var q = b.QualityFor(p.Quality);
        var m = b.MutationFor(p.Mutation.ToString());
        var chimeraA = F.RefA?.ChimeraId;
        var chimeraB = F.RefB?.ChimeraId;
        var paramsVm = new MixerParamsVm(
            (float)p.GenomeCountPct, (float)b.MinGenomeCountPct,
            p.Quality, b.Quality.Count, $"{q.Offspring} offspring, top {q.TopPct:0}%",
            p.DegreesOfControl, p.Controls.Count, b.MaxDegreesOfControl,
            (int)p.Mutation, Enum.GetNames<MutationLevel>(), $"{m.Min:P0}-{m.Max:P0} of genomes (avg {m.Avg:P0})",
            (float)p.Integrity, p.OffspringChoices, b.MaxOffspringChoices,
            F.Seed.ToString("X"), F.ConsumeParents);

        var preview = "";
        if (F.ParentA is { } pa && F.ParentB is { } pb)
        {
            var depth = Math.Max(pa.FusionDepth, pb.FusionDepth) + 1;
            var total = pa.GenomeCount + pb.GenomeCount;
            preview = $"Offspring: depth {depth}, {b.SlotsForDepth(depth)} trait slots, ~{Math.Ceiling(p.GenomeCountPct * total)} of {total} genomes kept. " +
                      $"Consumes: {(F.ConsumableParents(s.Collection).Any() ? string.Join(", ", F.ConsumableParents(s.Collection).Select(x => x.Name)) : "nothing (base monsters are infinite)")}";
        }

        var progressText = F.Progress.Stage switch
        {
            FusionStage.Generating => $"Generating offspring {F.Progress.Completed}/{F.Progress.Total}",
            FusionStage.Calibrating => "Calibrating scenario baselines...",
            FusionStage.Simulating => $"Simulated fights {F.Progress.Completed}/{F.Progress.Total}",
            FusionStage.Ranking => "Ranking...",
            _ => "",
        };
        var fraction = F.Progress.Stage switch
        {
            FusionStage.Generating => 0.1f * (float)F.Progress.Fraction,
            FusionStage.Calibrating => 0.12f,
            FusionStage.Simulating => 0.15f + 0.85f * (float)F.Progress.Fraction,
            _ => 1f,
        };

        return new MixerVm(
            PickerEntries.Library(s, r => r == F.RefA), PickerEntries.Chimeras(s, r => r == F.RefA, id => id == chimeraB),
            PickerEntries.Library(s, r => r == F.RefB), PickerEntries.Chimeras(s, r => r == F.RefB, id => id == chimeraA),
            F.ParentA is null ? null : s.Cards.Build(F.ParentA, uid => Mark(F.ParentA.Id, uid)),
            F.ParentB is null ? null : s.Cards.Build(F.ParentB, uid => Mark(F.ParentB.Id, uid)),
            paramsVm, preview, F.Validate(),
            F.State == FusionJobState.Running, fraction, progressText, F.Error, _status);
    }

    private ControlMark Mark(Guid parent, int uid)
    {
        var c = F.Parameters.Controls.FirstOrDefault(c => c.ParentId == parent && c.GenomeUid == uid);
        return c is null ? ControlMark.None : c.Include ? ControlMark.Include : ControlMark.Exclude;
    }

    public void Handle(MixerIntent intent)
    {
        if (F.State == FusionJobState.Running && intent is not MixerIntent.Back) return;
        var p = F.Parameters;
        switch (intent)
        {
            case MixerIntent.Pick pick:
                var bp = s.Collection.Instantiate(pick.Ref);
                if (pick.Slot == 0) { F.RefA = pick.Ref; F.ParentA = bp; }
                else { F.RefB = pick.Ref; F.ParentB = bp; }
                F.Parameters = p with { Controls = p.Controls.Where(c => c.ParentId == F.ParentA?.Id || c.ParentId == F.ParentB?.Id).ToList() };
                break;
            case MixerIntent.ToggleGenome t:
                Toggle(t.Slot, t.Uid);
                break;
            case MixerIntent.SetCount v: F.Parameters = p with { GenomeCountPct = Math.Round(v.Value, 2) }; break;
            case MixerIntent.SetQuality v: F.Parameters = p with { Quality = v.Value }; break;
            case MixerIntent.SetDegrees v:
                F.Parameters = p with { DegreesOfControl = v.Value, Controls = p.Controls.Take(v.Value).ToList() };
                break;
            case MixerIntent.SetMutation v: F.Parameters = p with { Mutation = (MutationLevel)v.Value }; break;
            case MixerIntent.SetIntegrity v: F.Parameters = p with { Integrity = Math.Round(v.Value, 2) }; break;
            case MixerIntent.SetChoices v: F.Parameters = p with { OffspringChoices = v.Value }; break;
            case MixerIntent.SetConsume v: F.ConsumeParents = v.Value; break;
            case MixerIntent.RerollSeed: F.RerollSeed(); break;
            case MixerIntent.Swap:
                (F.RefA, F.RefB) = (F.RefB, F.RefA);
                (F.ParentA, F.ParentB) = (F.ParentB, F.ParentA);
                break;
            case MixerIntent.Fuse:
                _status = F.Start() ? "" : string.Join(" ", F.Validate());
                break;
            case MixerIntent.Back:
                s.Navigator.Back();
                break;
        }
    }

    /// <summary>Cycles neutral → include → exclude → neutral, limited by degrees of control.</summary>
    private void Toggle(int slot, int uid)
    {
        var parent = slot == 0 ? F.ParentA : F.ParentB;
        if (parent is null) return;
        var p = F.Parameters;
        var controls = p.Controls.ToList();
        var existing = controls.FirstOrDefault(c => c.ParentId == parent.Id && c.GenomeUid == uid);
        if (existing is null)
        {
            if (controls.Count >= p.DegreesOfControl)
            {
                _status = p.DegreesOfControl == 0 ? "Raise 'Degrees of control' to force genomes in or out." : "All degrees of control are used.";
                return;
            }
            controls.Add(new ControlPick(parent.Id, uid, true));
        }
        else
        {
            controls.Remove(existing);
            if (existing.Include) controls.Add(existing with { Include = false });
        }
        _status = "";
        F.Parameters = p with { Controls = controls };
    }
}
