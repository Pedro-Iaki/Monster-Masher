using System.Numerics;
using Raylib_cs;

namespace Chimera.App.Framework;

/// <summary>
/// Minimal immediate-mode widget kit over raylib (decision D-004). Widgets draw and return results;
/// views turn results into intents. Hit tests respect the active clip (scroll areas).
/// </summary>
public sealed class Ui : IDisposable
{
    private readonly Stack<Rectangle> _clips = new();
    private readonly Dictionary<string, float> _scroll = [];
    private string? _activeDrag;
    private string? _releasedDrag;
    private int _dragHandle;
    private float _dragOffset;
    private float _dragValue;
    private (string? title, string text)? _tooltip;
    private double _tooltipSince = -1;
    private string? _focusId;
    private string _buffer = "";
    private bool _replaceBuffer;
    private (string id, string text)? _leftField;
    private bool _ownsFont;
    private bool _overlayOpen;
    private bool _overlayRequested;
    private bool _drawingOverlay;
    private bool _overlayCancelled;
    private Menu? _menu;
    private (string id, int index)? _menuResult;

    private sealed record Menu(string Id, Rectangle Anchor, IReadOnlyList<string> Options, int Selected);

    /// <summary>Glyphs beyond ASCII: Latin letters and signs (° × ± é) plus the symbols used in labels.</summary>
    private static readonly int[] Glyphs = [.. Enumerable.Range(32, 95), .. Enumerable.Range(160, 96), .. "–—…•→←↑↓−≤≥Δ".Select(c => (int)c)];

    /// <summary>Seconds of hovering before a tooltip appears. Moving on to a neighbor shows its tooltip at once.</summary>
    private const double TooltipDelay = 0.35;

    public Font Font { get; private set; }
    public Vector2 Mouse { get; private set; }
    public bool MousePressed { get; private set; }
    public bool MouseDown { get; private set; }
    public float Wheel { get; private set; }
    public int Width => Raylib.GetScreenWidth();
    public int Height => Raylib.GetScreenHeight();

    /// <summary>Replaces the real mouse while set, so the screenshot tour can hover, click and drag without a human.</summary>
    public (Vector2 position, bool down)? ScriptedMouse { get; set; }

