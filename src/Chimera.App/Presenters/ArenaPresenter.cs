using System.Numerics;
using Chimera.App.Formatting;
using Chimera.App.Framework;
using Chimera.Core.Common;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Entities;

namespace Chimera.App.Presenters;

public enum Shape { Ball, Weapon, Bolt, Pebble, Needle, Totem, Imp }

/// <summary>Per-frame snapshot of an entity for drawing (the view never sees model entities).</summary>
public readonly record struct EntityVm(
    int Id, Shape Shape, Vector2 Pos, Vector2 End, float Radius, float Thickness, float Angle, uint Color, int Team,
    float Hp, bool Burning, bool Slowed, bool Stunned, bool Shielded, bool Dashing, bool Hasted, bool Flash,
    string Appearance, float Fuse, bool Followed, bool Looping, string Name);

public sealed record MonsterRowVm(int Id, string Name, int Team, uint Color, float Hp, string HpText, int Kills, float Damage, bool Alive, bool Looping, bool Followed);

public sealed record StatsRowVm(string Name, int Team, uint Color, string Dealt, string Taken, string Healing, string Shield,
    string Kills, string Activations, string Alive, string Loops, bool Died);

public sealed record FocusVm(string Name, uint Color, IReadOnlyList<string> Lines);

public sealed record ArenaVm(
    float ArenaWidth, float ArenaHeight,
    IReadOnlyList<EntityVm> Entities,
    IReadOnlyList<Effect> Effects,
    IReadOnlyList<MonsterRowVm> Monsters,
    FocusVm? Focus,
    Vector2 CameraCenter, float ZoomFactor,
    string Title, string Clock, int Speed, bool Paused, bool Finished, string Outcome,
    bool ShowStats, IReadOnlyList<StatsRowVm> Stats, int EventsLastTick);

public abstract record ArenaIntent
{
    public sealed record TogglePause : ArenaIntent;
    public sealed record SetSpeed(int Speed) : ArenaIntent;
    public sealed record Restart : ArenaIntent;
    public sealed record Back : ArenaIntent;
    public sealed record Follow(int? EntityId) : ArenaIntent;
    public sealed record Zoom(float Factor) : ArenaIntent;
    public sealed record Pan(Vector2 WorldDelta) : ArenaIntent;
    public sealed record ToggleStats : ArenaIntent;
    public sealed record StepOnce : ArenaIntent;
    public sealed record ResetCamera : ArenaIntent;
}

/// <summary>Live arena (FR-44, US-3, US-4): steps the controller's world and builds snapshots.</summary>
public sealed class ArenaPresenter(AppServices s) : IPresenter<ArenaVm, ArenaIntent>
{
    private readonly ArenaEffects _effects = new(s.Content.Balance.Sim.MaxLiveEffects);
    private Vector2 _center;
    private float _zoom = 1;
    private int? _follow;
    private bool _showStats;
    private bool _statsAutoShown;

    public void OnEnter()
    {
        _effects.Clear();
        s.Arena.Start(_effects);
        ResetCamera();
        _follow = null;
        _showStats = false;
        _statsAutoShown = false;
    }

    private void ResetCamera()
    {
        var w = s.Arena.World!;
        _center = new Vector2(w.Width / 2, w.Height / 2);
        _zoom = 1;
    }

    public void Update(float frameTime)
    {
        var world = s.Arena.World;
        if (world is null) return;
        s.Arena.Advance(frameTime);
        _effects.Update(s.Arena.Paused ? 0 : frameTime * s.Arena.Speed);
        if (_follow is { } id && world.Entities.FirstOrDefault(e => e.Id == id) is { Alive: true } target)
            _center = Vector2.Lerp(_center, target.Body.Position, MathF.Min(1, frameTime * 6));
        if (world.Finished && !_statsAutoShown) { _showStats = true; _statsAutoShown = true; }
    }

    public ArenaVm BuildViewModel()
    {
        var world = s.Arena.World!;
        var entities = new List<EntityVm>(world.Entities.Count);
        foreach (var e in world.Entities)
        {
            if (!e.Alive) continue;
            entities.Add(Snapshot(e));
        }
        var monsters = world.Monsters.Select(m => new MonsterRowVm(
            m.Id, m.Name, m.Team, m.Color, m.Health?.Fraction ?? 0,
            $"{MathF.Ceiling(m.Health?.Current ?? 0):0}/{m.Health?.Max ?? 0:0}",
            m.CombatStats!.Kills, m.CombatStats.DamageDealt, m.Alive,
            _effects.LoopBadges.ContainsKey(m.Id), _follow == m.Id)).ToList();

        var outcome = !world.Finished ? "" : world.WinnerTeam is { } t ? $"Team {t + 1} wins" : "Draw (time limit)";
        return new ArenaVm(world.Width, world.Height, entities, _effects.Effects, monsters, BuildFocus(world),
            _center, _zoom, s.Arena.Setup.Title, $"{world.Time:0.0}s / {world.TimeLimit:0}s", s.Arena.Speed, s.Arena.Paused,
            world.Finished, outcome, _showStats, BuildStats(world), world.EventsLastTick);
    }

