using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.Balance.Tuning;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class ProfilesView : IView<ProfilesVm, ProfilesIntent>
{
    private const float BatchH = 74;
    private const float ProblemH = 26;

    public void Draw(ProfilesVm vm, Ui ui, List<ProfilesIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        TopBar.Draw(ui, "Balance profiles", () => intents.Add(new ProfilesIntent.Back()));
        var active = $"Active: {vm.ActiveName}";
        ui.Text(active, w - ui.Measure(active, Theme.FontNormal) - 16, 16, Theme.FontNormal, Theme.Good);
        ui.Hint(new Rectangle(w - 330, 8, 320, 36), "The mixer and the arena use this profile.");

        const float top = 62;
        var bodyH = h - top - BatchH - 42;
        DrawProfileList(ui, vm, intents, new Rectangle(12, top, 210, bodyH));
        DrawEditor(ui, vm, intents, new Rectangle(230, top, w - 242, bodyH));
        DrawBatch(ui, vm.Batch, vm.Name, intents, new Rectangle(12, top + bodyH + 8, w - 24, BatchH));
        ui.Text(ui.Ellipsize(vm.Status, Theme.FontSmall + 1, w - 24), 12, h - 28, Theme.FontSmall + 1, Theme.Warn);

        if (vm.Clipboard is not null) ui.Copy(vm.Clipboard);
        if (ui.UndoPressed && vm.CanUndo) intents.Add(new ProfilesIntent.Undo());
        if (vm.ConfirmDelete is not null && ui.Dialog("Delete profile", vm.ConfirmDelete, "Delete") is { } yes) intents.Add(new ProfilesIntent.AnswerDelete(yes));
    }

    // ------------------------------------------------------------------ profiles

    private static void DrawProfileList(Ui ui, ProfilesVm vm, List<ProfilesIntent> intents, Rectangle r)
    {
        const float buttonsH = 124;
        ui.Panel(r, "Profiles");
        var area = new Rectangle(r.X + 1, r.Y + 32, r.Width - 2, r.Height - 32 - buttonsH);
        const int rowH = 30;
        var off = ui.BeginScroll("profiles", area, vm.Profiles.Count * rowH + 4);
        for (var i = 0; i < vm.Profiles.Count; i++)
        {
            var p = vm.Profiles[i];
            var row = new Rectangle(area.X + 4, area.Y + 2 + i * rowH - off, area.Width - 12, rowH - 2);
            if (p.Selected) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.AccentDark);
            else if (ui.Hover(row)) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.ButtonHover);
            if (ui.Clicked(row)) intents.Add(new ProfilesIntent.Select(p.Name));
            ui.Hint(row, (p.IsDefault ? "The shipped values. Read-only: duplicate it to make changes." : $"{p.Changes} changed value{(p.Changes == 1 ? "" : "s")}.")
                + (p.Active ? "\nActive: the mixer and the arena use it." : "") + (p.Broken ? "\nHas problems: it cannot be activated or run until they are fixed." : ""), p.Name);
            if (p.Active) Raylib.DrawCircle((int)row.X + 10, (int)row.Y + 14, 5, Theme.Good);
            var tag = p.Broken ? "!" : p.IsDefault ? "" : p.Changes.ToString();
            ui.Text(ui.Ellipsize(p.Name, Theme.FontSmall + 1, row.Width - 56), row.X + 22, row.Y + 5, Theme.FontSmall + 1, Theme.Text);
            ui.Text(tag, row.X + row.Width - ui.Measure(tag, Theme.FontSmall) - 8, row.Y + 6, Theme.FontSmall, p.Broken ? Theme.Bad : Theme.TextDim);
        }
        ui.EndScroll();

        var y = r.Y + r.Height - buttonsH + 6;
        var broken = vm.Problems.Any(p => p.Blocking);
        if (ui.Button(new Rectangle(r.X + 8, y, r.Width - 16, 34), vm.IsActive ? "Active" : "Make active",
                vm.IsActive ? "This profile is already active.\nEdits apply at once; a running fight picks them up when it restarts."
                : broken ? "Fix the problems listed above the values first." : "Use this profile in the mixer and the arena.", !vm.IsActive && !broken, primary: true))
            intents.Add(new ProfilesIntent.Activate());
        var half = (r.Width - 22) / 2;
        if (ui.Button(new Rectangle(r.X + 8, y + 40, half, 30), "New", "Create a profile that starts from the default values.")) intents.Add(new ProfilesIntent.New());
        if (ui.Button(new Rectangle(r.X + 14 + half, y + 40, half, 30), "Duplicate", $"Create a copy of '{vm.Name}' to change.")) intents.Add(new ProfilesIntent.Duplicate());
        if (ui.Button(new Rectangle(r.X + 8, y + 76, half, 30), "Copy", vm.Changes == 0 ? "This profile changes nothing yet."
                : "Copy the changes as text: file, line, old and new value. Use it to make tested values the new defaults.", vm.Changes > 0))
            intents.Add(new ProfilesIntent.CopyChanges());
        if (ui.Button(new Rectangle(r.X + 14 + half, y + 76, half, 30), "Delete", vm.ReadOnly ? "The Default profile cannot be deleted." : $"Delete '{vm.Name}'. Asks first.", !vm.ReadOnly))
            intents.Add(new ProfilesIntent.Delete());
    }

    // ------------------------------------------------------------------ values

    private static void DrawEditor(Ui ui, ProfilesVm vm, List<ProfilesIntent> intents, Rectangle r)
    {
        ui.Panel(r);
        var x = r.X + 10;
        var y = r.Y + 8;
        if (vm.ReadOnly)
        {
            ui.Text(vm.Name, x, y + 3, Theme.FontLarge, Theme.Text);
            ui.Text("Read-only: duplicate it to make changes.", x + ui.Measure(vm.Name, Theme.FontLarge) + 16, y + 9, Theme.FontSmall, Theme.TextDim);
        }
        else
        {
            var name = ui.TextField("profile-name", new Rectangle(x, y, 220, 28), vm.Name, "Name of this profile. Click to rename it.", out var done);
            if (done && name != vm.Name) intents.Add(new ProfilesIntent.Rename(name));
            var notes = ui.TextField("profile-desc", new Rectangle(x + 228, y, r.Width - 356, 28), vm.Description, "Notes: what is this profile testing?", out done, "What is this profile testing?");
            if (done && notes != vm.Description) intents.Add(new ProfilesIntent.Describe(notes));
            if (ui.Button(new Rectangle(r.X + r.Width - 110, y, 100, 28), "Undo", vm.CanUndo ? "Ctrl+Z: take back the last value change." : "No value changes to take back.", vm.CanUndo))
                intents.Add(new ProfilesIntent.Undo());
        }
        y += 36;

        var find = ui.TextField("profile-filter", new Rectangle(x, y, 220, 26), vm.Filter, "Search every category by name, description or file path. Enter to search.", out var searched, "Find a value...");
        if (searched && find != vm.Filter) intents.Add(new ProfilesIntent.Filter(find));
        if (vm.Filter.Length > 0 && ui.Button(new Rectangle(x + 224, y, 26, 26), "x", "Clear the search.")) intents.Add(new ProfilesIntent.Filter(""));
        if (ui.Toggle(new Rectangle(x + 262, y, 110, 26), "Changed", vm.OnlyChanged, "Show only the values this profile changes, from every category.") != vm.OnlyChanged) intents.Add(new ProfilesIntent.ToggleOnlyChanged());
        if (ui.Toggle(new Rectangle(x + 380, y, 110, 26), "Advanced", vm.ShowAdvanced, "Also show technical limits that rarely need tuning.") != vm.ShowAdvanced) intents.Add(new ProfilesIntent.ToggleAdvanced());
        var source = ui.Dropdown("source", new Rectangle(x + 500, y, 150, 26), vm.Sources, vm.Source,
            "Show only values defined in:\nbalance.json: global numbers\nContent files: genomes, species and scenarios\nCode: numbers beside the rule that uses them");
        if (source != vm.Source) intents.Add(new ProfilesIntent.SetSource(source));
        y += 34;

        foreach (var p in vm.Problems)
        {
            var row = new Rectangle(r.X + 8, y, r.Width - 16, ProblemH - 2);
            Raylib.DrawRectangleRec(row, Theme.WithAlpha(p.Blocking ? Theme.Bad : Theme.Warn, 0.16f));
            ui.Text(ui.Ellipsize(p.Text, Theme.FontSmall, row.Width - 110), row.X + 8, row.Y + 4, Theme.FontSmall, Theme.Text);
            ui.Hint(row, p.Text + (p.Blocking ? "\nThe profile cannot be activated or run until this is fixed." : ""));
            var button = new Rectangle(row.X + row.Width - 84, row.Y + 2, 80, 20);
            if (p.CanJump) { if (ui.Button(button, "Show", "Go to this value.")) intents.Add(new ProfilesIntent.JumpTo(p.Path!)); }
            else if (p.Path is not null && !vm.ReadOnly && ui.Button(button, "Remove", "Remove this value from the profile. It has no effect.")) intents.Add(new ProfilesIntent.Reset([p.Path]));
            y += ProblemH;
        }

        var bottom = r.Y + r.Height - 1;
        var column = new Rectangle(r.X + 1, y, 146, bottom - y);
        var category = DrawGroups(ui, "categories", vm.Categories, column, "changes in this category");
        if (category >= 0) intents.Add(new ProfilesIntent.SetCategory(category));
        x = column.X + column.Width;
        if (vm.Items.Count > 0)
        {
            var item = DrawGroups(ui, "items", vm.Items, new Rectangle(x, y, 158, bottom - y), "changes");
            if (item >= 0) intents.Add(new ProfilesIntent.SetItem(item));
            x += 158;
        }
        DrawValues(ui, vm, intents, new Rectangle(x, y, r.X + r.Width - 1 - x, bottom - y));
    }

    private static int DrawGroups(Ui ui, string id, IReadOnlyList<GroupRowVm> groups, Rectangle area, string countMeaning)
    {
        const int rowH = 26;
        var clicked = -1;
        var off = ui.BeginScroll(id, area, groups.Count * rowH + 6);
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var row = new Rectangle(area.X + 6, area.Y + 2 + i * rowH - off, area.Width - 14, rowH - 2);
            if (row.Y + rowH < area.Y || row.Y > area.Y + area.Height) continue;
            if (g.Selected) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.AccentDark);
            else if (ui.Hover(row)) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.ButtonHover);
            ui.Text(ui.Ellipsize(g.Name, Theme.FontSmall + 1, row.Width - 34), row.X + 8, row.Y + 3, Theme.FontSmall + 1, Theme.Text);
            if (g.Changes > 0) ui.Text(g.Changes.ToString(), row.X + row.Width - ui.Measure(g.Changes.ToString(), Theme.FontSmall) - 6, row.Y + 4, Theme.FontSmall, Theme.Warn);
            ui.Hint(row, g.Changes > 0 ? $"{g.Name}: {g.Changes} {countMeaning}" : g.Name);
            if (ui.Clicked(row)) clicked = g.Index;
        }
        ui.EndScroll();
        return clicked;
    }

    private static float HeightOf(EditorLine line) => line switch { HeaderLine => 32, TableHeadLine head => head.RowNames ? 30 : 50, _ => 28 };

    private static void DrawValues(Ui ui, ProfilesVm vm, List<ProfilesIntent> intents, Rectangle area)
    {
        if (vm.Lines.Count == 0) { ui.TextCentered(vm.EmptyText, area, Theme.FontNormal, Theme.TextDim); return; }
        if (vm.JumpTo is not null)
        {
            var before = vm.Lines.TakeWhile(l => !Contains(l, vm.JumpTo)).Sum(HeightOf);
            ui.ScrollTo("values", before, area.Height);
        }
        var y = area.Y + 4 - ui.BeginScroll("values", area, vm.Lines.Sum(HeightOf) + 12);
        foreach (var line in vm.Lines)
        {
            var row = new Rectangle(area.X + 6, y, area.Width - 18, HeightOf(line) - 2);
            y += HeightOf(line);
            if (row.Y + row.Height < area.Y || row.Y > area.Y + area.Height) continue;
            switch (line)
            {
                case HeaderLine head: ui.Text(head.Text, row.X + 4, row.Y + 8, Theme.FontNormal, Theme.Accent); break;
                case TableHeadLine head: DrawTableHead(ui, head, row); break;
                case ValueLine value: DrawValue(ui, value.Value, row, !vm.ReadOnly, intents); break;
                case BandLine band: DrawBand(ui, band, row, !vm.ReadOnly, intents); break;
                case TableRowLine cells: DrawTableRow(ui, cells, row, !vm.ReadOnly, intents); break;
            }
        }
        ui.EndScroll();
    }

    private static bool Contains(EditorLine line, string path) => line switch
    {
        ValueLine v => v.Value.Param.Path == path,
        BandLine b => b.Parts.Any(p => p.Param.Path == path),
        TableRowLine t => t.Cells.Any(c => c.Param.Path == path),
        _ => false,
    };

    // Columns shared by value and band rows, measured from the right edge.
    private const float ResetW = 26, DeltaW = 78, FieldW = 92, BandFieldW = 66;
    private static float NameW(Rectangle row) => Math.Clamp(row.Width * 0.3f, 150, 250);

    private static void DrawValue(Ui ui, ValueVm v, Rectangle row, bool enabled, List<ProfilesIntent> intents)
    {
        Background(ui, row, [v], () => ValueText.Tooltip(v), v.Param.FullName);
        ui.Text(ui.Ellipsize(v.Param.Name, Theme.FontSmall + 1, NameW(row) - 10), row.X + 8, row.Y + 5, Theme.FontSmall + 1, Theme.Text);
        var right = row.X + row.Width - ResetW - DeltaW;
        var fieldW = v.Param.IsNumeric ? FieldW + 6 : 0;
        var x = row.X + NameW(row);
        var edit = ValueEditors.Draw(ui, new Rectangle(x, row.Y + 1, right - fieldW - x - 4, 24), v, enabled);
        if (edit.Commit is { } value && !value.Same(v.Value)) intents.Add(new ProfilesIntent.SetValue(v.Param.Path, value));
        if (v.Param.IsNumeric) Field(ui, v, new Rectangle(right - fieldW, row.Y + 1, FieldW, 24), edit.Preview, enabled, intents);
        DeltaAndReset(ui, [v], row, enabled, intents);
    }

    private static void DrawBand(Ui ui, BandLine band, Rectangle row, bool enabled, List<ProfilesIntent> intents)
    {
        Background(ui, row, band.Parts, () => string.Join("\n\n", band.Parts.Select(p => $"{p.Param.Name}: {ValueText.Tooltip(p)}")), band.Name);
        ui.Text(ui.Ellipsize(band.Name, Theme.FontSmall + 1, NameW(row) - 10), row.X + 8, row.Y + 5, Theme.FontSmall + 1, Theme.Text);
        var fieldsW = band.Parts.Count * (BandFieldW + 4);
        var right = row.X + row.Width - ResetW - DeltaW;
        var x = row.X + NameW(row);
        var (part, edit) = ValueEditors.Band(ui, new Rectangle(x, row.Y + 1, right - fieldsW - x - 6, 24), band.Parts, enabled);
        if (edit.Commit is { } value && !value.Same(band.Parts[part].Value)) intents.Add(new ProfilesIntent.SetValue(band.Parts[part].Param.Path, value));
        for (var i = 0; i < band.Parts.Count; i++)
            Field(ui, band.Parts[i], new Rectangle(right - fieldsW + i * (BandFieldW + 4), row.Y + 1, BandFieldW, 24), i == part ? edit.Preview : null, enabled, intents);
        DeltaAndReset(ui, band.Parts, row, enabled, intents);
    }

    private static void DrawTableHead(Ui ui, TableHeadLine head, Rectangle row)
    {
        ui.Text(head.Name, row.X + 8, row.Y + 7, Theme.FontSmall + 1, Theme.Accent);
        ui.Hint(row, head.Help, head.Name);
        for (var i = 0; i < head.Columns.Count; i++)
        {
            var cell = Cell(row, i, head.Columns.Count, head.RowNames);
            var text = ui.Ellipsize(head.Columns[i], Theme.FontSmall, cell.Width - 6);
            // A table of one row has no row names; its heads start below the table's own name.
            ui.Text(text, cell.X, row.Y + (head.RowNames ? 8 : 28), Theme.FontSmall, Theme.TextDim);
        }
    }

    private static Rectangle Cell(Rectangle row, int i, int count, bool rowNames)
    {
        var nameW = rowNames ? NameW(row) : 8;
        var w = Math.Min(170, (row.Width - nameW - ResetW) / count);
        return new Rectangle(row.X + nameW + i * w, row.Y, w, row.Height);
    }

    private static void DrawTableRow(Ui ui, TableRowLine line, Rectangle row, bool enabled, List<ProfilesIntent> intents)
    {
        if (line.Cells.Any(c => c.Changed)) Raylib.DrawRectangleRec(row, Theme.WithAlpha(Theme.Warn, 0.08f));
        ui.Text(line.Name, row.X + 8, row.Y + 5, Theme.FontSmall + 1, Theme.Text);
        for (var i = 0; i < line.Cells.Count; i++)
        {
            var v = line.Cells[i];
            var cell = Cell(row, i, line.Cells.Count, line.Name.Length > 0);
            var w = cell.Width;
            var r = new Rectangle(cell.X, row.Y + 1, Math.Min(w - 6, FieldW), 24);
            Field(ui, v, r, null, enabled, intents);
            if (enabled && ui.Nudge(r) is not 0 and var n) intents.Add(new ProfilesIntent.SetValue(v.Param.Path, v.Param.Snap(v.Value.Number + n * v.Param.Step)));
            if (v.Changed && w > FieldW + 40) ui.Text(v.Delta, r.X + r.Width + 6, row.Y + 6, Theme.FontSmall, Theme.Warn);
        }
        Reset(ui, line.Cells, row, enabled, intents);
    }

    private static void Background(Ui ui, Rectangle row, IReadOnlyList<ValueVm> values, Func<string> tooltip, string title)
    {
        if (values.Any(v => v.Changed)) Raylib.DrawRectangleRec(row, Theme.WithAlpha(Theme.Warn, 0.08f));
        if (!ui.Hover(row)) return;
        Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 10));
        ui.Tooltip(tooltip(), title);
    }

    private static void Field(Ui ui, ValueVm v, Rectangle r, string? preview, bool enabled, List<ProfilesIntent> intents)
    {
        var color = v.Check switch { TuneCheck.Refused => Theme.Bad, TuneCheck.Unusual => Theme.Warn, _ => (Color?)null };
        var text = ui.TextField("v:" + v.Param.Path, r, preview ?? v.Text, "", out var done, enabled: enabled, color: color);
        if (ui.Hover(r)) ui.Tooltip(ValueText.Tooltip(v) + (enabled ? "\nClick to type a value; arrow keys change it one step, with Shift ten." : ""), v.Param.FullName);
        if (done && text != v.Text) intents.Add(new ProfilesIntent.TypeValue(v.Param.Path, text));
    }

    private static void DeltaAndReset(Ui ui, IReadOnlyList<ValueVm> values, Rectangle row, bool enabled, List<ProfilesIntent> intents)
    {
        var changed = values.Where(v => v.Changed).ToList();
        if (changed.Count == 0) return;
        var delta = values.Count == 1 ? changed[0].Delta : "changed";
        ui.Text(ui.Ellipsize(delta, Theme.FontSmall, DeltaW - 4), row.X + row.Width - ResetW - DeltaW + 2, row.Y + 6, Theme.FontSmall, Theme.Warn);
        Reset(ui, values, row, enabled, intents);
    }

    private static void Reset(Ui ui, IReadOnlyList<ValueVm> values, Rectangle row, bool enabled, List<ProfilesIntent> intents)
    {
        var changed = values.Where(v => v.Changed).ToList();
        if (changed.Count == 0 || !enabled) return;
        if (ui.Button(new Rectangle(row.X + row.Width - ResetW + 2, row.Y + 2, 22, 22), "x",
                "Reset to the default: " + string.Join(", ", changed.Select(v => (values.Count > 1 ? v.Param.Name + " " : "") + v.Param.Format(v.Param.Default)))))
            intents.Add(new ProfilesIntent.Reset(changed.Select(v => v.Param.Path).ToList()));
    }

    // ------------------------------------------------------------------ batch

    private static void DrawBatch(Ui ui, BatchVm b, string profile, List<ProfilesIntent> intents, Rectangle r)
    {
        ui.Panel(r);
        var x = r.X + 12;
        var y = r.Y + 12;
        const string what = "A batch fights every species in every scenario, then makes random fusions, all under the selected profile.";
        ui.Text("Test this", x, y + 4, Theme.FontNormal, Theme.Text);
        ui.Text("profile", x, y + 24, Theme.FontNormal, Theme.Text);
        ui.Hint(new Rectangle(x, y, 90, 50), what);
        x += 100;
        var runs = ui.Stepper(new Rectangle(x, y, 150, 44), "Fights per scenario", b.RunsPerFight, 1, 10,
            "How often each species fights in each scenario. More fights = smaller changes can be told apart from luck.");
        if (runs != b.RunsPerFight) intents.Add(new ProfilesIntent.SetRuns(runs));
        x += 166;
        var fusions = ui.Stepper(new Rectangle(x, y, 150, 44), "Fusions", b.Fusions, 0, 200, "Random fusions to make and score. 0 = test only the base species. This takes most of the time.", step: 5);
        if (fusions != b.Fusions) intents.Add(new ProfilesIntent.SetFusions(fusions));
        x += 166;
        ui.Text($"Seed {b.Seed}", x, y, Theme.FontSmall, Theme.TextDim);
        if (ui.Button(new Rectangle(x, y + 18, 84, 26), "Reroll", "Pick another seed. Runs with the same seed meet the same opponents, so compare runs that share one.")) intents.Add(new ProfilesIntent.RerollSeed());
        x += 104;
        if (ui.Toggle(new Rectangle(x, y + 18, 200, 26), "Compare with Default", b.WithBaseline,
                "Also run the Default profile with the same settings, unless such a run exists. The report then shows what your changes did.") != b.WithBaseline)
            intents.Add(new ProfilesIntent.ToggleBaseline());

        var right = r.X + r.Width - 12;
        if (ui.Button(new Rectangle(right - 160, y + 5, 160, 40), "Reports",
                b.StoredRuns == 0 ? $"'{profile}' has no runs yet. Opens the newest report of any profile." : $"Open the newest of {b.StoredRuns} stored run(s) of '{profile}'.", primary: b.HasNewReport))
            intents.Add(new ProfilesIntent.OpenReport());
        x += 216;
        var run = new Rectangle(x, y + 5, Math.Max(120, right - 172 - x), 40);
        if (b.Running)
        {
            ui.ProgressBar(new Rectangle(run.X, run.Y, run.Width - 80, run.Height), b.Progress, b.ProgressText);
            if (ui.Button(new Rectangle(run.X + run.Width - 74, run.Y, 74, 38), "Cancel", "Stop this batch. Nothing of it is stored.")) intents.Add(new ProfilesIntent.CancelBatch());
        }
        else if (ui.Button(run, "Run batch", b.CannotRun ?? what, b.CannotRun is null, primary: !b.HasNewReport)) intents.Add(new ProfilesIntent.RunBatch());
    }
}