    public void LoadFont()
    {
        string[] candidates =
        [
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/TTF/DejaVuSans.ttf",
            "C:/Windows/Fonts/segoeui.ttf",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        var path = candidates.FirstOrDefault(File.Exists);
        if (path is null) { Font = Raylib.GetFontDefault(); return; }
        Font = Raylib.LoadFontEx(path, 48, Glyphs, Glyphs.Length);
        Raylib.SetTextureFilter(Font.Texture, TextureFilter.Bilinear);
        _ownsFont = true;
    }

    public void BeginFrame()
    {
        var wasDown = MouseDown;
        Mouse = ScriptedMouse?.position ?? Raylib.GetMousePosition();
        MouseDown = ScriptedMouse?.down ?? Raylib.IsMouseButtonDown(MouseButton.Left);
        MousePressed = ScriptedMouse is null ? Raylib.IsMouseButtonPressed(MouseButton.Left) : MouseDown && !wasDown;
        Wheel = Raylib.GetMouseWheelMove();
        _releasedDrag = MouseDown ? null : _activeDrag;
        if (!MouseDown) _activeDrag = null;
        _tooltip = null;
        _overlayOpen = _overlayRequested || _menu is not null;
        _overlayRequested = false;
        _overlayCancelled = false;
        EscapeConsumed = false;
        if (_overlayOpen)
        {
            _focusId = null;
            if (Raylib.IsKeyPressed(KeyboardKey.Escape)) _overlayCancelled = EscapeConsumed = true;
            return;
        }
        if (_focusId is not null && Raylib.IsKeyPressed(KeyboardKey.Escape))
        {
            _focusId = null; // cancel editing; Esc must not also navigate back
            EscapeConsumed = true;
        }
    }

    /// <summary>True while a text field has keyboard focus (views should ignore hotkeys).</summary>
    public bool HasTextFocus => _focusId is not null;

    /// <summary>Escape was used this frame to cancel a text field.</summary>
    public bool EscapeConsumed { get; private set; }

    /// <summary>
    /// Single-line text input. Click to edit (typing replaces the old text), Enter or click elsewhere to
    /// commit, Esc to cancel. Returns the committed text when <paramref name="committed"/> is true, otherwise the shown text.
    /// </summary>
    public string TextField(string id, Rectangle r, string value, string tooltip, out bool committed, string placeholder = "", bool enabled = true, Color? color = null)
    {
        committed = false;
        if (_leftField is { } left && left.id == id)
        {
            _leftField = null;
            committed = true;
            return left.text;
        }
        var focused = _focusId == id;
        var hover = Hover(r);
        if (!focused && enabled && hover && MousePressed)
        {
            // Another field may lose focus to this one; it commits when it is drawn next.
            if (_focusId is not null) _leftField = (_focusId, _buffer);
            _focusId = id;
            _buffer = value;
            _replaceBuffer = focused = true;
        }
        else if (focused && MousePressed && !hover)
        {
            _focusId = null;
            committed = true;
            return _buffer;
        }
        else if (focused && MousePressed) _replaceBuffer = false;
        if (focused)
        {
            for (var c = Raylib.GetCharPressed(); c != 0; c = Raylib.GetCharPressed())
            {
                if (!Glyphs.Contains(c)) continue;
                if (_replaceBuffer) { _buffer = ""; _replaceBuffer = false; }
                if (_buffer.Length < 64) _buffer += (char)c;
            }
            if ((Raylib.IsKeyPressed(KeyboardKey.Backspace) || Raylib.IsKeyPressedRepeat(KeyboardKey.Backspace)) && _buffer.Length > 0)
            {
                _buffer = _replaceBuffer ? "" : _buffer[..^1];
                _replaceBuffer = false;
            }
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter))
            {
                _focusId = null;
                committed = true;
                return _buffer;
            }
        }
        else if (hover) Tooltip(tooltip);
        Raylib.DrawRectangleRounded(r, 0.2f, 4, focused ? new Color(14, 16, 22, 255) : !enabled ? Theme.ButtonDisabled : hover ? Theme.ButtonHover : Theme.Button);
        if (focused) Raylib.DrawRectangleRoundedLinesEx(r, 0.2f, 4, 1.5f, Theme.Accent);
        var shown = focused ? _buffer : value;
        var size = Theme.FontSmall + 1;
        var ty = r.Y + (r.Height - size) / 2;
        if (focused && _replaceBuffer) Raylib.DrawRectangleRec(new Rectangle(r.X + 7, r.Y + 4, MathF.Min(Measure(shown, size), r.Width - 16) + 2, r.Height - 8), Theme.AccentDark);
        if (shown.Length == 0 && !focused) Text(placeholder, r.X + 8, ty, size, Theme.TextFaint);
        else Text(Ellipsize(shown, size, r.Width - 16), r.X + 8, ty, size, color ?? (enabled ? Theme.Text : Theme.TextDim));
        if (focused && (int)(Raylib.GetTime() * 2) % 2 == 0)
        {
            var cx = r.X + 9 + MathF.Min(Measure(shown, size), r.Width - 18);
            Raylib.DrawLineEx(new Vector2(cx, r.Y + 5), new Vector2(cx, r.Y + r.Height - 5), 1.5f, Theme.Text);
        }
        return shown;
    }

    public void EndFrame()
    {
        DrawMenu();
        if (_tooltip is not { } tip || _activeDrag is not null) { _tooltipSince = -1; return; }
        if (_tooltipSince < 0) _tooltipSince = Raylib.GetTime();
        if (Raylib.GetTime() - _tooltipSince < TooltipDelay) return;

        const int lineH = Theme.FontSmall + 4;
        var lines = Wrap(tip.text, Theme.FontSmall, Theme.TooltipWidth);
        var titleH = tip.title is null ? 0 : Theme.FontNormal + 8;
        var w = Math.Max(lines.Max(l => Measure(l, Theme.FontSmall)), tip.title is null ? 0 : Measure(tip.title, Theme.FontNormal)) + 20;
        var h = lines.Count * lineH + titleH + 14;
        var x = Math.Min(Mouse.X + 16, Width - w - 4);
        var y = Mouse.Y + 20 + h > Height ? Math.Max(4, Mouse.Y - h - 8) : Mouse.Y + 20;
        Raylib.DrawRectangleRec(new Rectangle(x, y, w, h), new Color(10, 12, 16, 245));
        Raylib.DrawRectangleLinesEx(new Rectangle(x, y, w, h), 1, Theme.PanelBorder);
        if (tip.title is not null) Text(tip.title, x + 10, y + 7, Theme.FontNormal, Theme.Accent);
        for (var i = 0; i < lines.Count; i++) Text(lines[i], x + 10, y + 7 + titleH + i * lineH, Theme.FontSmall, Theme.Text);
    }

    // ------------------------------------------------------------------ text

    public float Measure(string text, int size) => Raylib.MeasureTextEx(Font, Printable(text), size, 1).X;

    /// <summary>raylib's built-in font (only used when no system font is found) has no arrows or dashes.</summary>
    private string Printable(string text) => _ownsFont ? text : text.Replace("→", "->").Replace('–', '-').Replace('−', '-').Replace("…", "...");

    public void Text(string text, float x, float y, int size, Color color) =>
        Raylib.DrawTextEx(Font, Printable(text), new Vector2(MathF.Round(x), MathF.Round(y)), size, 1, color);

    public void TextCentered(string text, Rectangle r, int size, Color color) =>
        Text(text, r.X + (r.Width - Measure(text, size)) / 2, r.Y + (r.Height - size) / 2, size, color);

    public string Ellipsize(string text, int size, float width)
    {
        if (Measure(text, size) <= width) return text;
        var s = text;
        while (s.Length > 1 && Measure(s + "...", size) > width) s = s[..^1];
        return s + "...";
    }

    public List<string> Wrap(string text, int size, float width)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' '))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;
                if (Measure(candidate, size) > width && line.Length > 0) { lines.Add(line); line = word; }
                else line = candidate;
            }
            lines.Add(line);
        }
        return lines;
    }

    // ------------------------------------------------------------------ hit testing

    public bool Hover(Rectangle r)
    {
        if (_overlayOpen && !_drawingOverlay) return false; // a dialog or menu takes all input
        if (!Raylib.CheckCollisionPointRec(Mouse, r)) return false;
        return _clips.Count == 0 || Raylib.CheckCollisionPointRec(Mouse, _clips.Peek());
    }

    public bool Clicked(Rectangle r) => MousePressed && Hover(r);

    /// <summary>Shows a tooltip this frame. Every control takes one as a required argument (FR-73).</summary>
    public void Tooltip(string text, string? title = null)
    {
        if (text.Length > 0) _tooltip = (title, text);
    }

    /// <summary>Tooltip for something that is only drawn, such as a figure or a chart mark.</summary>
    public void Hint(Rectangle r, string text, string? title = null)
    {
        if (Hover(r)) Tooltip(text, title);
    }

    /// <summary>Arrow keys over a hovered control: -1 or 1, times 10 with Shift. 0 = nothing pressed.</summary>
    public int Nudge(Rectangle r)
    {
        if (HasTextFocus || !Hover(r)) return 0;
        bool Pressed(KeyboardKey k) => Raylib.IsKeyPressed(k) || Raylib.IsKeyPressedRepeat(k);
        var direction = (Pressed(KeyboardKey.Right) ? 1 : 0) - (Pressed(KeyboardKey.Left) ? 1 : 0);
        return Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift) ? direction * 10 : direction;
    }

    public bool UndoPressed => !HasTextFocus && !_overlayOpen && Raylib.IsKeyPressed(KeyboardKey.Z)
        && (Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl));

    public void Copy(string text) => Raylib.SetClipboardText(text);

    // ------------------------------------------------------------------ widgets

    public void Panel(Rectangle r, string? title = null)
    {
        Raylib.DrawRectangleRec(r, Theme.Panel);
        Raylib.DrawRectangleLinesEx(r, 1, Theme.PanelBorder);
        if (title is null) return;
        Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, r.Width, 30), Theme.PanelHeader);
        Text(title, r.X + Theme.Pad, r.Y + 6, Theme.FontNormal, Theme.Text);
    }

    /// <param name="tooltip">What the button does, or why it is disabled.</param>
    public bool Button(Rectangle r, string text, string tooltip, bool enabled = true, bool primary = false, bool selected = false)
    {
        var over = Hover(r);
        var hover = enabled && over;
        var bg = !enabled ? Theme.ButtonDisabled : selected ? Theme.AccentDark : primary ? (hover ? Theme.Accent : Theme.AccentDark) : hover ? Theme.ButtonHover : Theme.Button;
        Raylib.DrawRectangleRounded(r, 0.25f, 6, bg);
        if (selected) Raylib.DrawRectangleRoundedLinesEx(r, 0.25f, 6, 1.5f, Theme.Accent);
        var size = r.Height >= 40 ? Theme.FontLarge : r.Height < 25 ? Theme.FontSmall : Theme.FontNormal;
        if (size > Theme.FontSmall && Measure(text, size) > r.Width - 8) size = Theme.FontSmall; // smaller beats cut off
        TextCentered(Ellipsize(text, size, r.Width - 8), r, size, enabled ? Theme.Text : Theme.TextFaint);
        if (over) Tooltip(tooltip);
        return hover && MousePressed;
    }

    public bool Toggle(Rectangle r, string label, bool value, string tooltip, bool enabled = true)
    {
        var box = new Rectangle(r.X, r.Y + (r.Height - 18) / 2, 18, 18);
        var over = Hover(r);
        var hover = over && enabled;
        Raylib.DrawRectangleRounded(box, 0.3f, 4, !enabled ? Theme.ButtonDisabled : hover ? Theme.ButtonHover : Theme.Button);
        if (value) Raylib.DrawRectangleRounded(new Rectangle(box.X + 4, box.Y + 4, 10, 10), 0.3f, 4, enabled ? Theme.Accent : Theme.TextFaint);
        Text(label, r.X + 26, r.Y + (r.Height - Theme.FontNormal) / 2, Theme.FontNormal, enabled ? Theme.Text : Theme.TextDim);
        if (over) Tooltip(tooltip);
        return hover && MousePressed ? !value : value;
    }

    public float Slider(string id, Rectangle r, string label, float value, float min, float max, string display, string tooltip)
    {
        Text(label, r.X, r.Y, Theme.FontSmall, Theme.TextDim);
        Text(display, r.X + r.Width - Measure(display, Theme.FontSmall), r.Y, Theme.FontSmall, Theme.Text);
        if (Hover(r)) Tooltip(tooltip);
        var track = Track(id, new Rectangle(r.X - TrackPad, r.Y + 14, r.Width + 2 * TrackPad, 24), [(value - min) / (max - min)], []);
        return track.Dragging ? min + track.Positions[0] * (max - min) : value;
    }

    /// <summary>State of a <see cref="Track"/>: positions 0..1 (the dragged one is live), and whether a drag just ended.</summary>
    public readonly record struct TrackState(float[] Positions, int Handle, bool Dragging, bool Released);

    private const float TrackPad = 7;

    /// <summary>
    /// Thin slider track with one or more handles (several = a band). Handles cannot cross. Callers preview
    /// <see cref="TrackState.Positions"/> while dragging and commit once when it is released.
    /// </summary>
    /// <param name="marks">Positions to mark on the track, such as the default value.</param>
    public TrackState Track(string id, Rectangle r, float[] positions, IReadOnlyList<float> marks, bool enabled = true)
    {
        var x0 = r.X + TrackPad;
        var width = Math.Max(1, r.Width - 2 * TrackPad);
        var cy = r.Y + r.Height / 2;
        float X(float t) => x0 + Math.Clamp(t, 0, 1) * width;

        if (enabled && Clicked(r))
        {
            var nearest = 0;
            // Handles on the same spot: take the last when clicking to their right, so they can always be separated.
            for (var i = 1; i < positions.Length; i++)
            {
                var (a, b) = (MathF.Abs(X(positions[i]) - Mouse.X), MathF.Abs(X(positions[nearest]) - Mouse.X));
                if (a < b || a == b && Mouse.X > X(positions[i])) nearest = i;
            }
            _activeDrag = id;
            _dragHandle = nearest;
            var offset = X(positions[nearest]) - Mouse.X;
            _dragOffset = MathF.Abs(offset) <= 8 ? offset : 0;
        }
        var dragging = _activeDrag == id && MouseDown;
        var released = _releasedDrag == id;
        if (dragging)
        {
            var low = _dragHandle > 0 ? positions[_dragHandle - 1] : 0;
            var high = _dragHandle + 1 < positions.Length ? positions[_dragHandle + 1] : 1;
            _dragValue = Math.Clamp((Mouse.X + _dragOffset - x0) / width, Math.Clamp(low, 0, 1), Math.Clamp(high, 0, 1));
        }
        if (dragging || released)
        {
            positions = [.. positions];
            positions[_dragHandle] = _dragValue;
        }

        var from = positions.Length > 1 ? X(positions[0]) : x0;
        Raylib.DrawRectangleRounded(new Rectangle(x0, cy - 2, width, 4), 1, 4, Theme.Button);
        Raylib.DrawRectangleRounded(new Rectangle(from, cy - 2, X(positions[^1]) - from, 4), 1, 4, enabled ? Theme.AccentDark : Theme.PanelBorder);
        foreach (var m in marks) Raylib.DrawRectangleRec(new Rectangle(X(m) - 1, cy - 6, 2, 12), Theme.TextDim);
        for (var i = 0; i < positions.Length; i++)
        {
            var center = new Vector2(X(positions[i]), cy);
            Raylib.DrawCircleV(center, 7, Theme.Panel);
            Raylib.DrawCircleV(center, positions.Length == 3 && i == 1 ? 4 : 5.5f, !enabled ? Theme.TextFaint : dragging && i == _dragHandle ? Theme.Text : Theme.Accent);
        }
        return new TrackState(positions, _dragHandle, dragging, released);
    }

    /// <summary>Picture of an angle: a wedge opening to the right.</summary>
    public void Wedge(Rectangle r, float degrees, Color color)
    {
        var center = new Vector2(r.X + 3, r.Y + r.Height / 2);
        var radius = r.Width - 4;
        var half = Math.Clamp(degrees, 0, 180);
        Raylib.DrawCircleSector(center, radius, -half, half, 24, Theme.WithAlpha(color, 0.35f));
        Raylib.DrawLineEx(center, center + new Vector2(radius, 0), 1, Theme.TextFaint);
        foreach (var side in new[] { -1, 1 })
        {
            var (sin, cos) = MathF.SinCos(side * half * MathF.PI / 180);
            Raylib.DrawLineEx(center, center + new Vector2(cos, sin) * radius, 1.5f, color);
        }
    }

    public int Stepper(Rectangle r, string label, int value, int min, int max, string tooltip, int step = 1, string? display = null)
    {
        Text(label, r.X, r.Y, Theme.FontSmall, Theme.TextDim);
        var y = r.Y + 18;
        var minus = new Rectangle(r.X, y, 28, 26);
        var plus = new Rectangle(r.X + r.Width - 28, y, 28, 26);
        var mid = new Rectangle(minus.X + 28, y, r.Width - 56, 26);
        if (Button(minus, "-", tooltip, value > min)) value = Math.Max(min, value - step);
        if (Button(plus, "+", tooltip, value < max)) value = Math.Min(max, value + step);
        if (Hover(new Rectangle(r.X, r.Y, r.Width, 44))) Tooltip(tooltip);
        var text = display ?? value.ToString();
        var size = Measure(text, Theme.FontNormal) > mid.Width - 6 ? Theme.FontSmall : Theme.FontNormal;
        TextCentered(Ellipsize(text, size, mid.Width - 4), mid, size, Theme.Text);
        return value;
    }

    public int Segmented(Rectangle r, string label, IReadOnlyList<string> options, int selected, string tooltip)
    {
        Text(label, r.X, r.Y, Theme.FontSmall, Theme.TextDim);
        if (Hover(new Rectangle(r.X, r.Y, r.Width, 44))) Tooltip(tooltip);
        return Segments(new Rectangle(r.X, r.Y + 18, r.Width, 26), options, selected, tooltip);
    }

    /// <summary>The buttons of <see cref="Segmented"/> without a label.</summary>
    public int Segments(Rectangle r, IReadOnlyList<string> options, int selected, string tooltip, bool enabled = true)
    {
        var w = r.Width / options.Count;
        for (var i = 0; i < options.Count; i++)
            if (Button(new Rectangle(r.X + i * w, r.Y, w - 2, r.Height), options[i], tooltip, enabled, selected: i == selected)) selected = i;
        return selected;
    }

    /// <summary>Shows the selected option; clicking opens the full list on top of everything.</summary>
    public int Dropdown(string id, Rectangle r, IReadOnlyList<string> options, int selected, string tooltip, bool enabled = true)
    {
        if (_menuResult is { } result && result.id == id)
        {
            selected = result.index;
            _menuResult = null;
        }
        var text = selected >= 0 && selected < options.Count ? options[selected] : "";
        if (Button(r, Ellipsize(text, Theme.FontNormal, r.Width - 34), tooltip, enabled)) _menu = new Menu(id, r, options, selected);
        var (cx, cy) = (r.X + r.Width - 12, r.Y + r.Height / 2);
        Raylib.DrawTriangle(new Vector2(cx - 4, cy - 2), new Vector2(cx, cy + 3), new Vector2(cx + 4, cy - 2), enabled ? Theme.TextDim : Theme.TextFaint);
        return selected;
    }

    private void DrawMenu()
    {
        if (_menu is not { } menu || !_overlayOpen) return; // the click that opened it must not also pick an option
        _drawingOverlay = true;
        const float rowH = 26;
        var width = Math.Max(menu.Anchor.Width, menu.Options.Max(o => Measure(o, Theme.FontSmall + 1)) + 24);
        var height = menu.Options.Count * rowH + 6;
        var y = menu.Anchor.Y + menu.Anchor.Height + 2;
        if (y + height > Height) y = Math.Max(2, menu.Anchor.Y - height - 2);
        var r = new Rectangle(Math.Min(menu.Anchor.X, Width - width - 4), y, width, height);
        Panel(r);
        for (var i = 0; i < menu.Options.Count; i++)
        {
            var row = new Rectangle(r.X + 3, r.Y + 3 + i * rowH, r.Width - 6, rowH);
            if (i == menu.Selected) Raylib.DrawRectangleRec(row, Theme.AccentDark);
            else if (Hover(row)) Raylib.DrawRectangleRec(row, Theme.ButtonHover);
            Text(menu.Options[i], row.X + 8, row.Y + 4, Theme.FontSmall + 1, Theme.Text);
            if (Clicked(row)) _menuResult = (menu.Id, i);
        }
        if (MousePressed || _overlayCancelled) _menu = null;
        _drawingOverlay = false;
    }

    /// <summary>
    /// Asks before something that cannot be undone. Call it last in a view, every frame while the question is
    /// open; everything below ignores input. Returns the answer once given.
    /// </summary>
    public bool? Dialog(string title, string message, string confirm)
    {
        _overlayRequested = true;
        Raylib.DrawRectangle(0, 0, Width, Height, new Color(0, 0, 0, 140));
        _drawingOverlay = true;
        var lines = Wrap(message, Theme.FontNormal, 440);
        var h = 110 + lines.Count * 24;
        var r = new Rectangle((Width - 480) / 2f, (Height - h) / 2f, 480, h);
        Panel(r, title);
        for (var i = 0; i < lines.Count; i++) Text(lines[i], r.X + 20, r.Y + 44 + i * 24, Theme.FontNormal, Theme.Text);
        bool? answer = _overlayCancelled ? false : null;
        var by = r.Y + h - 48;
        if (Button(new Rectangle(r.X + 20, by, 214, 34), "Cancel", "Esc: change nothing")) answer = false;
        if (Button(new Rectangle(r.X + 246, by, 214, 34), confirm, "This cannot be undone.", primary: true)) answer = true;
        _drawingOverlay = false;
        if (answer is not null) _overlayRequested = false;
        return _overlayOpen ? answer : null;
    }

    public void ProgressBar(Rectangle r, float fraction, string text)
    {
        Raylib.DrawRectangleRounded(r, 0.3f, 6, Theme.Button);
        Raylib.DrawRectangleRounded(new Rectangle(r.X, r.Y, r.Width * Math.Clamp(fraction, 0, 1), r.Height), 0.3f, 6, Theme.AccentDark);
        TextCentered(text, r, Theme.FontNormal, Theme.Text);
    }

    public void Bar(Rectangle r, float fraction, Color fill, Color? back = null)
    {
        Raylib.DrawRectangleRec(r, back ?? new Color(0, 0, 0, 140));
        Raylib.DrawRectangleRec(new Rectangle(r.X, r.Y, r.Width * Math.Clamp(fraction, 0, 1), r.Height), fill);
    }

    // ------------------------------------------------------------------ scrolling

    /// <summary>Begins a clipped, wheel-scrollable region. Returns the y offset to subtract from content.</summary>
    public float BeginScroll(string id, Rectangle r, float contentHeight)
    {
        var offset = _scroll.GetValueOrDefault(id);
        if (Hover(r) && Wheel != 0) offset -= Wheel * 48;
        offset = Math.Clamp(offset, 0, Math.Max(0, contentHeight - r.Height));
        _scroll[id] = offset;
        _clips.Push(r);
        Raylib.BeginScissorMode((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        if (contentHeight > r.Height)
        {
            var barH = r.Height * r.Height / contentHeight;
            var barY = r.Y + (r.Height - barH) * (offset / (contentHeight - r.Height));
            Raylib.DrawRectangleRounded(new Rectangle(r.X + r.Width - 5, barY, 4, barH), 1, 4, Theme.PanelBorder);
        }
        return offset;
    }

    public void EndScroll()
    {
        Raylib.EndScissorMode();
        _clips.Pop();
        if (_clips.Count > 0)
        {
            var c = _clips.Peek();
            Raylib.BeginScissorMode((int)c.X, (int)c.Y, (int)c.Width, (int)c.Height);
        }
    }

    public void ResetScroll(string id) => _scroll.Remove(id);

    /// <summary>Scrolls just far enough to show a line of the region's content.</summary>
    public void ScrollTo(string id, float lineY, float viewHeight) => _scroll[id] = Math.Max(0, lineY - viewHeight / 3);

    /// <summary>Automation: scroll a region (clamped on the next draw).</summary>
    public void SetScroll(string id, float offset) => _scroll[id] = offset;

    public void Dispose()
    {
        if (_ownsFont) Raylib.UnloadFont(Font);
    }
}