    private EntityVm Snapshot(Entity e)
    {
        var shape = e.Kind switch
        {
            EntityKind.Weapon => Shape.Weapon,
            EntityKind.Projectile => Shape.Bolt,
            EntityKind.Hazard => e.Projectile!.Fuse > 0 ? Shape.Pebble : Shape.Needle,
            EntityKind.Summon => e.Summon!.Template == "imp" ? Shape.Imp : Shape.Totem,
            _ => Shape.Ball,
        };
        var st = e.Status;
        return new EntityVm(e.Id, shape, e.Body.Position, e.Body.SegmentEnd, e.Body.Radius, e.Body.Thickness, e.Body.Angle,
            e.Color, e.Team, e.Health?.Fraction ?? -1, st.BurnDps > 0, st.SlowPct > 0, st.StunTime > 0, st.Shield > 0,
            st.Dashing, st.HastePct > 0, _effects.Flash.ContainsKey(e.Id), e.Weapon?.Appearance ?? "",
            e.Projectile?.Fuse ?? 0, _follow == e.Id || (e.Owner is not null && _follow == e.Root.Id && e.Kind == EntityKind.Weapon),
            _effects.LoopBadges.ContainsKey(e.Id), e.Name);
    }

    private FocusVm? BuildFocus(World world)
    {
        if (_follow is not { } id) return null;
        var m = world.Monsters.FirstOrDefault(x => x.Id == id);
        if (m is null) return null;
        var cs = m.CombatStats!;
        var lines = new List<string>
        {
            $"HP {m.Health?.Current ?? 0:0}/{m.Health?.Max ?? 0:0}   speed {m.Body.Velocity.Length() / MathUtil.UnitsPerMeter:0.0} m/s",
            $"Dealt {cs.DamageDealt:0}  taken {cs.DamageTaken:0}  kills {cs.Kills}",
            $"Healing {cs.HealingDone:0}  shield {cs.ShieldGiven:0}  activations {cs.Activations}",
        };
        if (cs.LoopTicks > 0) lines.Add($"LOOP: {cs.LoopTicks} ticks capped, {cs.SuppressedActions} actions deferred");
        foreach (var t in m.Traits)
            lines.Add($"[{t.Activations}x] {GenomeFormatter.TraitLine(t.Data)}");
        return new FocusVm(m.Name, m.Color, lines);
    }

    private static List<StatsRowVm> BuildStats(World world) => world.Monsters
        .OrderBy(m => m.Team).ThenByDescending(m => m.CombatStats!.DamageDealt)
        .Select(m =>
        {
            var c = m.CombatStats!;
            return new StatsRowVm(m.Name, m.Team, m.Color, c.DamageDealt.ToString("0"), c.DamageTaken.ToString("0"),
                c.HealingDone.ToString("0"), c.ShieldGiven.ToString("0"), c.Kills.ToString(), c.Activations.ToString(),
                $"{c.TimeAlive:0.0}s", c.LoopTicks > 0 ? $"{c.LoopTicks} ticks" : "-", c.Died);
        }).ToList();

    public void Handle(ArenaIntent intent)
    {
        switch (intent)
        {
            case ArenaIntent.TogglePause: s.Arena.Paused = !s.Arena.Paused; break;
            case ArenaIntent.SetSpeed sp: s.Arena.Speed = sp.Speed; break;
            case ArenaIntent.Restart:
                _effects.Clear();
                s.Arena.Restart(_effects);
                _showStats = false;
                _statsAutoShown = false;
                break;
            case ArenaIntent.Back: s.Navigator.Back(); break;
            case ArenaIntent.Follow f: _follow = f.EntityId; if (f.EntityId is null) ResetCamera(); else _zoom = Math.Max(_zoom, 1.3f); break;
            case ArenaIntent.Zoom z: _zoom = Math.Clamp(_zoom * z.Factor, 0.5f, 6f); break;
            case ArenaIntent.Pan p: _center += p.WorldDelta; _follow = null; break;
            case ArenaIntent.ToggleStats: _showStats = !_showStats; break;
            case ArenaIntent.StepOnce: s.Arena.Paused = true; s.Arena.StepOnce(); break;
            case ArenaIntent.ResetCamera: _follow = null; ResetCamera(); break;
        }
    }
}
