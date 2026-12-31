using System.Numerics;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>
/// Standard hidden data every trigger sends to its action (doc §7 "Trigger context").
/// Actions read what they need through the Resolve* helpers, which apply the documented defaults.
/// </summary>
public sealed class TriggerContext
{
    public required Entity Owner { get; init; }
    public required Entity Actor { get; init; }
    public Entity? Source { get; init; }
    public Vector2? Position { get; init; }
    public Vector2? Direction { get; init; }
    public Entity? Target { get; init; }
    public float? Strength { get; init; }
    public long EventId { get; init; }

    public Entity ResolveSource() => Source ?? Actor;
    public Vector2 ResolvePosition() => Position ?? Actor.Body.Position;
    public Vector2 ResolveDirection() => Direction is { } d && d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Actor.Body.Direction;
    public float ResolveStrength(World world) => Strength ?? world.Balance.DefaultStrength;

    /// <summary>Target from context, else nearest enemy to the context position within <paramref name="maxRange"/>.</summary>
    public Entity? ResolveTarget(World world, float maxRange) =>
        Target is { Alive: true } t && t.IsEnemyOf(Actor) ? t : world.NearestEnemyTo(Actor.Team, ResolvePosition(), maxRange);
}
