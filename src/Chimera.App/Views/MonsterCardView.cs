using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

/// <summary>Draws a monster card into a rectangle. Returns the uid of a clicked genome line (or 0).</summary>
public static class MonsterCardView
{
    public static int Draw(Ui ui, Rectangle r, MonsterCardVm vm, string scrollId, bool clickableGenomes = false)
    {
        ui.Panel(r);
        var x = r.X + Theme.Pad;
        var y = r.Y + Theme.Pad;
        Raylib.DrawCircle((int)(x + 14), (int)(y + 14), 14, Theme.FromRgb(vm.Color));
        ui.Text(ui.Ellipsize(vm.Name, Theme.FontLarge, r.Width - 60), x + 36, y + 2, Theme.FontLarge, Theme.Text);
        y += 34;
        foreach (var line in ui.Wrap(vm.Subtitle, Theme.FontSmall, r.Width - 2 * Theme.Pad))
        {
            ui.Text(line, x, y, Theme.FontSmall, Theme.TextDim);
            y += 18;
        }
        y += 4;
        // Stats grid
        var colW = (r.Width - 2 * Theme.Pad) / 4;
        for (var i = 0; i < vm.Stats.Count; i++)
        {
            var cx = x + (i % 4) * colW;
            var cy = y + (i / 4) * 20;
            ui.Text(vm.Stats[i].Label, cx, cy, Theme.FontSmall, Theme.TextFaint);
            ui.Hint(new Rectangle(cx, cy, colW, 20), vm.Stats[i].Help, vm.Stats[i].Label);
            ui.Text(vm.Stats[i].Value, cx + ui.Measure(vm.Stats[i].Label, Theme.FontSmall) + 6, cy, Theme.FontSmall, Theme.Text);
        }
        y += ((vm.Stats.Count + 3) / 4) * 20 + 8;

        var area = new Rectangle(r.X + 1, y, r.Width - 2, r.Y + r.Height - y - 2);
        const int lineH = 22;
        var offset = ui.BeginScroll(scrollId, area, vm.Lines.Count * lineH + 8);
        var clicked = 0;
        for (var i = 0; i < vm.Lines.Count; i++)
        {
            var line = vm.Lines[i];
            var ly = area.Y + 4 + i * lineH - offset;
            if (ly + lineH < area.Y || ly > area.Y + area.Height) continue;
            var lx = x + line.Indent * 18;
            var row = new Rectangle(area.X, ly, area.Width - 8, lineH);
            var color = line.Kind switch
            {
                LineKind.Section => Theme.Accent,
                LineKind.TraitHeader => Theme.Warn,
                LineKind.Info => Theme.TextDim,
                _ => line.Free ? Theme.Good : line.Drawback ? Theme.Bad : Theme.Text,
            };
            if (line.Mark != ControlMark.None)
            {
                var markColor = line.Mark == ControlMark.Include ? Theme.Include : Theme.Exclude;
                Raylib.DrawRectangleRec(row, Theme.WithAlpha(markColor, 0.18f));
                ui.Text(line.Mark == ControlMark.Include ? "+" : "x", area.X + 4, ly + 2, Theme.FontNormal, markColor);
            }
            var hover = ui.Hover(row);
            if (hover && line.Tooltip is not null) ui.Tooltip(line.Tooltip);
            if (clickableGenomes && line.Kind == LineKind.Genome && !line.Free)
            {
                if (hover) Raylib.DrawRectangleRec(row, new Color(255, 255, 255, 18));
                if (hover && ui.MousePressed) clicked = line.Uid;
            }
            var size = line.Kind == LineKind.Section ? Theme.FontNormal : Theme.FontSmall + 1;
            ui.Text(ui.Ellipsize(line.Text, size, area.Width - (lx - area.X) - 12), lx, ly + 2, size, color);
        }
        ui.EndScroll();
        return clicked;
    }
}
