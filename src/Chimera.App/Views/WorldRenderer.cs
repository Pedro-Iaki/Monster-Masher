using System.Numerics;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

/// <summary>Draws an arena snapshot in world space. Returns the camera used (for picking).</summary>
public static class WorldRenderer
{
    public static Camera2D Camera(ArenaVm vm, Rectangle viewport)
    {
        var fit = MathF.Min(viewport.Width / vm.ArenaWidth, viewport.Height / vm.ArenaHeight) * 0.96f;
        return new Camera2D(new Vector2(viewport.X + viewport.Width / 2, viewport.Y + viewport.Height / 2), vm.CameraCenter, 0, fit * vm.ZoomFactor);
    }

    public static void Draw(Ui ui, ArenaVm vm, Rectangle viewport, Camera2D cam)
    {
        Raylib.BeginScissorMode((int)viewport.X, (int)viewport.Y, (int)viewport.Width, (int)viewport.Height);
        Raylib.DrawRectangleRec(viewport, Theme.Background);
        Raylib.BeginMode2D(cam);

        Raylib.DrawRectangleRec(new Rectangle(0, 0, vm.ArenaWidth, vm.ArenaHeight), Theme.Arena);
        for (var x = 0f; x <= vm.ArenaWidth; x += 40) Raylib.DrawLineV(new Vector2(x, 0), new Vector2(x, vm.ArenaHeight), Theme.ArenaGrid);
        for (var y = 0f; y <= vm.ArenaHeight; y += 40) Raylib.DrawLineV(new Vector2(0, y), new Vector2(vm.ArenaWidth, y), Theme.ArenaGrid);
        Raylib.DrawRectangleLinesEx(new Rectangle(-4, -4, vm.ArenaWidth + 8, vm.ArenaHeight + 8), 4, Theme.PanelBorder);

        foreach (var fx in vm.Effects)
            if (fx.Kind is EffectKind.Ring or EffectKind.Line) DrawEffect(ui, fx, cam.Zoom);

        // Order: hazards, bodies, weapons, projectiles.
        foreach (var e in vm.Entities) if (e.Shape is Shape.Pebble) DrawPebble(e);
        foreach (var e in vm.Entities) if (e.Shape is Shape.Ball or Shape.Totem or Shape.Imp) DrawBody(ui, e, cam.Zoom);
        foreach (var e in vm.Entities) if (e.Shape is Shape.Weapon) DrawWeapon(e);
        foreach (var e in vm.Entities) if (e.Shape is Shape.Bolt or Shape.Needle) DrawProjectile(e);

        foreach (var fx in vm.Effects)
            if (fx.Kind is EffectKind.Number or EffectKind.Spark or EffectKind.Label) DrawEffect(ui, fx, cam.Zoom);

        Raylib.EndMode2D();
        Raylib.EndScissorMode();
    }

