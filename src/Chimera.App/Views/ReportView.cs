using System.Numerics;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.Balance.Reports;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class ReportView : IView<ReportVm, ReportIntent>
{
    private float _contentHeight = 1000;

    public void Draw(ReportVm vm, Ui ui, List<ReportIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        TopBar.Draw(ui, "Run report", () => intents.Add(new ReportIntent.Back()));
        const float top = 62;
        DrawRuns(ui, vm, intents, new Rectangle(12, top, 270, h - top - 12));

        var panel = new Rectangle(290, top, w - 302, h - top - 12);
        ui.Panel(panel);
        var area = new Rectangle(panel.X + 1, panel.Y + 1, panel.Width - 2, panel.Height - 2);
        var off = ui.BeginScroll("report", area, _contentHeight);
        var x = area.X + 16;
        var width = area.Width - 36;
        var y = DrawHead(ui, vm, intents, x, area.Y + 10 - off, width);
        if (vm.Figures.Count > 0)
        {
            y = DrawFigures(ui, vm.Figures, x, y, width, 104) + 14;
            y = DrawHighlights(ui, vm, x, y, width) + 14;
            y = DrawSpecies(ui, vm, intents, x, y, width) + 16;
            y = DrawDots(ui, vm, intents, x, y, width) + 16;
            y = DrawPacing(ui, vm, x, y, width) + 16;
            y = DrawFusion(ui, vm, x, y, width) + 16;
            y = DrawSettings(ui, vm, x, y) + 16;
        }
        ui.EndScroll();
        _contentHeight = y + off - area.Y;

        if (vm.ConfirmDelete is not null && ui.Dialog("Delete run", vm.ConfirmDelete, "Delete") is { } yes) intents.Add(new ReportIntent.AnswerDelete(yes));
    }

    // ------------------------------------------------------------------ run list

    private static void DrawRuns(Ui ui, ReportVm vm, List<ReportIntent> intents, Rectangle r)
    {
        ui.Panel(r, "Runs");
        var area = new Rectangle(r.X + 1, r.Y + 31, r.Width - 2, r.Height - 32);
        const int rowH = 46;
        var off = ui.BeginScroll("runs", area, vm.Runs.Count * rowH + 6);
        for (var i = 0; i < vm.Runs.Count; i++)
        {
            var run = vm.Runs[i];
            var row = new Rectangle(area.X + 4, area.Y + 3 + i * rowH - off, area.Width - 14, rowH - 4);
            if (run.IsShown) Raylib.DrawRectangleRounded(row, 0.15f, 4, Theme.AccentDark);
            else if (ui.Hover(row)) Raylib.DrawRectangleRounded(row, 0.15f, 4, Theme.ButtonHover);
            var select = new Rectangle(row.X, row.Y, row.Width - 100, row.Height);
            ui.Hint(select, run.IsShown ? "This report." : "Show this run.", run.Title);
            if (ui.Clicked(select)) intents.Add(new ReportIntent.Show(run.RunId));
            ui.Text(ui.Ellipsize(run.Title, Theme.FontSmall + 1, row.Width - 112), row.X + 8, row.Y + 4, Theme.FontSmall + 1, Theme.Text);
            ui.Text(ui.Ellipsize(run.Subtitle, Theme.FontSmall - 1, row.Width - 112), row.X + 8, row.Y + 23, Theme.FontSmall - 1, Theme.TextDim);
            if (!run.IsShown && ui.Button(new Rectangle(row.X + row.Width - 98, row.Y + 9, 68, 24), "Baseline",
                    run.IsBaseline ? vm.AutomaticBaseline ? "The report compares with this run, chosen automatically: the newest fair Default run."
                        : "The report compares with this run. Click to go back to the automatic baseline." : "Compare the shown run with this one.", selected: run.IsBaseline))
                intents.Add(new ReportIntent.SetBaseline(run.RunId));
            if (ui.Button(new Rectangle(row.X + row.Width - 26, row.Y + 9, 22, 24), "x", "Delete this run's data. Asks first.")) intents.Add(new ReportIntent.Delete(run.RunId));
        }
        ui.EndScroll();
    }

    // ------------------------------------------------------------------ head

    private static float DrawHead(Ui ui, ReportVm vm, List<ReportIntent> intents, float x, float y, float width)
    {
        ui.Text(vm.Title, x, y, Theme.FontTitle, Theme.Text);
        if (vm.Figures.Count > 0)
        {
            var text = vm.BaselineTitle ?? vm.NoBaselineText;
            var tx = x + ui.Measure(vm.Title, Theme.FontTitle) + 14;
            ui.Text(ui.Ellipsize(text, Theme.FontSmall + 1, x + width - tx - 130), tx, y + 13, Theme.FontSmall + 1, vm.BaselineTitle is null ? Theme.TextDim : Theme.Text);
            var comparing = vm.BaselineTitle is not null || vm.CanRunBaseline;
            if (ui.Toggle(new Rectangle(x + width - 116, y + 8, 116, 24), "Compare", comparing, "Show how this run differs from a baseline. Pick the baseline in the list on the left.") != comparing)
                intents.Add(new ReportIntent.SetComparing(!comparing));
        }
        y += 38;
        ui.Text(vm.Subtitle, x, y, Theme.FontSmall, Theme.TextDim);
        y += 24;
        if (vm.Error is not null) { ui.Text(ui.Ellipsize(vm.Error, Theme.FontNormal, width), x, y, Theme.FontNormal, Theme.Bad); y += 26; }
        foreach (var text in vm.Warnings)
        {
            Raylib.DrawRectangleRec(new Rectangle(x, y, width, 22), Theme.WithAlpha(Theme.Warn, 0.14f));
            ui.Text(ui.Ellipsize(text, Theme.FontSmall, width - 16), x + 8, y + 3, Theme.FontSmall, Theme.Text);
            ui.Hint(new Rectangle(x, y, width, 22), text);
            y += 25;
        }
        if (vm.Running)
        {
            ui.ProgressBar(new Rectangle(x, y, 420, 28), vm.Progress, vm.ProgressText);
            if (ui.Button(new Rectangle(x + 428, y, 80, 28), "Cancel", "Stop this batch. Nothing of it is stored.")) intents.Add(new ReportIntent.CancelBatch());
            y += 34;
        }
        else if (vm.CanRunBaseline)
        {
            if (ui.Button(new Rectangle(x, y, 230, 28), "Run matching baseline", "Runs the Default profile with this run's seed and sizes, then compares with it.", primary: true)) intents.Add(new ReportIntent.RunBaseline());
            y += 34;
        }
        return y + 6;
    }

    // ------------------------------------------------------------------ figures

    private static float DrawFigures(Ui ui, IReadOnlyList<FigureVm> figures, float x, float y, float width, float height)
    {
        const float gap = 10;
        var w = MathF.Min(330, (width - gap * (figures.Count - 1)) / figures.Count);
        for (var i = 0; i < figures.Count; i++)
        {
            var f = figures[i];
            var r = new Rectangle(x + i * (w + gap), y, w, height);
            Raylib.DrawRectangleRounded(r, 0.08f, 6, Theme.PanelHeader);
            ui.Hint(r, f.Tooltip, f.Name);
            ui.Text(ui.Ellipsize(f.Name, Theme.FontSmall, w - 20), r.X + 10, r.Y + 7, Theme.FontSmall, Theme.TextDim);
            ui.Text(f.Value, r.X + 10, r.Y + 25, 30, Theme.Text);
            var dx = r.X + 18 + ui.Measure(f.Value, 30);
            if (f.Delta is { } d) DrawDelta(ui, d, d.Change == 0 ? dx - 14 : dx, r.Y + 28, Theme.FontNormal); // no arrow, no gap
            var small = f.Delta is null ? "" : ui.Ellipsize($"{f.Was}, {f.Confidence}", Theme.FontSmall - 1, w - 20);
            ui.Text(small, r.X + 10, r.Y + 59, Theme.FontSmall - 1, Theme.TextDim);
            if (height < 90) continue;
            if (f.Gauge is { } g) DrawGauge(new Rectangle(r.X + 10, r.Y + 84, MathF.Min(90, w * 0.35f), 8), g);
            if (f.Target.Length > 0) ui.Text(ui.Ellipsize(f.Target, Theme.FontSmall - 1, w * 0.6f), r.X + 18 + MathF.Min(90, w * 0.35f), r.Y + 80, Theme.FontSmall - 1, Theme.TextDim);
        }
        return y + height;
    }

    /// <summary>Arrow and signed text. The arrow is green or red only where a target says which way is better.</summary>
    private static float DrawDelta(Ui ui, DeltaVm d, float x, float y, int size)
    {
        var alpha = d.Likely ? 1 : 0.55f;
        if (d.Change != 0)
        {
            var color = Theme.WithAlpha(DeltaColor(d), alpha);
            var (cx, cy, s) = (x + 5, y + size / 2f + 1, 4.5f);
            if (d.Change > 0) Raylib.DrawTriangle(new Vector2(cx, cy - s), new Vector2(cx - s, cy + s - 1), new Vector2(cx + s, cy + s - 1), color);
            else Raylib.DrawTriangle(new Vector2(cx - s, cy - s + 1), new Vector2(cx, cy + s), new Vector2(cx + s, cy - s + 1), color);
        }
        ui.Text(d.Text, x + 14, y, size, Theme.WithAlpha(Theme.Text, alpha));
        return x + 14 + ui.Measure(d.Text, size);
    }

    private static Color DeltaColor(DeltaVm d) => d.Verdict switch
    {
        Verdict.Better => Theme.Good,
        Verdict.Worse => Theme.Bad,
        _ => d.Change > 0 ? Theme.Up : Theme.Down,
    };

    /// <summary>Track with the target zone, a dot for this run and a tick for the baseline.</summary>
    private static void DrawGauge(Rectangle r, GaugeVm g)
    {
        float X(double t) => r.X + (float)Math.Clamp(t, 0, 1) * r.Width;
        Raylib.DrawRectangleRec(r, Theme.Button);
        Raylib.DrawRectangleRec(new Rectangle(X(g.Low), r.Y, X(g.High) - X(g.Low), r.Height), Theme.WithAlpha(Theme.Good, 0.35f));
        if (g.Before is { } b) Raylib.DrawRectangleRec(new Rectangle(X(b) - 1, r.Y - 3, 2, r.Height + 6), Theme.TextDim);
        var center = new Vector2(X(g.Value), r.Y + r.Height / 2);
        Raylib.DrawCircleV(center, 7, Theme.Panel);
        Raylib.DrawCircleV(center, 5, Theme.Text);
    }

    // ------------------------------------------------------------------ highlights

    private static float DrawHighlights(Ui ui, ReportVm vm, float x, float y, float width)
    {
        var left = y;
        var half = width * 0.44f;
        if (vm.BaselineTitle is not null)
        {
            left = Section(ui, "Biggest changes", x, y, "Species whose score in a scenario changed clearly more than luck explains. Stricter than the table below, because many cells are compared at once.");
            if (vm.Changes.Count == 0) { ui.Text("No score changed clearly more than luck explains.", x, left, Theme.FontSmall + 1, Theme.TextDim); left += 22; }
            foreach (var c in vm.Changes)
            {
                var row = new Rectangle(x, left - 2, half - 20, 22);
                if (ui.Hover(row)) { Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 10)); ui.Tooltip(c.Tooltip, c.Name); }
                ui.Text(ui.Ellipsize(c.Name, Theme.FontSmall + 1, half - 210), x, left, Theme.FontSmall + 1, Theme.Text);
                ui.Text($"{c.Before} → {c.After}", x + half - 200, left, Theme.FontSmall + 1, Theme.TextDim);
                DrawDelta(ui, c.Delta, x + half - 100, left, Theme.FontSmall + 1);
                left += 22;
            }
            if (vm.MoreChanges > 0) { ui.Text($"and {vm.MoreChanges} more in the table below", x, left, Theme.FontSmall, Theme.TextDim); left += 20; }
        }
        else half = 0;
        var right = Section(ui, "What stands out in this run", x + half, y, "Problems and confirmations judged by the targets under 'Report' in the profile.");
        foreach (var flag in vm.Flags)
        {
            Raylib.DrawCircle((int)(x + half) + 6, (int)right + 9, 4, flag.Kind == FlagKind.Ok ? Theme.Good : Theme.Warn);
            foreach (var line in ui.Wrap(flag.Text, Theme.FontSmall + 1, width - half - 24)) { ui.Text(line, x + half + 18, right, Theme.FontSmall + 1, Theme.Text); right += 20; }
            right += 2;
        }
        return MathF.Max(left, right);
    }

    // ------------------------------------------------------------------ species

    private static float DrawSpecies(Ui ui, ReportVm vm, List<ReportIntent> intents, float x, float y, float width)
    {
        var compare = vm.BaselineTitle is not null;
        var top = y;
        y = Section(ui, "Species strength", x, y, "Score of each base monster in each scenario. 100 = the benchmark monster.");
        if (compare)
        {
            var mode = ui.Segments(new Rectangle(x + width - 300, top + 2, 300, 24), ["Score", "Change", "Change %"], vm.Mode, "What the cells show. Faded changes may be luck.");
            if (mode != vm.Mode) intents.Add(new ReportIntent.SetMode(mode));
        }
        const float nameW = 150;
        var colW = MathF.Min(140, (width - nameW) / vm.Columns.Count);
        ui.Text("Species", x, y, Theme.FontSmall, Theme.TextDim);
        for (var i = 0; i < vm.Columns.Count; i++) ui.Text(vm.Columns[i], x + nameW + i * colW + 6, y, Theme.FontSmall, Theme.TextDim);
        y += 20;
        foreach (var s in vm.Species)
        {
            ui.Text(ui.Ellipsize(s.Name, Theme.FontSmall + 1, nameW - 8), x, y + 2, Theme.FontSmall + 1, Theme.Text);
            for (var i = 0; i < s.Cells.Count; i++)
            {
                if (s.Cells[i] is not { } c) continue;
                var cell = new Rectangle(x + nameW + i * colW, y, colW - 2, 21);
                var showsChange = c.Delta is { Text: "" };
                Raylib.DrawRectangleRec(cell, showsChange ? Theme.WithAlpha(c.Delta!.Change > 0 ? Theme.Up : Theme.Down, c.Delta.Likely ? 0.42f : 0.10f) : Heat(c.Level));
                ui.Hint(cell, c.Tooltip);
                var faded = showsChange && !c.Delta!.Likely;
                ui.Text(c.Text, cell.X + 6, y + 2, Theme.FontSmall + 1, faded ? Theme.TextDim : Theme.Text);
                if (c.Delta is { Text.Length: > 0 } d) DrawDelta(ui, d, cell.X + 40, y + 3, Theme.FontSmall);
            }
            y += 23;
        }
        // Key: color is never the only signal, the numbers are in the cells.
        y += 4;
        var kx = x;
        foreach (var (level, text) in new[] { (ScoreLevel.Weak, "weak"), (ScoreLevel.Strong, "strong"), (ScoreLevel.Outlier, "outlier") })
        {
            Raylib.DrawRectangleRec(new Rectangle(kx, y + 3, 14, 12), Heat(level));
            ui.Text(text, kx + 20, y, Theme.FontSmall, Theme.TextDim);
            kx += 34 + ui.Measure(text, Theme.FontSmall);
        }
        if (compare) ui.Text("Faded changes may be luck.", kx + 6, y, Theme.FontSmall, Theme.TextDim);
        return y + 20;
    }

    private static Color Heat(ScoreLevel level) => level switch
    {
        ScoreLevel.Outlier => Theme.WithAlpha(Theme.Warn, 0.38f),
        ScoreLevel.Strong => Theme.WithAlpha(Theme.Up, 0.26f),
        ScoreLevel.Weak => Theme.WithAlpha(Theme.Down, 0.30f),
        _ => Theme.WithAlpha(Theme.Button, 0.45f),
    };

    private static float DrawDots(Ui ui, ReportVm vm, List<ReportIntent> intents, float x, float y, float width)
    {
        var compare = vm.BaselineTitle is not null;
        var top = y;
        y = Section(ui, compare ? "Score before and after" : "Scores", x, y, compare ? "Each line is a species: hollow = baseline, filled = this run. Sorted by size of change." : "Sorted by score.");
        var picked = ui.Dropdown("dots", new Rectangle(x + width - 200, top + 2, 200, 24), vm.DotScenarios, vm.DotScenario, "Which scenario the chart shows.");
        if (picked != vm.DotScenario) intents.Add(new ReportIntent.SetDotScenario(picked));
        const float nameW = 150, deltaW = 90, rowH = 21;
        var plot = new Rectangle(x + nameW, y + 18, width - nameW - deltaW, vm.Dots.Count * rowH);
        float X(double v) => plot.X + (float)(v / vm.DotMax) * plot.Width;
        var step = vm.DotMax > 500 ? 100 : 50;
        for (var v = 0; v <= vm.DotMax; v += step)
        {
            Raylib.DrawLineEx(new Vector2(X(v), plot.Y), new Vector2(X(v), plot.Y + plot.Height), 1, v == 100 ? Theme.TextFaint : Theme.PanelHeader);
            var text = v == 100 ? "100 = benchmark" : v.ToString();
            if (v != 150 || step > 50) ui.Text(text, X(v) - (v == 100 ? 10 : ui.Measure(text, Theme.FontSmall - 1) / 2), y, Theme.FontSmall - 1, Theme.TextDim);
        }
        for (var i = 0; i < vm.Dots.Count; i++)
        {
            var d = vm.Dots[i];
            var cy = plot.Y + i * rowH + rowH / 2;
            var row = new Rectangle(x, cy - rowH / 2, width, rowH);
            if (ui.Hover(row)) { Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 10)); ui.Tooltip(d.Tooltip); }
            ui.Text(ui.Ellipsize(d.Name, Theme.FontSmall, nameW - 10), x, cy - 8, Theme.FontSmall, Theme.Text);
            var color = d.Delta is null ? Theme.Accent : Theme.WithAlpha(d.Delta.Change >= 0 ? Theme.Up : Theme.Down, d.Delta.Likely ? 1 : 0.5f);
            if (d.Before is { } b)
            {
                Raylib.DrawLineEx(new Vector2(X(b), cy), new Vector2(X(d.Value), cy), 2, color);
                Raylib.DrawCircleV(new Vector2(X(b), cy), 6, Theme.Panel);
                Raylib.DrawRing(new Vector2(X(b), cy), 3, 5, 0, 360, 24, Theme.TextDim);
            }
            Raylib.DrawCircleV(new Vector2(X(d.Value), cy), 7, Theme.Panel);
            Raylib.DrawCircleV(new Vector2(X(d.Value), cy), 5, color);
            if (d.Delta is not null) DrawDelta(ui, d.Delta, plot.X + plot.Width + 14, cy - 8, Theme.FontSmall);
        }
        return plot.Y + plot.Height + 4;
    }

    // ------------------------------------------------------------------ pacing, fusion, settings

    private static float DrawPacing(Ui ui, ReportVm vm, float x, float y, float width)
    {
        y = Section(ui, "Pacing", x, y, "How many fights end before the time limit, and how long they last. The green zone is the target.");
        ui.Text("Scenario", x, y, Theme.FontSmall, Theme.TextDim);
        ui.Text("Decided in time", x + 150, y, Theme.FontSmall, Theme.TextDim);
        ui.Text("Average length", x + 560, y, Theme.FontSmall, Theme.TextDim);
        y += 22;
        foreach (var p in vm.Pacing)
        {
            var row = new Rectangle(x, y - 3, width, 24);
            if (ui.Hover(row)) { Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 10)); ui.Tooltip(p.Tooltip, p.Scenario); }
            ui.Text(p.Scenario, x, y, Theme.FontSmall + 1, Theme.Text);
            DrawGauge(new Rectangle(x + 150, y + 5, 230, 8), p.Gauge);
            ui.Text(p.Decided, x + 396, y, Theme.FontSmall + 1, Theme.Text);
            if (p.DecidedDelta is not null) DrawDelta(ui, p.DecidedDelta, x + 446, y, Theme.FontSmall + 1);
            ui.Text(p.Length, x + 560, y, Theme.FontSmall + 1, Theme.Text);
            if (p.LengthDelta is not null) DrawDelta(ui, p.LengthDelta, x + 680, y, Theme.FontSmall + 1);
            y += 25;
        }
        return y;
    }

    private static float DrawFusion(Ui ui, ReportVm vm, float x, float y, float width)
    {
        y = Section(ui, "Fusion", x, y, "Random fusions made under this profile and scored like in the mixer.");
        if (vm.Fusion.Count == 0) { ui.Text("This run made no fusions.", x, y, Theme.FontSmall + 1, Theme.TextDim); return y + 22; }
        y = DrawFigures(ui, vm.Fusion, x, y, width, 82) + 14;
        const float gap = 24;
        var colW = (width - 2 * gap) / 3;
        var bottom = y;
        for (var i = 0; i < vm.FusionBars.Count; i++) bottom = MathF.Max(bottom, DrawBars(ui, vm.FusionBars[i], x + i * (colW + gap), y, colW));
        if (vm.BaselineTitle is not null)
        {
            Raylib.DrawRectangleRec(new Rectangle(x, bottom + 5, 14, 8), Theme.Up);
            ui.Text("this run", x + 20, bottom, Theme.FontSmall, Theme.TextDim);
            Raylib.DrawRectangleRec(new Rectangle(x + 90, bottom + 5, 14, 8), Theme.TextFaint);
            ui.Text("baseline", x + 110, bottom, Theme.FontSmall, Theme.TextDim);
            bottom += 20;
        }
        return bottom;
    }

    private static float DrawBars(Ui ui, BarGroupVm group, float x, float y, float width)
    {
        ui.Text(group.Title, x, y, Theme.FontNormal, Theme.Text);
        ui.Hint(new Rectangle(x, y, width, 22), group.Help, group.Title);
        y += 26;
        const float labelW = 118, textW = 100;
        var full = width - labelW - textW;
        foreach (var b in group.Bars)
        {
            var row = new Rectangle(x, y - 2, width, 24);
            if (ui.Hover(row)) { Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 10)); ui.Tooltip(b.Tooltip); }
            ui.Text(ui.Ellipsize(b.Label, Theme.FontSmall, labelW - 6), x, y + 2, Theme.FontSmall, Theme.Text);
            float W(double v) => MathF.Max(1, full * (float)Math.Clamp(v / group.Max, 0, 1));
            Raylib.DrawRectangleRec(new Rectangle(x + labelW, b.Before is null ? y + 5 : y + 1, W(b.Value), 9), Theme.Up);
            if (b.Before is { } before) Raylib.DrawRectangleRec(new Rectangle(x + labelW, y + 12, W(before), 6), Theme.TextFaint);
            var tx = x + labelW + full + 6;
            ui.Text(b.Text, tx, y + 2, Theme.FontSmall, Theme.Text);
            if (b.Delta is not null) DrawDelta(ui, b.Delta, tx + 32, y + 2, Theme.FontSmall);
            y += 26;
        }
        return y;
    }

    private static float DrawSettings(Ui ui, ReportVm vm, float x, float y)
    {
        var compare = vm.BaselineTitle is not null;
        y = Section(ui, compare ? "Settings that differ" : "Settings changed by this profile", x, y, compare ? "Values that differ between the two runs: the reason for every change above." : "Values that differ from the defaults.");
        if (vm.Settings.Count == 0) { ui.Text(compare ? "None: every difference above is luck or a change in the game itself." : "None: this run used the default values.", x, y, Theme.FontSmall + 1, Theme.TextDim); return y + 22; }
        foreach (var s in vm.Settings)
        {
            ui.Hint(new Rectangle(x, y - 2, 620, 22), s.Tooltip, s.Name);
            ui.Text(ui.Ellipsize(s.Name, Theme.FontSmall + 1, 320), x, y, Theme.FontSmall + 1, Theme.Text);
            ui.Text($"{s.Before} → {s.After}", x + 340, y, Theme.FontSmall + 1, Theme.Text);
            y += 22;
        }
        return y;
    }

    private static float Section(Ui ui, string title, float x, float y, string help)
    {
        ui.Text(title, x, y, Theme.FontLarge, Theme.Accent);
        ui.Hint(new Rectangle(x, y, ui.Measure(title, Theme.FontLarge), 28), help, title);
        return y + 34;
    }
}
