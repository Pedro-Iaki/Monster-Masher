using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.Core.Scenarios;

namespace Chimera.App.Presenters;

public sealed record TeamMemberVm(string Name, uint Color, string Scale);
public sealed record PresetVm(string Id, string Name, string Description, bool Selected);

public sealed record ArenaSetupVm(
    IReadOnlyList<PickerEntry> Library,
    IReadOnlyList<PickerEntry> Chimeras,
    IReadOnlyList<TeamMemberVm> Team0,
    IReadOnlyList<TeamMemberVm> Team1,
    int AddTeam,
    IReadOnlyList<PresetVm> Presets,
    string? SubjectName,
    string Seed,
    int TimeLimit,
    string Title,
    bool CanStart);

public abstract record ArenaSetupIntent
{
    public sealed record Add(MonsterRef Ref) : ArenaSetupIntent;
    public sealed record Remove(int Team, int Index) : ArenaSetupIntent;
    public sealed record SetAddTeam(int Team) : ArenaSetupIntent;
    public sealed record Preset(string ScenarioId) : ArenaSetupIntent;
    public sealed record SetTimeLimit(int Seconds) : ArenaSetupIntent;
    public sealed record RerollSeed : ArenaSetupIntent;
    public sealed record Clear : ArenaSetupIntent;
    public sealed record Start : ArenaSetupIntent;
    public sealed record Back : ArenaSetupIntent;
}

/// <summary>Arena setup (FR-43): scenario presets around a subject, or custom teams.</summary>
public sealed class ArenaSetupPresenter(AppServices s) : IPresenter<ArenaSetupVm, ArenaSetupIntent>
{
    private int _addTeam;

    private ArenaSetup Setup => s.Arena.Setup;

    public ArenaSetupVm BuildViewModel()
    {
        static string Scale(ArenaSetup.Slot slot) =>
            slot.DamageScale == 1 && slot.HpScale == 1 ? "" : $"dmg x{slot.DamageScale:0.##} hp x{slot.HpScale:0.##}";
        var team0 = Setup.Slots.Where(x => x.Team == 0).Select(x => new TeamMemberVm(x.Blueprint.Name, x.Blueprint.Color, Scale(x))).ToList();
        var team1 = Setup.Slots.Where(x => x.Team == 1).Select(x => new TeamMemberVm(x.Blueprint.Name, x.Blueprint.Color, Scale(x))).ToList();
        var presets = s.Content.Scenarios.Select(x => new PresetVm(x.Id, x.Name, x.Description, x.Id == s.Arena.ScenarioId)).ToList();
        var subject = Setup.Slots.FirstOrDefault(x => x.Team == 0)?.Blueprint.Name;
        return new ArenaSetupVm(
            PickerEntries.Library(s, _ => false), PickerEntries.Chimeras(s, _ => false),
            team0, team1, _addTeam, presets, subject, s.Arena.Seed.ToString(), (int)Setup.TimeLimit, Setup.Title,
            team0.Count > 0 && team1.Count > 0);
    }

    public void Handle(ArenaSetupIntent intent)
    {
        switch (intent)
        {
            case ArenaSetupIntent.Add add:
                var bp = s.Collection.Instantiate(add.Ref);
                if (bp is null) break;
                Setup.Slots.Add(new ArenaSetup.Slot(bp, _addTeam));
                s.Arena.ScenarioId = null;
                Setup.Title = "Custom fight";
                break;
            case ArenaSetupIntent.Remove rem:
                var members = Setup.Slots.Where(x => x.Team == rem.Team).ToList();
                if (rem.Index < members.Count) Setup.Slots.Remove(members[rem.Index]);
                s.Arena.ScenarioId = null;
                break;
            case ArenaSetupIntent.SetAddTeam t:
                _addTeam = t.Team;
                break;
            case ArenaSetupIntent.Preset p:
                var subject = Setup.Slots.FirstOrDefault(x => x.Team == 0)?.Blueprint ?? s.Content.GetSpecies("minotaur").CreateCopy();
                s.Arena.UseScenario(s.Content.GetScenario(p.ScenarioId), subject, s.Arena.Seed);
                break;
            case ArenaSetupIntent.SetTimeLimit t:
                Setup.TimeLimit = Math.Clamp(t.Seconds, 10, 600);
                break;
            case ArenaSetupIntent.RerollSeed:
                s.Arena.Seed = (ulong)Random.Shared.Next(1, 1_000_000);
                if (s.Arena.ScenarioId is { } id) Handle(new ArenaSetupIntent.Preset(id));
                break;
            case ArenaSetupIntent.Clear:
                Setup.Slots.Clear();
                s.Arena.ScenarioId = null;
                break;
            case ArenaSetupIntent.Start:
                s.Navigator.Push(ScreenId.Arena);
                break;
            case ArenaSetupIntent.Back:
                s.Navigator.Back();
                break;
        }
    }
}
