using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.Balance.Tuning;
using Chimera.Core.Tuning;
using Raylib_cs;

namespace Chimera.App.Views;

/// <summary>What an editor reports: a new value to store, and the text to show while a drag is still going.</summary>
public readonly record struct Edit(TuneValue? Commit, string? Preview = null);

/// <summary>
/// The editor of each kind of value (FR-71, D-053). A new kind needs one method here and one line in
/// <see cref="Registry"/>; the [Tune] attribute only names the kind.
/// </summary>
public static class ValueEditors
{
    public delegate Edit Editor(Ui ui, Rectangle r, ValueVm v, bool enabled);

    private static readonly Dictionary<TuneEditor, Editor> Registry = new()
    {
        [TuneEditor.Slider] = Slider,
        [TuneEditor.Percent] = Slider,
        [TuneEditor.Multiplier] = Slider, // same control on a balanced scale, see Position
        [TuneEditor.Angle] = Angle,
        [TuneEditor.Toggle] = Toggle,
        [TuneEditor.Choice] = Choice,
    };

    public static Edit Draw(Ui ui, Rectangle r, ValueVm v, bool enabled) => Registry[v.Param.Editor](ui, r, v, enabled);

    private static Edit Slider(Ui ui, Rectangle r, ValueVm v, bool enabled)
    {
        var p = v.Param;
        var scale = new Scale([p]);
        var track = ui.Track("t:" + p.Path, r, [scale.Position(v.Value.Number)], [scale.Position(p.Default.Number)], enabled);
        if (track.Dragging) return new Edit(null, p.Format(p.Snap(scale.Value(track.Positions[0]))));
        if (track.Released) return new Edit(p.Snap(scale.Value(track.Positions[0])));
        var nudge = enabled ? ui.Nudge(r) : 0;
        return nudge == 0 ? default : new Edit(p.Snap(v.Value.Number + nudge * p.Step));
    }

    private static Edit Angle(Ui ui, Rectangle r, ValueVm v, bool enabled)
    {
        const float dial = 30;
        var edit = Slider(ui, new Rectangle(r.X + dial, r.Y, r.Width - dial, r.Height), v, enabled);
        var shown = edit.Preview is { } text && v.Param.TryRead(text, out var live, out _) ? live.Number : v.Value.Number;
        ui.Wedge(new Rectangle(r.X, r.Y, dial - 4, r.Height), (float)(shown * v.Param.DisplayScale), Theme.Accent);
        return edit;
    }

    private static Edit Toggle(Ui ui, Rectangle r, ValueVm v, bool enabled)
    {
        var on = v.Value.Flag == true;
        var now = ui.Toggle(new Rectangle(r.X + 4, r.Y, 100, r.Height), on ? "On" : "Off", on, ValueText.Tooltip(v), enabled);
        return now == on ? default : new Edit(TuneValue.Of(now));
    }

    private static Edit Choice(Ui ui, Rectangle r, ValueVm v, bool enabled)
    {
        var p = v.Param;
        var names = p.Options.Select(TuneParameter.Humanize).ToList();
        var selected = Math.Max(0, p.Options.ToList().IndexOf(v.Value.Option ?? ""));
        var area = new Rectangle(r.X + 4, r.Y, Math.Min(r.Width - 8, p.Options.Count <= 3 ? 300 : 220), r.Height);
        var picked = p.Options.Count <= 3
            ? ui.Segments(area, names, selected, ValueText.Tooltip(v), enabled)
            : ui.Dropdown("c:" + p.Path, area, names, selected, ValueText.Tooltip(v), enabled);
        return picked == selected ? default : new Edit(TuneValue.Of(p.Options[picked]));
    }

    /// <summary>Limits as one band. Returns the part that changed.</summary>
    public static (int part, Edit edit) Band(Ui ui, Rectangle r, IReadOnlyList<ValueVm> parts, bool enabled)
    {
        var scale = new Scale(parts.Select(v => v.Param).ToList());
        var marks = parts.Select(v => scale.Position(v.Param.Default.Number)).ToList();
        var track = ui.Track("t:" + parts[0].Param.Band, r, parts.Select(v => scale.Position(v.Value.Number)).ToArray(), marks, enabled);
        if (!track.Dragging && !track.Released) return (-1, default);
        var p = parts[track.Handle].Param;
        var value = p.Snap(scale.Value(track.Positions[track.Handle]));
        // Snapping must not push a handle past its neighbor.
        if (track.Handle > 0) value = Math.Max(value, parts[track.Handle - 1].Value.Number);
        if (track.Handle + 1 < parts.Count) value = Math.Min(value, parts[track.Handle + 1].Value.Number);
        return (track.Handle, track.Released ? new Edit(value) : new Edit(null, p.Format(value)));
    }

    /// <summary>Maps values to track positions 0..1. Multipliers are balanced: x0.5 and x2 are equally far from x1.</summary>
    private readonly struct Scale
    {
        private readonly double _low, _high;
        private readonly bool _balanced;

        public Scale(IReadOnlyList<TuneParameter> parts)
        {
            _balanced = parts[0].Editor == TuneEditor.Multiplier;
            _low = Bend(parts.Min(p => p.NormalMin));
            _high = Bend(parts.Max(p => p.NormalMax));
        }

        private double Bend(double v) => _balanced ? v / (1 + v) : v;
        public float Position(double value) => (float)((Bend(value) - _low) / (_high - _low));

        public double Value(float position)
        {
            var b = _low + position * (_high - _low);
            return _balanced ? b / (1 - b) : b;
        }
    }
}
