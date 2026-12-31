using System.Numerics;
using Chimera.Core.Common;

namespace Chimera.Core.Simulation.Entities;

/// <summary>How an entity is placed and moved (doc §7 table "Entity / Placement").</summary>
public interface IPlacement
{
    /// <summary>True when the physics step integrates velocity and resolves collisions for this entity.</summary>
    bool PhysicsDriven { get; }
    /// <summary>True when other bodies collide with it as an obstacle.</summary>
    bool Solid { get; }
    void Update(World world, Entity self, float dt);
}

/// <summary>Monsters and roaming summons: move freely under physics.</summary>
public sealed class FreePlacement : IPlacement
{
    public static readonly FreePlacement Instance = new();
    public bool PhysicsDriven => true;
    public bool Solid => true;
    public void Update(World world, Entity self, float dt) { }
}

/// <summary>Stationary summons (totems): solid but never moved.</summary>
public sealed class StationaryPlacement : IPlacement
{
    public static readonly StationaryPlacement Instance = new();
    public bool PhysicsDriven => false;
    public bool Solid => true;
    public void Update(World world, Entity self, float dt) => self.Body.Velocity = Vector2.Zero;
}

/// <summary>Weapons: attached to the owner, rotating or aiming.</summary>
public sealed class AttachedPlacement : IPlacement
{
    public bool PhysicsDriven => false;
    public bool Solid => false;

    public void Update(World world, Entity self, float dt)
    {
        var owner = self.Owner!;
        var w = self.Weapon!;
        if (w.BrokenTimer > 0)
        {
            w.BrokenTimer = MathF.Max(0, w.BrokenTimer - dt);
            if (w.BrokenTimer <= 0) w.Durability = w.MaxDurability;
        }
        if (w.Aim)
        {
            var target = world.NearestEnemy(owner, float.MaxValue);
            if (target is not null)
            {
                var desired = MathUtil.AngleOf(target.Body.Position - owner.Body.Position);
                var delta = MathUtil.AngleDelta(self.Body.Angle, desired);
                var step = w.SpinRate * world.Modifiers.AimTurnRateMult * dt;
                self.Body.Angle += Math.Clamp(delta, -step, step);
            }
        }
        else
        {
            self.Body.Angle += w.SpinRate * w.SpinDirection * dt;
        }
        var dir = MathUtil.FromAngle(self.Body.Angle);
        self.Body.Position = owner.Body.Position + dir * (owner.Body.Radius * 0.7f);
        self.Body.SegmentEnd = owner.Body.Position + dir * (owner.Body.Radius * 0.7f + w.Length);
    }
}

/// <summary>Projectiles and hazards: fly straight until they hit, expire or land.</summary>
public sealed class LaunchedPlacement : IPlacement
{
    public static readonly LaunchedPlacement Instance = new();
    public bool PhysicsDriven => false;
    public bool Solid => false;

    public void Update(World world, Entity self, float dt)
    {
        self.Body.Position += self.Body.Velocity * dt;
        if (self.Body.Velocity.LengthSquared() > 1e-4f) self.Body.Angle = MathUtil.AngleOf(self.Body.Velocity);
    }
}
