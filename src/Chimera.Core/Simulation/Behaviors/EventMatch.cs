using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>Absolute trigger events, shared by triggers and pre-triggers.</summary>
public enum TriggerEvent
{
    Contact,
    WallHit,
    Damaged,
    Kill,
    AllyCollision,
    AllyWallHit,
    AllyProjectilePass,
}

public static class EventMatch
{
    public static TriggerEvent Parse(string? key) => key switch
    {
        "contact" => TriggerEvent.Contact,
        "wall_hit" => TriggerEvent.WallHit,
        "damaged" => TriggerEvent.Damaged,
        "kill" => TriggerEvent.Kill,
        "ally_collision" => TriggerEvent.AllyCollision,
        "ally_wall_hit" => TriggerEvent.AllyWallHit,
        "ally_projectile_pass" => TriggerEvent.AllyProjectilePass,
        _ => throw new ArgumentException($"Unknown trigger event '{key}'"),
    };

    public static EventKind KindOf(TriggerEvent ev) => ev switch
    {
        TriggerEvent.Contact => EventKind.Contact,
        TriggerEvent.WallHit => EventKind.WallHit,
        TriggerEvent.Damaged => EventKind.Damaged,
        TriggerEvent.Kill => EventKind.Killed,
        TriggerEvent.AllyCollision => EventKind.AllyCollision,
        TriggerEvent.AllyWallHit => EventKind.WallHit,
        TriggerEvent.AllyProjectilePass => EventKind.ProjectilePass,
        _ => throw new ArgumentOutOfRangeException(nameof(ev)),
    };

    /// <summary>Does event <paramref name="e"/> concern <paramref name="holder"/> for this trigger event?</summary>
    public static bool Matches(TriggerEvent ev, Entity holder, in SimEvent e)
    {
        if (e.Kind != KindOf(ev)) return false;
        return ev switch
        {
            TriggerEvent.Contact => e.A == holder,
            TriggerEvent.WallHit => e.A == holder,
            TriggerEvent.Damaged => e.A == holder,
            TriggerEvent.Kill => e.B == holder.Root && e.A.IsEnemyOf(holder) && (holder.Kind == EntityKind.Monster || e.Source == holder),
            TriggerEvent.AllyCollision => e.A == holder,
            TriggerEvent.AllyWallHit => e.A != holder && e.A.IsBody && e.A.Team == holder.Team,
            TriggerEvent.AllyProjectilePass => e.B == holder,
            _ => false,
        };
    }

    public static TriggerContext BuildContext(TriggerEvent ev, TraitRuntime t, World world, in SimEvent e) => ev switch
    {
        TriggerEvent.Contact or TriggerEvent.AllyCollision =>
            t.Context(world, position: e.Position, direction: e.Direction, target: e.B, strength: e.Amount, eventId: e.Id),
        TriggerEvent.WallHit =>
            t.Context(world, position: e.Position, direction: e.Direction, eventId: e.Id),
        TriggerEvent.Damaged =>
            t.Context(world, source: e.Source, position: e.Position, direction: e.Direction,
                target: e.B is { Alive: true } b && b.IsEnemyOf(t.Holder) ? b : null, strength: e.Amount, eventId: e.Id),
        TriggerEvent.Kill =>
            t.Context(world, position: e.A.Body.Position, eventId: e.Id),
        TriggerEvent.AllyWallHit =>
            t.Context(world, source: e.A, position: e.Position, direction: e.Direction, eventId: e.Id),
        TriggerEvent.AllyProjectilePass =>
            t.Context(world, source: e.A, position: e.Position, direction: e.Direction, eventId: e.Id),
        _ => t.Context(world, eventId: e.Id),
    };
}