    private static void DrawBody(Ui ui, EntityVm e, float zoom)
    {
        var team = Theme.Team(e.Team);
        var fill = Theme.FromRgb(e.Color);
        if (e.Flash) fill = Color.White;
        if (e.Dashing) Raylib.DrawCircleV(e.Pos, e.Radius * 1.25f, Theme.WithAlpha(fill, 0.25f));
        if (e.Burning) Raylib.DrawCircleV(e.Pos, e.Radius + 5, new Color(255, 120, 40, 90));
        if (e.Hasted) Raylib.DrawCircleLinesV(e.Pos, e.Radius + 7, new Color(96, 255, 208, 160));

        if (e.Shape == Shape.Totem)
        {
            var size = e.Radius * 1.7f;
            var rect = new Rectangle(e.Pos.X - size / 2, e.Pos.Y - size / 2, size, size);
            Raylib.DrawRectanglePro(new Rectangle(e.Pos.X, e.Pos.Y, size, size), new Vector2(size / 2, size / 2), 45, fill);
            Raylib.DrawRectangleLinesEx(rect, 2, team);
        }
        else
        {
            Raylib.DrawCircleV(e.Pos, e.Radius, team);
            Raylib.DrawCircleV(e.Pos, e.Radius - (e.Shape == Shape.Imp ? 2 : 3), fill);
            var eye = e.Pos + new Vector2(MathF.Cos(e.Angle), MathF.Sin(e.Angle)) * e.Radius * 0.55f;
            Raylib.DrawCircleV(eye, MathF.Max(2, e.Radius * 0.16f), new Color(20, 20, 20, 220));
        }
        if (e.Slowed) Raylib.DrawCircleLinesV(e.Pos, e.Radius + 3, new Color(110, 200, 255, 220));
        if (e.Shielded) Raylib.DrawCircleLinesV(e.Pos, e.Radius + 4, Color.White);
        if (e.Stunned)
            for (var i = 0; i < 3; i++)
            {
                var a = e.Angle * 2 + i * 2.1f;
                Raylib.DrawCircleV(e.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * e.Radius * 0.8f - new Vector2(0, e.Radius), 3, new Color(255, 230, 90, 255));
            }
        if (e.Followed) Raylib.DrawCircleLinesV(e.Pos, e.Radius + 10, Theme.Accent);

        if (e.Hp >= 0)
        {
            var w = MathF.Max(26, e.Radius * 2);
            var bar = new Rectangle(e.Pos.X - w / 2, e.Pos.Y - e.Radius - 11, w, 5);
            Raylib.DrawRectangleRec(bar, new Color(0, 0, 0, 170));
            Raylib.DrawRectangleRec(new Rectangle(bar.X, bar.Y, bar.Width * e.Hp, bar.Height), e.Hp > 0.5f ? Theme.Good : e.Hp > 0.25f ? Theme.Warn : Theme.Bad);
        }
        if (e.Shape == Shape.Ball)
        {
            var size = 13 / MathF.Max(0.6f, zoom) * 1.0f;
            var label = e.Looping ? "LOOP! " + e.Name : e.Name;
            var tw = ui.Measure(label, (int)size);
            Raylib.DrawTextEx(ui.Font, label, new Vector2(e.Pos.X - tw / 2, e.Pos.Y + e.Radius + 4), size, 1,
                e.Looping ? Theme.Bad : Theme.WithAlpha(Theme.Text, 0.75f));
        }
    }

    private static void DrawWeapon(EntityVm e)
    {
        var team = Theme.Team(e.Team);
        var thick = e.Thickness * 2;
        var dir = Vector2.Normalize(e.End - e.Pos);
        var normal = new Vector2(-dir.Y, dir.X);
        switch (e.Appearance)
        {
            case "sword":
                Raylib.DrawLineEx(e.Pos, e.End, thick * 1.2f, new Color(210, 220, 235, 255));
                Raylib.DrawLineEx(e.Pos + dir * 6 - normal * 8, e.Pos + dir * 6 + normal * 8, 4, team);
                break;
            case "spear":
                Raylib.DrawLineEx(e.Pos, e.End - dir * 10, thick * 0.7f, new Color(150, 110, 70, 255));
                Raylib.DrawTriangle(e.End, e.End - dir * 12 - normal * 6, e.End - dir * 12 + normal * 6, new Color(220, 220, 230, 255));
                Raylib.DrawTriangle(e.End, e.End - dir * 12 + normal * 6, e.End - dir * 12 - normal * 6, new Color(220, 220, 230, 255));
                break;
            case "axe":
                Raylib.DrawLineEx(e.Pos, e.End, thick * 0.8f, new Color(150, 110, 70, 255));
                Raylib.DrawCircleSector(e.End - dir * 6, 12, MathF.Atan2(normal.Y, normal.X) * 180 / MathF.PI - 60, MathF.Atan2(normal.Y, normal.X) * 180 / MathF.PI + 60, 8, new Color(200, 205, 215, 255));
                break;
            case "horn":
                Raylib.DrawTriangle(e.Pos + normal * 6, e.End, e.Pos - normal * 6, new Color(235, 225, 200, 255));
                Raylib.DrawTriangle(e.Pos - normal * 6, e.End, e.Pos + normal * 6, new Color(235, 225, 200, 255));
                break;
            case "tail":
                var mid = (e.Pos + e.End) / 2 + normal * 6;
                Raylib.DrawLineEx(e.Pos, mid, thick * 1.1f, Theme.FromRgb(e.Color));
                Raylib.DrawLineEx(mid, e.End, thick * 0.8f, Theme.FromRgb(e.Color));
                break;
            default:
                Raylib.DrawLineEx(e.Pos, e.End, thick, new Color(170, 140, 100, 255));
                break;
        }
    }

