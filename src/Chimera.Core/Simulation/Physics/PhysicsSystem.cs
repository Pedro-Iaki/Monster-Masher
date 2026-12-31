using System.Numerics;
using Chimera.Core.Common;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Physics;

/// <summary>What happens when two solid weapons meet (doc §3 "Clashes").</summary>
[TuneGroup("clash")]
public sealed class ClashTuning
{
    [Tune("Clash cooldown", TuneCategory.Weapons, Min = 0.02, Max = 10, NormalMax = 2, Unit = "s", Help = "Time before the same two solid weapons can clash again.")]
    public float CooldownS { get; init; } = 0.25f;

    [Tune("Even clash push", TuneCategory.Weapons, Max = 100, NormalMax = 20, Unit = "m/s", Help = "Push both owners get when weapons of the same length clash. 'Knockback on touch' adds to it.")]
    public float EvenPushM { get; init; } = 4;

    [Tune("Lost clash push", TuneCategory.Weapons, Max = 100, NormalMax = 20, Unit = "m/s", Help = "Push the owner of the shorter weapon gets when it loses a clash. The winner's 'Knockback on touch' adds to it.")]
    public float LoserPushM { get; init; } = 2;

    [Tune("Even clash tolerance", TuneCategory.Weapons, Max = 1, NormalMax = 0.5, Unit = "%", DisplayScale = TuneAttribute.Percent, Advanced = true, Help = "Weapons whose lengths differ by less than this count as the same length.")]
    public float EqualLengthTolerance { get; init; } = 0.05f;
}

/// <summary>
/// Ball-battle physics: constant-speed balls, elastic walls and collisions, weapon segments and
/// projectiles. Emits events; never executes actions directly.
/// </summary>
public sealed class PhysicsSystem(World world)
{
    private readonly List<Entity> _bodies = [];
    private readonly List<Entity> _weapons = [];
    private readonly List<Entity> _launched = [];
    private readonly ClashTuning _clash = world.Content.Tuning.Get<ClashTuning>();

    public void Integrate(float dt)
    {
        var entities = world.Entities;
        var count = entities.Count;
        var relax = world.Balance.SpeedRelaxRate;
        var steer = world.Balance.SteerRate;
        for (var i = 0; i < count; i++)
        {
            var e = entities[i];
            if (!e.Alive || !e.Placement.PhysicsDriven) continue;
            var v = e.Body.Velocity;
            var speed = v.Length();
            var target = e.TargetSpeed;
            var dir = speed > 1e-3f ? v / speed : MathUtil.FromAngle(world.Rng.Range(0f, MathF.PI * 2));
            if (e.Status.Dashing && !e.Status.DashUntilWall && e.Status.DashDirection != Vector2.Zero) dir = e.Status.DashDirection;
            else if (!e.Status.Dashing && steer > 0) dir = Steer(e, dir, steer * dt);
            speed += (target - speed) * MathF.Min(1, relax * dt);
            e.Body.Velocity = dir * speed;
            e.Body.Position += e.Body.Velocity * dt;
            e.Body.Angle += e.Stats.SpinRate * dt;
            Walls(e);
        }
        // Non-physics placements follow after movers so weapons track their owner's new position.
        count = entities.Count;
        for (var i = 0; i < count; i++)
        {
            var e = entities[i];
            if (!e.Alive || e.Placement.PhysicsDriven) continue;
            e.Placement.Update(world, e, dt);
            if (e.Kind is EntityKind.Projectile or EntityKind.Hazard && e.Projectile!.Fuse <= 0) ProjectileWalls(e);
        }
    }

    /// <summary>
    /// Gently turns a ball toward the nearest enemy (D-028). Pure elastic billiards in a rectangle settles
    /// into periodic paths that never cross; a small steer keeps fights happening while staying ball-like.
    /// </summary>
    private Vector2 Steer(Entity e, Vector2 dir, float maxTurn)
    {
        var target = world.NearestEnemy(e, float.MaxValue);
        if (target is null) return dir;
        var desired = MathUtil.AngleOf(target.Body.Position - e.Body.Position);
        var current = MathUtil.AngleOf(dir);
        var delta = Math.Clamp(MathUtil.AngleDelta(current, desired), -maxTurn, maxTurn);
        return MathUtil.FromAngle(current + delta);
    }

