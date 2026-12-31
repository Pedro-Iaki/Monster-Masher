using System.Numerics;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class ArenaView : IView<ArenaVm, ArenaIntent>
{
    private const float SideW = 360;

    public void Draw(ArenaVm vm, Ui ui, List<ArenaIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        var viewport = new Rectangle(0, 52, w - SideW, h - 52);
        var cam = WorldRenderer.Camera(vm, viewport);
        WorldRenderer.Draw(ui, vm, viewport, cam);
        HandleWorldInput(ui, vm, intents, viewport, cam);

        TopBar.Draw(ui, vm.Title, () => intents.Add(new ArenaIntent.Back()));
        DrawControls(ui, vm, intents, w);
        DrawSidePanel(ui, vm, intents, new Rectangle(w - SideW, 52, SideW, h - 52));
        if (vm.Finished) ui.TextCentered(vm.Outcome, new Rectangle(viewport.X, viewport.Y + 12, viewport.Width, 40), Theme.FontTitle, Theme.Warn);
        if (vm.ShowStats) DrawStats(ui, vm, intents, viewport);
    }

    private static void HandleWorldInput(Ui ui, ArenaVm vm, List<ArenaIntent> intents, Rectangle viewport, Camera2D cam)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Space)) intents.Add(new ArenaIntent.TogglePause());
        if (Raylib.IsKeyPressed(KeyboardKey.One)) intents.Add(new ArenaIntent.SetSpeed(1));
        if (Raylib.IsKeyPressed(KeyboardKey.Two)) intents.Add(new ArenaIntent.SetSpeed(2));
        if (Raylib.IsKeyPressed(KeyboardKey.Three)) intents.Add(new ArenaIntent.SetSpeed(4));
        if (Raylib.IsKeyPressed(KeyboardKey.Four)) intents.Add(new ArenaIntent.SetSpeed(8));
        if (Raylib.IsKeyPressed(KeyboardKey.R)) intents.Add(new ArenaIntent.Restart());
        if (Raylib.IsKeyPressed(KeyboardKey.S)) intents.Add(new ArenaIntent.ToggleStats());
        if (Raylib.IsKeyPressed(KeyboardKey.Period)) intents.Add(new ArenaIntent.StepOnce());
        if (Raylib.IsKeyPressed(KeyboardKey.C)) intents.Add(new ArenaIntent.ResetCamera());
        if (Raylib.IsKeyPressed(KeyboardKey.F))
        {
            var first = vm.Monsters.FirstOrDefault(m => m.Alive);
            intents.Add(new ArenaIntent.Follow(vm.Monsters.FirstOrDefault(m => m.Followed) is null ? first?.Id : null));
        }
        if (vm.ShowStats || !ui.Hover(viewport)) return;
        if (ui.Wheel != 0) intents.Add(new ArenaIntent.Zoom(ui.Wheel > 0 ? 1.15f : 1 / 1.15f));
        if (Raylib.IsMouseButtonDown(MouseButton.Right))
        {
            var d = Raylib.GetMouseDelta();
            if (d != Vector2.Zero) intents.Add(new ArenaIntent.Pan(-d / cam.Zoom));
        }
        if (ui.MousePressed)
        {
            var world = Raylib.GetScreenToWorld2D(ui.Mouse, cam);
            var hit = vm.Entities.Where(e => e.Shape == Shape.Ball && Vector2.Distance(e.Pos, world) <= e.Radius + 8)
                .OrderBy(e => Vector2.Distance(e.Pos, world)).FirstOrDefault();
            if (hit.Id != 0) intents.Add(new ArenaIntent.Follow(hit.Id));
        }
    }

    private static void DrawControls(Ui ui, ArenaVm vm, List<ArenaIntent> intents, int w)
    {
        var x = w - SideW - 560f;
        if (ui.Button(new Rectangle(x, 9, 90, 34), vm.Paused ? "Play" : "Pause", "Space: pause or continue the fight.")) intents.Add(new ArenaIntent.TogglePause());
        x += 96;
        foreach (var sp in new[] { 1, 2, 4, 8 })
        {
            if (ui.Button(new Rectangle(x, 9, 48, 34), $"x{sp}", $"Run the fight at {sp} times normal speed (keys 1 to 4).", selected: vm.Speed == sp)) intents.Add(new ArenaIntent.SetSpeed(sp));
            x += 52;
        }
        if (ui.Button(new Rectangle(x + 4, 9, 90, 34), "Restart", "R: fight again with the same seed and the active balance profile.")) intents.Add(new ArenaIntent.Restart());
        if (ui.Button(new Rectangle(x + 100, 9, 80, 34), "Stats", "S: damage, healing and kills of every monster.", selected: vm.ShowStats)) intents.Add(new ArenaIntent.ToggleStats());
        ui.Text(vm.Clock, w - SideW + 10, 16, Theme.FontNormal, Theme.Text);
        ui.Text($"{vm.Entities.Count} ent  {vm.EventsLastTick} ev/tick", w - SideW + 150, 18, Theme.FontSmall, Theme.TextFaint);
        ui.Hint(new Rectangle(w - SideW + 4, 8, SideW - 8, 36), "Fight time and limit, number of entities in the arena, and trait events in the last simulation step.");
    }

    private static void DrawSidePanel(Ui ui, ArenaVm vm, List<ArenaIntent> intents, Rectangle r)
    {
        ui.Panel(r);
        var listH = MathF.Min(vm.Monsters.Count * 44 + 40, r.Height * 0.5f);
        var listRect = new Rectangle(r.X, r.Y, r.Width, listH);
        ui.Panel(listRect, "Monsters (click to follow)");
        var area = new Rectangle(r.X + 1, r.Y + 31, r.Width - 2, listH - 32);
        var off = ui.BeginScroll("arena-monsters", area, vm.Monsters.Count * 44 + 4);
        for (var i = 0; i < vm.Monsters.Count; i++)
        {
            var m = vm.Monsters[i];
            var y = area.Y + 2 + i * 44 - off;
            var row = new Rectangle(area.X + 4, y, area.Width - 14, 42);
            if (m.Followed) Raylib.DrawRectangleRec(row, Theme.AccentDark);
            else if (ui.Hover(row)) Raylib.DrawRectangleRec(row, Theme.ButtonHover);
            if (ui.Clicked(row)) intents.Add(new ArenaIntent.Follow(m.Followed ? null : m.Id));
            ui.Hint(row, $"K = kills, D = damage dealt.\nClick to {(m.Followed ? "stop following" : "follow")} it with the camera and see its traits." + (m.Looping ? "\nLOOP: its traits trigger each other without end and are being held back." : ""), m.Name);
            Raylib.DrawRectangle((int)row.X, (int)row.Y + 2, 4, 38, Theme.Team(m.Team));
            Raylib.DrawCircle((int)row.X + 20, (int)row.Y + 14, 8, Theme.FromRgb(m.Color));
            var color = m.Alive ? Theme.Text : Theme.TextFaint;
            ui.Text(ui.Ellipsize(m.Name, Theme.FontSmall + 1, 180), row.X + 34, row.Y + 4, Theme.FontSmall + 1, color);
            ui.Text($"K{m.Kills}  D{m.Damage:0}", row.X + row.Width - 90, row.Y + 5, Theme.FontSmall, Theme.TextDim);
            ui.Bar(new Rectangle(row.X + 34, row.Y + 26, row.Width - 140, 8), m.Hp, m.Alive ? Theme.Good : Theme.TextFaint);
            ui.Text(m.Alive ? m.HpText : "dead", row.X + row.Width - 98, row.Y + 22, Theme.FontSmall, color);
            if (m.Looping) ui.Text("LOOP", row.X + row.Width - 40, row.Y + 22, Theme.FontSmall, Theme.Bad);
        }
        ui.EndScroll();

        var focusRect = new Rectangle(r.X, r.Y + listH + 6, r.Width, r.Height - listH - 6);
        ui.Panel(focusRect, vm.Focus?.Name ?? "Follow a monster to see its traits");
        if (vm.Focus is null)
        {
            var help = "Wheel: zoom   Right-drag: pan   Click: follow\nSpace: pause   1-4: speed   R: restart\nS: stats   C: reset camera   .: step";
            var yy = focusRect.Y + 40;
            foreach (var l in help.Split('\n')) { ui.Text(l, focusRect.X + 10, yy, Theme.FontSmall, Theme.TextDim); yy += 20; }
            return;
        }
        var fy = focusRect.Y + 38;
        foreach (var line in vm.Focus.Lines)
        foreach (var wrapped in ui.Wrap(line, Theme.FontSmall, focusRect.Width - 20))
        {
            if (fy > focusRect.Y + focusRect.Height - 20) break;
            ui.Text(wrapped, focusRect.X + 10, fy, Theme.FontSmall, line.StartsWith("LOOP") ? Theme.Bad : line.StartsWith('[') ? Theme.Text : Theme.TextDim);
            fy += 18;
        }
    }

    private static void DrawStats(Ui ui, ArenaVm vm, List<ArenaIntent> intents, Rectangle viewport)
    {
        var r = new Rectangle(viewport.X + 40, viewport.Y + 60, viewport.Width - 80, MathF.Min(viewport.Height - 120, vm.Stats.Count * 26 + 110));
        Raylib.DrawRectangleRec(r, new Color(14, 16, 22, 235));
        Raylib.DrawRectangleLinesEx(r, 1, Theme.PanelBorder);
        ui.Text(vm.Finished ? $"Fight over: {vm.Outcome}" : "Live stats", r.X + 14, r.Y + 10, Theme.FontLarge, Theme.Text);
        string[] headers = ["Monster", "Dealt", "Taken", "Healing", "Shield", "Kills", "Actions", "Alive", "Loops"];
        var colW = (r.Width - 240) / (headers.Length - 1);
        float Col(int i) => i == 0 ? r.X + 14 : r.X + 240 + (i - 1) * colW;
        for (var i = 0; i < headers.Length; i++) ui.Text(headers[i], Col(i), r.Y + 48, Theme.FontSmall, Theme.TextDim);
        for (var j = 0; j < vm.Stats.Count; j++)
        {
            var s = vm.Stats[j];
            var y = r.Y + 72 + j * 26;
            if (y > r.Y + r.Height - 40) break;
            Raylib.DrawRectangle((int)r.X + 4, (int)y + 2, 4, 18, Theme.Team(s.Team));
            string[] values = [s.Name + (s.Died ? " (died)" : ""), s.Dealt, s.Taken, s.Healing, s.Shield, s.Kills, s.Activations, s.Alive, s.Loops];
            for (var i = 0; i < values.Length; i++)
                ui.Text(i == 0 ? ui.Ellipsize(values[i], Theme.FontSmall + 1, 220) : values[i], Col(i), y, Theme.FontSmall + 1,
                    i == 8 && s.Loops != "-" ? Theme.Bad : s.Died && i == 0 ? Theme.TextDim : Theme.Text);
        }
        if (ui.Button(new Rectangle(r.X + r.Width - 260, r.Y + r.Height - 40, 120, 30), "Restart", "R: fight again with the same seed and the active balance profile.")) intents.Add(new ArenaIntent.Restart());
        if (ui.Button(new Rectangle(r.X + r.Width - 130, r.Y + r.Height - 40, 120, 30), "Close", "S: back to the fight.")) intents.Add(new ArenaIntent.ToggleStats());
    }
}
