using Raylib_cs;

namespace Chimera.App.Framework;

/// <summary>Colour palette and metrics shared by every view.</summary>
public static class Theme
{
    public static readonly Color Background = new(18, 20, 26, 255);
    public static readonly Color Panel = new(30, 33, 42, 255);
    public static readonly Color PanelHeader = new(40, 44, 56, 255);
    public static readonly Color PanelBorder = new(58, 63, 78, 255);
    public static readonly Color Text = new(225, 228, 235, 255);
    public static readonly Color TextDim = new(150, 156, 170, 255);
    public static readonly Color TextFaint = new(100, 106, 120, 255);
    public static readonly Color Accent = new(92, 168, 255, 255);
    public static readonly Color AccentDark = new(44, 92, 150, 255);
    public static readonly Color Button = new(50, 55, 70, 255);
    public static readonly Color ButtonHover = new(66, 72, 92, 255);
    public static readonly Color ButtonDisabled = new(38, 41, 50, 255);
    public static readonly Color Good = new(110, 210, 130, 255);
    public static readonly Color Bad = new(235, 100, 100, 255);
    public static readonly Color Warn = new(240, 190, 80, 255);
    /// <summary>Neutral pair for "more" and "less" where neither is good or bad (validated for colorblind readers on Panel).</summary>
    public static readonly Color Up = new(79, 148, 232, 255);
    public static readonly Color Down = new(217, 118, 74, 255);
    public static readonly Color Include = new(90, 200, 120, 255);
    public static readonly Color Exclude = new(230, 90, 90, 255);
    public static readonly Color Arena = new(24, 27, 34, 255);
    public static readonly Color ArenaGrid = new(32, 36, 45, 255);
    public static readonly Color[] Teams = [new(64, 208, 200, 255), new(255, 120, 100, 255), new(180, 140, 255, 255), new(240, 210, 90, 255)];

    public const int FontSmall = 15;
    public const int FontNormal = 18;
    public const int FontLarge = 24;
    public const int FontTitle = 32;
    public const int Pad = 10;
    public const int RowHeight = 24;
    public const float TooltipWidth = 440;

    public static Color FromRgb(uint rgb, byte alpha = 255) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
    public static Color Team(int team) => Teams[Math.Abs(team) % Teams.Length];
    public static Color WithAlpha(Color c, float a) => new(c.R, c.G, c.B, (byte)Math.Clamp(a * 255, 0, 255));
}