    private void Walls(Entity e)
    {
        var b = e.Body;
        var r = b.Radius;
        Vector2? normal = null;
        if (b.Position.X < r) { b.Position.X = r; b.Velocity.X = MathF.Abs(b.Velocity.X); normal = Vector2.UnitX; }
        else if (b.Position.X > world.Width - r) { b.Position.X = world.Width - r; b.Velocity.X = -MathF.Abs(b.Velocity.X); normal = -Vector2.UnitX; }
        if (b.Position.Y < r) { b.Position.Y = r; b.Velocity.Y = MathF.Abs(b.Velocity.Y); normal = Vector2.UnitY; }
        else if (b.Position.Y > world.Height - r) { b.Position.Y = world.Height - r; b.Velocity.Y = -MathF.Abs(b.Velocity.Y); normal = -Vector2.UnitY; }
        if (normal is not { } n) return;
        if (e.Status.Dashing)
        {
            if (e.Status.DashUntilWall) e.Status.EndDash();
            else e.Status.DashDirection = Vector2.Reflect(e.Status.DashDirection, n);
        }
        e.Bounce.OnWallBounce(world, e, n);
        world.Emit(EventKind.WallHit, e, position: b.Position - n * r, direction: n);
    }

    private void ProjectileWalls(Entity e)
    {
        var p = e.Body.Position;
        if (p.X >= 0 && p.X <= world.Width && p.Y >= 0 && p.Y <= world.Height) return;
        var n = p.X < 0 ? Vector2.UnitX : p.X > world.Width ? -Vector2.UnitX : p.Y < 0 ? Vector2.UnitY : -Vector2.UnitY;
        e.Body.Position = world.ClampToArena(p, 0);
        if (e.Projectile!.SpawnedBy is not null) world.Emit(EventKind.ProjectileWall, e, position: e.Body.Position, direction: n);
        e.Alive = false;
    }

    public void Collide(float dt)
    {
        _bodies.Clear(); _weapons.Clear(); _launched.Clear();
        foreach (var e in world.Entities)
        {
            if (!e.Alive) continue;
            if (e.IsBody) _bodies.Add(e);
            else if (e.Kind == EntityKind.Weapon) { if (!e.Weapon!.Broken && e.Owner!.Alive) _weapons.Add(e); }
            else if (e.Projectile is { Fuse: <= 0 }) _launched.Add(e);
        }
        BodyPairs();
        WeaponsVsBodies();
        WeaponClashes(dt);
        ProjectilesVsBodies();
    }

    private void BodyPairs()
    {
        var sim = world.Balance;
        for (var i = 0; i < _bodies.Count; i++)
        for (var j = i + 1; j < _bodies.Count; j++)
        {
            var a = _bodies[i];
            var b = _bodies[j];
            if (!a.Alive || !b.Alive) continue;
            var d = b.Body.Position - a.Body.Position;
            var minDist = a.Body.Radius + b.Body.Radius;
            var distSq = d.LengthSquared();
            if (distSq >= minDist * minDist) continue;
            var dist = MathF.Sqrt(distSq);
            var n = dist > 1e-4f ? d / dist : Vector2.UnitX;
            var invA = a.Placement.PhysicsDriven ? 1f / MathF.Max(0.1f, a.Stats.Mass) : 0f;
            var invB = b.Placement.PhysicsDriven ? 1f / MathF.Max(0.1f, b.Stats.Mass) : 0f;
            var invSum = invA + invB;
            if (invSum <= 0) continue;
            var overlap = minDist - dist;
            a.Body.Position -= n * overlap * (invA / invSum);
            b.Body.Position += n * overlap * (invB / invSum);
            var vn = Vector2.Dot(b.Body.Velocity - a.Body.Velocity, n);
            var impact = MathF.Abs(vn);
            if (vn < 0)
            {
                var jImpulse = -2f * vn / invSum;
                a.Body.Velocity -= n * jImpulse * invA;
                b.Body.Velocity += n * jImpulse * invB;
            }
            var contact = a.Body.Position + n * a.Body.Radius;
            if (a.IsEnemyOf(b))
            {
                world.Emit(EventKind.Contact, a, b, position: contact, direction: n, amount: impact);
                world.Emit(EventKind.Contact, b, a, position: contact, direction: -n, amount: impact);
                ContactKnockback(a, b, n);
                BodyContactDamage(a, b, sim);
                BodyContactDamage(b, a, sim);
                DashTouch(a, b);
                DashTouch(b, a);
            }
            else
            {
                world.Emit(EventKind.AllyCollision, a, b, position: contact, direction: n, amount: impact);
                world.Emit(EventKind.AllyCollision, b, a, position: contact, direction: -n, amount: impact);
            }
        }
    }

