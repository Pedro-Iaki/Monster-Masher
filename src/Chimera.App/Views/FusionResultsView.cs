using Chimera.App.Formatting;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class FusionResultsView : IView<FusionResultsVm, ResultsIntent>
{
    public void Draw(FusionResultsVm vm, Ui ui, List<ResultsIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        TopBar.Draw(ui, "Fusion results", () => intents.Add(new ResultsIntent.Back()));
        if (ui.Button(new Rectangle(w - 390, 9, 180, 34), vm.ShowAll ? "Show alternatives" : "Show all offspring", vm.ShowAll ? "Back to the offspring you can choose from." : "List every generated offspring, including the excluded ones and why.")) intents.Add(new ResultsIntent.ToggleAll());
        if (ui.Button(new Rectangle(w - 200, 9, 188, 34), "Go to collection", "Leave without adopting anything else.")) intents.Add(new ResultsIntent.ToHub());

        foreach (var (line, i) in ui.Wrap(vm.Summary, Theme.FontSmall, w - 24).Select((l, i) => (l, i)))
            ui.Text(line, 12, 60 + i * 18, Theme.FontSmall, Theme.TextDim);
        ui.Text(vm.Status, 12, h - 28, Theme.FontNormal, Theme.Good);

        var top = 100f;
        var area = new Rectangle(12, top, w - 24, h - top - 40);
        if (vm.ShowAll) DrawAll(ui, vm, intents, area);
        else DrawAlternatives(ui, vm, intents, area);
    }

    private static void DrawAlternatives(Ui ui, FusionResultsVm vm, List<ResultsIntent> intents, Rectangle area)
    {
        if (vm.Alternatives.Count == 0)
        {
            ui.Panel(area);
            ui.TextCentered("No valid offspring. Try different parents or parameters.", area, Theme.FontLarge, Theme.Warn);
            return;
        }
        var n = vm.Alternatives.Count;
        var cw = (area.Width - (n - 1) * 10) / n;
        for (var i = 0; i < n; i++)
        {
            var alt = vm.Alternatives[i];
            var r = new Rectangle(area.X + i * (cw + 10), area.Y, cw, area.Height);
            DrawAlternative(ui, alt, r, vm.AdoptedIndex, intents, $"alt-{i}");
        }
    }

    private static void DrawAlternative(Ui ui, AlternativeVm alt, Rectangle r, int? adopted, List<ResultsIntent> intents, string id)
    {
        const float headerH = 150;
        ui.Panel(new Rectangle(r.X, r.Y, r.Width, headerH));
        var x = r.X + 10;
        ui.Text($"#{alt.Rank}  {alt.Category}", x, r.Y + 8, Theme.FontLarge, Theme.Accent);
        ui.Text($"Score {alt.Final:0}  =  fight {alt.Fight:0}  +  {alt.MaterialWeight:0.##} x material {alt.Material:0}", x, r.Y + 38, Theme.FontSmall, Theme.Text);
        if (ui.Hover(new Rectangle(x, r.Y + 36, r.Width - 20, 20)))
            ui.Tooltip("Fight score: best scenario, 100 = benchmark monster.\nMaterial: top trait + top genomes cost, 100 = average base monster.");
        ui.Text($"Chimeric level {alt.Level:0.0}  |  {alt.Mutated} mutated", x, r.Y + 58, Theme.FontSmall, Theme.TextDim);
        // Scenario bars: 100 = benchmark monster.
        var barY = r.Y + 80;
        var barW = (r.Width - 20) / Math.Max(1, alt.Scenarios.Count);
        var maxScore = Math.Max(200, alt.Scenarios.Select(s => s.Score).DefaultIfEmpty(0).Max());
        foreach (var (sc, i) in alt.Scenarios.Select((s, i) => (s, i)))
        {
            var bx = x + i * barW;
            var full = 34f;
            var fill = (float)(sc.Score / maxScore) * full;
            Raylib.DrawRectangle((int)bx + 4, (int)barY, (int)barW - 8, (int)full, new Color(0, 0, 0, 90));
            Raylib.DrawRectangle((int)bx + 4, (int)(barY + full - fill), (int)barW - 8, (int)fill, sc.Best ? Theme.Good : Theme.AccentDark);
            var baseline = barY + full - (float)(100 / maxScore) * full;
            Raylib.DrawLine((int)bx + 2, (int)baseline, (int)(bx + barW - 2), (int)baseline, Theme.TextFaint);
            ui.Text(ui.Ellipsize(sc.Name, Theme.FontSmall - 2, barW - 2), bx + 2, barY + full + 2, Theme.FontSmall - 2, Theme.TextDim);
            if (ui.Hover(new Rectangle(bx, barY, barW, full + 16))) ui.Tooltip($"{sc.Name}: {sc.Score:0} (100 = benchmark monster)");
        }

        var cardRect = new Rectangle(r.X, r.Y + headerH + 6, r.Width, r.Height - headerH - 56);
        MonsterCardView.Draw(ui, cardRect, alt.Card, id);
        var by = r.Y + r.Height - 44;
        var bw = (r.Width - 10) / 2;
        var adoptLabel = adopted == alt.Index ? "Adopted" : "Adopt";
        if (ui.Button(new Rectangle(r.X, by, bw, 40), adoptLabel, adopted is null ? "Add this offspring to your collection. Saved parents are consumed if that option was on." : adopted == alt.Index ? "This offspring is in your collection." : "Only one offspring of a fusion can be adopted.", adopted is null, primary: true)) intents.Add(new ResultsIntent.Adopt(alt.Index));
        if (ui.Button(new Rectangle(r.X + bw + 10, by, bw, 40), "Test in arena", "Set up a fight with this offspring. You do not need to adopt it first.")) intents.Add(new ResultsIntent.Test(alt.Index));
    }

    private static void DrawAll(Ui ui, FusionResultsVm vm, List<ResultsIntent> intents, Rectangle area)
    {
        var tableW = vm.Inspected is null ? area.Width : area.Width * 0.55f;
        var table = new Rectangle(area.X, area.Y, tableW, area.Height);
        ui.Panel(table, "Every generated offspring (click to inspect)");
        string[] headers = ["Rank", "Name", "Score", "Fight", "Material", "Category", "Level", "Mut.", "Excluded"];
        float[] cols = [0, 50, 200, 260, 320, 395, 520, 580, 630];
        var hy = table.Y + 36;
        for (var i = 0; i < headers.Length; i++) ui.Text(headers[i], table.X + 10 + cols[i], hy, Theme.FontSmall, Theme.TextDim);
        var list = new Rectangle(table.X + 1, hy + 22, table.Width - 2, table.Height - 60);
        const int rowH = 22;
        var offset = ui.BeginScroll("all-rows", list, vm.Rows.Count * rowH);
        for (var i = 0; i < vm.Rows.Count; i++)
        {
            var row = vm.Rows[i];
            var y = list.Y + i * rowH - offset;
            if (y + rowH < list.Y || y > list.Y + list.Height) continue;
            var rr = new Rectangle(list.X + 2, y, list.Width - 10, rowH);
            if (vm.Inspected?.Index == row.Index) Raylib.DrawRectangleRec(rr, Theme.AccentDark);
            else if (ui.Hover(rr)) Raylib.DrawRectangleRec(rr, Theme.ButtonHover);
            if (ui.Clicked(rr)) intents.Add(new ResultsIntent.Inspect(row.Index));
            var color = row.Excluded is not null ? Theme.Bad : row.IsAlternative ? Theme.Good : Theme.Text;
            string[] values = [row.Rank, row.Name, row.Final, row.Fight, row.Material, row.Category, row.Level, row.Mutated, row.Excluded ?? ""];
            for (var c = 0; c < values.Length; c++)
            {
                var maxW = c + 1 < cols.Length ? cols[c + 1] - cols[c] - 6 : list.Width - cols[c] - 20;
                ui.Text(ui.Ellipsize(values[c], Theme.FontSmall, maxW), list.X + 9 + cols[c], y + 3, Theme.FontSmall, color);
            }
            ui.Hint(rr, row.Excluded ?? "Click to see its genomes and the fusion log.", row.Name);
        }
        ui.EndScroll();

        if (vm.Inspected is null) return;
        var detail = new Rectangle(table.X + table.Width + 10, area.Y, area.Width - table.Width - 10, area.Height);
        var notesH = 170f;
        DrawAlternative(ui, vm.Inspected, new Rectangle(detail.X, detail.Y, detail.Width, detail.Height - notesH - 8), vm.AdoptedIndex, intents, "inspect");
        var notes = new Rectangle(detail.X, detail.Y + detail.Height - notesH, detail.Width, notesH);
        ui.Panel(notes, "Fusion log");
        var nArea = new Rectangle(notes.X + 1, notes.Y + 31, notes.Width - 2, notes.Height - 32);
        var nOff = ui.BeginScroll("notes", nArea, vm.InspectedNotes.Count * 18 + 6);
        for (var i = 0; i < vm.InspectedNotes.Count; i++)
            ui.Text(ui.Ellipsize(vm.InspectedNotes[i], Theme.FontSmall - 1, nArea.Width - 20), nArea.X + 8, nArea.Y + 3 + i * 18 - nOff, Theme.FontSmall - 1, Theme.TextDim);
        ui.EndScroll();
    }
}
