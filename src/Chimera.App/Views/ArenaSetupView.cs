using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class ArenaSetupView : IView<ArenaSetupVm, ArenaSetupIntent>
{
    public void Draw(ArenaSetupVm vm, Ui ui, List<ArenaSetupIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        TopBar.Draw(ui, "Arena setup", () => intents.Add(new ArenaSetupIntent.Back()));
        const float top = 64;

        var picked = PickerListView.Draw(ui, new Rectangle(12, top, 280, h - top - 12), "setup-list", "Add monsters", vm.Library, vm.Chimeras);
        if (picked is not null) intents.Add(new ArenaSetupIntent.Add(picked.Ref));

        var x = 304f;
        var colW = (w - x - 12 - 330) / 2;
        var t = ui.Segmented(new Rectangle(x, top, colW * 2 + 10, 44), "Clicking a monster in the list adds it to:", ["Team 1 (teal)", "Team 2 (coral)"], vm.AddTeam, "Which team the next monster you click joins.");
        if (t != vm.AddTeam) intents.Add(new ArenaSetupIntent.SetAddTeam(t));
        DrawTeam(ui, intents, new Rectangle(x, top + 56, colW, h - top - 150), "Team 1", 0, vm.Team0);
        DrawTeam(ui, intents, new Rectangle(x + colW + 10, top + 56, colW, h - top - 150), "Team 2", 1, vm.Team1);

        var right = new Rectangle(w - 330, top, 318, h - top - 12);
        ui.Panel(right, "Scenario presets");
        var py = right.Y + 40;
        ui.Text(vm.SubjectName is null ? "Add a subject to team 1 first." : $"Subject: {vm.SubjectName}", right.X + 10, py, Theme.FontSmall, Theme.TextDim);
        py += 24;
        foreach (var p in vm.Presets)
        {
            if (ui.Button(new Rectangle(right.X + 10, py, right.Width - 20, 32), p.Name, p.Description + "\nReplaces both teams, keeping the first monster of team 1 as the subject.", selected: p.Selected))
                intents.Add(new ArenaSetupIntent.Preset(p.Id));
            py += 38;
        }
        py += 10;
        ui.Text("Same setups as the fusion's simulated fights.\nThe roster depends on the seed.", right.X + 10, py, Theme.FontSmall, Theme.TextFaint);
        py += 50;
        var limit = ui.Stepper(new Rectangle(right.X + 10, py, right.Width - 20, 44), "Time limit (s)", vm.TimeLimit, 10, 600, "The fight ends without a winner at this time.", step: 10);
        if (limit != vm.TimeLimit) intents.Add(new ArenaSetupIntent.SetTimeLimit(limit));
        py += 56;
        ui.Text($"Seed {vm.Seed}", right.X + 10, py + 6, Theme.FontNormal, Theme.Text);
        if (ui.Button(new Rectangle(right.X + right.Width - 110, py, 100, 30), "Reroll", "Pick another seed. The same seed and teams always give the same fight. Presets also draw new opponents.")) intents.Add(new ArenaSetupIntent.RerollSeed());
        py += 44;
        if (ui.Button(new Rectangle(right.X + 10, py, right.Width - 20, 30), "Clear teams", "Remove every monster from both teams.")) intents.Add(new ArenaSetupIntent.Clear());
        if (ui.Button(new Rectangle(right.X + 10, right.Y + right.Height - 64, right.Width - 20, 54), "START FIGHT", vm.CanStart ? "Watch the fight. It uses the active balance profile." : "Each team needs at least one monster.", vm.CanStart, primary: true))
            intents.Add(new ArenaSetupIntent.Start());

        ui.Text(vm.Title, x, h - 80, Theme.FontLarge, Theme.Text);
    }

    private static void DrawTeam(Ui ui, List<ArenaSetupIntent> intents, Rectangle r, string title, int team, IReadOnlyList<TeamMemberVm> members)
    {
        ui.Panel(r, $"{title} ({members.Count})");
        Raylib.DrawRectangle((int)r.X, (int)r.Y, 4, 30, Theme.Team(team));
        var area = new Rectangle(r.X + 1, r.Y + 31, r.Width - 2, r.Height - 32);
        var off = ui.BeginScroll($"team-{team}", area, members.Count * 30 + 6);
        for (var i = 0; i < members.Count; i++)
        {
            var m = members[i];
            var y = area.Y + 4 + i * 30 - off;
            Raylib.DrawCircle((int)area.X + 18, (int)y + 13, 8, Theme.FromRgb(m.Color));
            ui.Text(ui.Ellipsize(m.Name, Theme.FontNormal, area.Width - 150), area.X + 34, y + 3, Theme.FontNormal, Theme.Text);
            ui.Text(m.Scale, area.X + area.Width - 200, y + 5, Theme.FontSmall, Theme.TextFaint);
            if (ui.Button(new Rectangle(area.X + area.Width - 40, y, 28, 26), "x", $"Remove {m.Name} from this team.")) intents.Add(new ArenaSetupIntent.Remove(team, i));
        }
        ui.EndScroll();
    }
}