    /// <summary>Global contact knockback (FB-17): extra push apart on enemy collisions, scaled by mass.</summary>
    private void ContactKnockback(Entity a, Entity b, Vector2 n)
    {
        var k = world.Modifiers.ContactKnockback;
        if (k <= 0) return;
        var impulse = MathUtil.M(k);
        if (a.Placement.PhysicsDriven) a.Body.Velocity -= n * impulse / MathF.Max(0.3f, a.Stats.Mass);
        if (b.Placement.PhysicsDriven) b.Body.Velocity += n * impulse / MathF.Max(0.3f, b.Stats.Mass);
    }

    /// <summary>Global projectile knockback (FB-17): push along the projectile's flight.</summary>
    private void ProjectileKnockback(Entity projectile, Entity target)
    {
        var k = world.Modifiers.ProjectileKnockback;
        if (k <= 0 || !target.Placement.PhysicsDriven) return;
        var dir = MathUtil.SafeNormalize(projectile.Body.Velocity, MathUtil.SafeNormalize(target.Body.Position - projectile.Body.Position, Vector2.UnitX));
        target.Body.Velocity += dir * MathUtil.M(k) / MathF.Max(0.3f, target.Stats.Mass);
    }

    private void BodyContactDamage(Entity attacker, Entity target, Content.SimBalance sim)
    {
        if (sim.BodyContactDamage <= 0 || attacker.Kind != EntityKind.Monster) return;
        if (attacker.ContactCooldowns.ContainsKey(target.Id)) return;
        attacker.ContactCooldowns[target.Id] = sim.BodyContactCooldown;
        world.Damage.Apply(attacker, target, sim.BodyContactDamage, DamageKind.Contact);
    }

    private void DashTouch(Entity dasher, Entity target)
    {
        var s = dasher.Status;
        if (!s.Dashing || s.DashTouchDamage <= 0 || !s.DashHitIds.Add(target.Id)) return;
        world.Damage.Apply(dasher, target, s.DashTouchDamage, DamageKind.Contact);
    }

    private void WeaponsVsBodies()
    {
        foreach (var w in _weapons)
        {
            var owner = w.Owner!;
            foreach (var target in _bodies)
            {
                if (!target.Alive || !target.IsEnemyOf(w)) continue;
                var closest = MathUtil.ClosestPointOnSegment(w.Body.Position, w.Body.SegmentEnd, target.Body.Position);
                var reach = target.Body.Radius + w.Body.Thickness;
                var delta = target.Body.Position - closest;
                if (delta.LengthSquared() >= reach * reach) continue;
                var dir = MathUtil.SafeNormalize(target.Body.Position - owner.Body.Position, Vector2.UnitX);
                // The blade bats the target out of the way (ball-battle feel).
                if (target.Placement.PhysicsDriven)
                {
                    var push = MathUtil.SafeNormalize(delta, dir);
                    target.Body.Position += push * (reach - delta.Length()) * 0.5f;
                    if (Vector2.Dot(target.Body.Velocity, push) < 0) target.Body.Velocity = Vector2.Reflect(target.Body.Velocity, push);
                }
                world.Emit(EventKind.WeaponTouch, w, target, position: closest, direction: dir);
            }
        }
    }