    private static void DrawProjectile(EntityVm e)
    {
        var team = Theme.Team(e.Team);
        var dir = new Vector2(MathF.Cos(e.Angle), MathF.Sin(e.Angle));
        if (e.Shape == Shape.Needle)
        {
            Raylib.DrawLineEx(e.Pos - dir * 6, e.Pos + dir * 4, 2, new Color(230, 220, 190, 255));
            return;
        }
        Raylib.DrawLineEx(e.Pos - dir * 14, e.Pos, 3, Theme.WithAlpha(team, 0.45f));
        Raylib.DrawCircleV(e.Pos, e.Radius + 1, team);
        Raylib.DrawCircleV(e.Pos, e.Radius * 0.5f, Color.White);
    }

    private static void DrawPebble(EntityVm e)
    {
        var t = Math.Clamp(1 - e.Fuse / 0.9f, 0, 1);
        Raylib.DrawCircleV(e.Pos, 18 * (0.4f + 0.6f * t), new Color(0, 0, 0, (int)(60 + 80 * t)));
        Raylib.DrawCircleV(e.Pos - new Vector2(0, 40 * (1 - t)), e.Radius + 2, new Color(160, 130, 95, 255));
    }

    private static void DrawEffect(Ui ui, Effect fx, float zoom)
    {
        var t = fx.Fraction;
        var color = Theme.FromRgb(fx.Color);
        switch (fx.Kind)
        {
            case EffectKind.Ring:
                Raylib.DrawCircleV(fx.A, fx.Radius * (0.6f + 0.4f * t), Theme.WithAlpha(color, 0.16f * (1 - t)));
                Raylib.DrawRing(fx.A, fx.Radius * (0.6f + 0.4f * t) - 2, fx.Radius * (0.6f + 0.4f * t), 0, 360, 48, Theme.WithAlpha(color, 0.8f * (1 - t)));
                break;
            case EffectKind.Line:
                Raylib.DrawLineEx(fx.A, fx.B, 3, Theme.WithAlpha(color, 1 - t));
                Raylib.DrawCircleV(fx.A, 10 * (1 - t), Theme.WithAlpha(color, 0.5f * (1 - t)));
                break;
            case EffectKind.Spark:
                for (var i = 0; i < 6; i++)
                {
                    var a = i * MathF.PI / 3 + fx.A.X;
                    var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
                    Raylib.DrawLineEx(fx.A + d * fx.Radius * t, fx.A + d * fx.Radius * (0.4f + t), 2, Theme.WithAlpha(color, 1 - t));
                }
                break;
            case EffectKind.Number:
            case EffectKind.Label:
                var size = 15 / MathF.Max(0.6f, zoom);
                var pos = fx.A - new Vector2(0, 26 * t);
                Raylib.DrawTextEx(ui.Font, fx.Text ?? "", pos + new Vector2(1, 1), size, 1, new Color(0, 0, 0, (int)(200 * (1 - t))));
                Raylib.DrawTextEx(ui.Font, fx.Text ?? "", pos, size, 1, Theme.WithAlpha(color, 1 - t * t));
                break;
        }
    }
}
