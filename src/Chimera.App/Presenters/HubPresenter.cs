using Chimera.App.Controllers;
using Chimera.App.Framework;

namespace Chimera.App.Presenters;

public sealed record HubVm(
    IReadOnlyList<PickerEntry> Library,
    IReadOnlyList<PickerEntry> Chimeras,
    MonsterCardVm? Card,
    bool SelectionIsChimera,
    string Status,
    string SavePath,
    string ActiveProfile,
    string? ConfirmDelete);

public abstract record HubIntent
{
    public sealed record Select(MonsterRef Ref) : HubIntent;
    public sealed record OpenMixer : HubIntent;
    public sealed record OpenArena : HubIntent;
    public sealed record OpenProfiles : HubIntent;
    public sealed record SendToMixer(int Slot) : HubIntent;
    public sealed record TestInArena : HubIntent;
    /// <summary>Asks first; <see cref="AnswerDelete"/> decides.</summary>
    public sealed record Delete : HubIntent;
    public sealed record AnswerDelete(bool Yes) : HubIntent;
    public sealed record GrantFree : HubIntent;
    public sealed record Quit : HubIntent;
}

/// <summary>Collection browser (FR-40).</summary>
public sealed class HubPresenter(AppServices s) : IPresenter<HubVm, HubIntent>
{
    private MonsterRef? _selected;
    private string _status = "";
    private bool _confirmDelete;

    public void OnEnter()
    {
        if (_selected is { ChimeraId: { } id } && !s.Collection.IsSaved(id)) _selected = null;
        _selected ??= s.Collection.Chimeras.Count > 0 ? MonsterRef.Chimera(s.Collection.Chimeras[^1].Id) : MonsterRef.Species("minotaur");
        if (s.Collection.LoadWarnings.Count > 0) _status = string.Join(" ", s.Collection.LoadWarnings);
    }

    public HubVm BuildViewModel()
    {
        var bp = _selected is null ? null : s.Collection.Peek(_selected);
        return new HubVm(
            PickerEntries.Library(s, r => r == _selected),
            PickerEntries.Chimeras(s, r => r == _selected),
            bp is null ? null : s.Cards.Build(bp),
            _selected is { ChimeraId: not null },
            _status,
            s.Collection.SavePath,
            s.Provider.Active.Name,
            _confirmDelete ? $"Delete {bp?.Name} from your collection?" : null);
    }

    public void Handle(HubIntent intent)
    {
        switch (intent)
        {
            case HubIntent.Select sel:
                _selected = sel.Ref;
                break;
            case HubIntent.OpenMixer:
                s.Navigator.Push(ScreenId.Mixer);
                break;
            case HubIntent.OpenProfiles:
                s.Navigator.Push(ScreenId.Profiles);
                break;
            case HubIntent.OpenArena:
                s.Navigator.Push(ScreenId.ArenaSetup);
                break;
            case HubIntent.SendToMixer send when _selected is not null:
                if (send.Slot == 0) { s.Fusion.RefA = _selected; s.Fusion.ParentA = s.Collection.Instantiate(_selected); }
                else { s.Fusion.RefB = _selected; s.Fusion.ParentB = s.Collection.Instantiate(_selected); }
                s.Fusion.Parameters = s.Fusion.Parameters with { Controls = [] };
                s.Navigator.Push(ScreenId.Mixer);
                break;
            case HubIntent.TestInArena when _selected is not null:
                var subject = s.Collection.Instantiate(_selected);
                if (subject is null) break;
                s.Arena.UseScenario(s.Content.GetScenario("duel"), subject, s.Arena.Seed);
                s.Navigator.Push(ScreenId.ArenaSetup);
                break;
            case HubIntent.Delete when _selected is { ChimeraId: not null }:
                _confirmDelete = true;
                break;
            case HubIntent.AnswerDelete answer when _confirmDelete && _selected is { ChimeraId: { } id }:
                _confirmDelete = false;
                if (!answer.Yes) break;
                s.Collection.Delete(id);
                _status = "Deleted.";
                _selected = null;
                OnEnter();
                break;
            case HubIntent.GrantFree when _selected is { ChimeraId: { } id }:
                var name = s.Collection.GrantFreeGenome(id);
                _status = name is null ? "No compatible free genome available (or limit reached)." : $"Granted free genome: {name}.";
                break;
            case HubIntent.Quit:
                s.Navigator.Quit();
                break;
        }
    }
}