    private void WeaponClashes(float dt)
    {
        for (var i = 0; i < _weapons.Count; i++)
        {
            var a = _weapons[i];
            var wa = a.Weapon!;
            foreach (var key in wa.ClashCooldowns.Keys.ToList())
                if ((wa.ClashCooldowns[key] -= dt) <= 0) wa.ClashCooldowns.Remove(key);
            if (!wa.Tangible) continue;
            for (var j = i + 1; j < _weapons.Count; j++)
            {
                var b = _weapons[j];
                var wb = b.Weapon!;
                if (!wb.Tangible || !a.IsEnemyOf(b) || wa.ClashCooldowns.ContainsKey(b.Id)) continue;
                if (!MathUtil.SegmentsIntersect(a.Body.Position, a.Body.SegmentEnd, b.Body.Position, b.Body.SegmentEnd,
                        a.Body.Thickness + b.Body.Thickness, out var point)) continue;
                wa.ClashCooldowns[b.Id] = _clash.CooldownS;
                ResolveClash(a, b, point);
                world.Emit(EventKind.WeaponClash, a, b, position: point);
                world.Observer?.OnClash(point);
            }
        }
    }

    /// <summary>Doc §3 "Clashes": bigger wins and the loser spins the other way; equal sizes push both aside.</summary>
    private void ResolveClash(Entity a, Entity b, Vector2 point)
    {
        var wa = a.Weapon!;
        var wb = b.Weapon!;
        var k = world.Modifiers.WeaponKnockbackMult;
        var ratio = wa.Length / MathF.Max(1, wb.Length);
        if (MathF.Abs(ratio - 1) <= _clash.EqualLengthTolerance)
        {
            Push(a.Owner!, point, MathUtil.M(_clash.EvenPushM + wb.Knockback) * k);
            Push(b.Owner!, point, MathUtil.M(_clash.EvenPushM + wa.Knockback) * k);
        }
        else
        {
            var (winner, loser) = ratio > 1 ? (a, b) : (b, a);
            loser.Weapon!.SpinDirection *= -1;
            Push(loser.Owner!, point, MathUtil.M(_clash.LoserPushM + winner.Weapon!.Knockback) * k);
        }
        Wear(a);
        Wear(b);
    }

    private static void Push(Entity owner, Vector2 from, float impulse)
    {
        if (!owner.Placement.PhysicsDriven) return;
        owner.Body.Velocity += MathUtil.SafeNormalize(owner.Body.Position - from, Vector2.UnitY) * impulse / MathF.Max(0.3f, owner.Stats.Mass);
    }

    private static void Wear(Entity weapon)
    {
        var w = weapon.Weapon!;
        if (w.MaxDurability <= 0) return;
        w.Durability--;
        if (w.Durability <= 0) w.BrokenTimer = w.ReturnCooldown;
    }

    private void ProjectilesVsBodies()
    {
        foreach (var p in _launched)
        {
            var part = p.Projectile!;
            foreach (var target in _bodies)
            {
                if (!p.Alive) break;
                if (!target.Alive || target == p.Owner || target == p.Root) continue;
                var reach = target.Body.Radius + p.Body.Radius;
                if (Vector2.DistanceSquared(target.Body.Position, p.Body.Position) >= reach * reach) continue;
                if (target.IsEnemyOf(p))
                {
                    if (!part.HitIds.Add(target.Id)) continue;
                    if (!(part.SpawnedBy?.IgnoresImpacts ?? false)) ProjectileKnockback(p, target);
                    if (part.SpawnedBy is not null)
                        world.Emit(EventKind.ProjectileImpact, p, target, position: p.Body.Position, direction: p.Body.Velocity);
                    else
                        DirectHit(p, part, target);
                }
                else if (part.PassedIds.Add(target.Id))
                {
                    world.Emit(EventKind.ProjectilePass, p, target, position: p.Body.Position, direction: p.Body.Velocity);
                    if (part.SpawnedBy is not null)
                        world.Emit(EventKind.ProjectileImpact, p, target, position: p.Body.Position, direction: p.Body.Velocity, amount: 1);
                }
            }
        }
    }

    private void DirectHit(Entity p, ProjectilePart part, Entity target)
    {
        var dealt = world.Damage.Apply(p, target, part.DirectDamage, DamageKind.Ranged);
        if (dealt > 0 && target.Alive) world.ApplyHazardRiders(target, p, part);
        if (part.PierceLeft > 0) part.PierceLeft--;
        else p.Alive = false;
    }
}
