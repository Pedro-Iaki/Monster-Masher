using System.Numerics;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation.Events;

public enum EventKind
{
    /// <summary>A touched enemy B (body contact).</summary>
    Contact,
    /// <summary>A touched ally B.</summary>
    AllyCollision,
    /// <summary>A bounced off a wall. Direction = wall normal.</summary>
    WallHit,
    /// <summary>A took damage. B = attacker root, Source = direct source. Amount = damage.</summary>
    Damaged,
    /// <summary>A died. B = killer root.</summary>
    Killed,
    /// <summary>Weapon A touched enemy B.</summary>
    WeaponTouch,
    /// <summary>Tangible weapons A and B clashed.</summary>
    WeaponClash,
    /// <summary>Trait projectile A hit B (enemy, or ally when Amount = 1).</summary>
    ProjectileImpact,
    /// <summary>Projectile A passed through ally B.</summary>
    ProjectilePass,
    /// <summary>Trait projectile A hit a wall.</summary>
    ProjectileWall,
    /// <summary>Trait projectile A reached the end of its life.</summary>
    ProjectileExpired,
}

/// <summary>Something that happened in the world during a tick. Ids are unique per world.</summary>
public readonly record struct SimEvent(
    long Id,
    EventKind Kind,
    Entity A,
    Entity? B = null,
    Entity? Source = null,
    Vector2 Position = default,
    Vector2 Direction = default,
    float Amount = 0);
