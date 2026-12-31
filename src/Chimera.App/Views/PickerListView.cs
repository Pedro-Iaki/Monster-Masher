using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

/// <summary>Scrollable two-section list: base library + saved chimeras. Returns the clicked entry.</summary>
public static class PickerListView
{
    public static PickerEntry? Draw(Ui ui, Rectangle r, string id, string title, IReadOnlyList<PickerEntry> library, IReadOnlyList<PickerEntry> chimeras)
    {
        ui.Panel(r, title);
        var area = new Rectangle(r.X + 1, r.Y + 31, r.Width - 2, r.Height - 32);
        const int rowH = 26;
        var rows = new List<(string? header, PickerEntry? entry)> { ("Base library", null) };
        rows.AddRange(library.Select(e => ((string?)null, (PickerEntry?)e)));
        rows.Add(($"My chimeras ({chimeras.Count})", null));
        rows.AddRange(chimeras.Select(e => ((string?)null, (PickerEntry?)e)));
        if (chimeras.Count == 0) rows.Add(("  (fuse monsters to create some)", null));

        var offset = ui.BeginScroll(id, area, rows.Count * rowH + 6);
        PickerEntry? clicked = null;
        for (var i = 0; i < rows.Count; i++)
        {
            var y = area.Y + 3 + i * rowH - offset;
            if (y + rowH < area.Y || y > area.Y + area.Height) continue;
            var (header, entry) = rows[i];
            if (header is not null)
            {
                ui.Text(header, area.X + 8, y + 5, Theme.FontSmall, header.StartsWith("  ") ? Theme.TextFaint : Theme.Accent);
                continue;
            }
            var row = new Rectangle(area.X + 4, y, area.Width - 14, rowH - 2);
            var hover = !entry!.Disabled && ui.Hover(row);
            if (entry.Selected) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.AccentDark);
            else if (hover) Raylib.DrawRectangleRounded(row, 0.2f, 4, Theme.ButtonHover);
            Raylib.DrawCircle((int)row.X + 12, (int)(row.Y + rowH / 2f - 1), 7, Theme.FromRgb(entry.Color));
            var textColor = entry.Disabled ? Theme.TextFaint : Theme.Text;
            ui.Text(ui.Ellipsize(entry.Name, Theme.FontSmall + 1, row.Width - 70), row.X + 26, row.Y + 4, Theme.FontSmall + 1, textColor);
            ui.Text(entry.Tag, row.X + row.Width - ui.Measure(entry.Tag, Theme.FontSmall) - 6, row.Y + 5, Theme.FontSmall, Theme.TextFaint);
            ui.Hint(row, entry.Tooltip, entry.Name);
            if (hover && ui.MousePressed) clicked = entry;
        }
        ui.EndScroll();
        return clicked;
    }
}
