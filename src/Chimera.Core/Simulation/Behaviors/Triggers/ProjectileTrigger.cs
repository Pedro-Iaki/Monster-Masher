using Chimera.Core.Common;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>Shape of a multi-projectile volley.</summary>
[TuneGroup("volley")]
public sealed class VolleyTuning
{
    [Tune("Multishot spread", TuneCategory.Projectiles, Max = Math.PI, NormalMax = Math.PI / 4, Unit = "°", DisplayScale = TuneAttribute.Degrees, Editor = TuneEditor.Angle,
        Help = "Angle between neighboring projectiles of a Multishot volley. 0 = all on the same line.")]
    public float SpreadRad { get; init; } = 0.18f;
}

/// <summary>
/// Projectile trigger (doc §3 "Projectile trigger"): fires every X seconds; the action happens when the
/// projectile's condition is met (enemy impact by default; wall / timed / friendly via modifiers).
/// </summary>
public sealed class ProjectileTrigger : TriggerBehavior
{
    private float _timer;

    /// <summary>Timed projectiles fly through enemies instead of hitting them.</summary>
    public bool IgnoresImpacts => P.ProjTimed;

    public override IEnumerable<EventKind> ListensTo => [EventKind.ProjectileImpact, EventKind.ProjectileWall, EventKind.ProjectileExpired];

    public override void OnAttach(World world) => _timer = Interval * world.Rng.Range(0.3f, 0.8f);

    public override void Tick(World world, float dt)
    {
        _timer -= dt;
        if (_timer > 0) return;
        _timer += MathF.Max(0.1f, Interval);
        Fire(world);
    }

    private void Fire(World world)
    {
        var holder = Trait.Holder;
        var b = world.Balance;
        var dir = holder.Body.Direction;
        var mods = world.Modifiers;
        if (P.ProjAim && world.NearestEnemy(holder, float.MaxValue) is { } target)
        {
            dir = MathUtil.SafeNormalize(target.Body.Position - holder.Body.Position, dir);
            if (mods.AimSpreadDeg > 0)
            {
                var spreadRad = mods.AimSpreadDeg * MathF.PI / 180f;
                dir = MathUtil.Rotate(dir, world.Rng.Range(-spreadRad, spreadRad));
            }
        }
        var speed = MathUtil.M(b.ProjectileSpeedM) * mods.ProjectileSpeedMult;
        var lifetime = MathUtil.M(b.ProjectileRangeM) * P.ProjRangeMult * mods.TriggerRangeMult / speed;
        var count = Math.Clamp(P.ProjCount, 1, 12);
        var spread = world.Content.Tuning.Get<VolleyTuning>().SpreadRad;
        for (var i = 0; i < count && world.CanSpawn(); i++)
        {
            var offset = (i - (count - 1) / 2f) * spread;
            var d = MathUtil.Rotate(dir, offset);
            var proj = world.CreateEntity(EntityKind.Projectile, holder.Team, LaunchedPlacement.Instance, holder,
                projectile: new ProjectilePart { SpawnedBy = this, Lifetime = lifetime, PierceLeft = P.ProjPierce });
            proj.Body.Position = holder.Body.Position + d * holder.Body.Radius;
            proj.Body.Velocity = d * speed;
            proj.Body.Radius = MathUtil.M(b.ProjectileRadiusM);
            holder.Root.CombatStats!.ProjectilesFired++;
        }
    }

    public override bool OnEvent(World world, in SimEvent e)
    {
        var proj = e.A;
        if (proj.Projectile?.SpawnedBy != this) return false;
        switch (e.Kind)
        {
            case EventKind.ProjectileImpact:
            {
                var ally = e.Amount > 0;
                if (P.ProjTimed) return false; // timed projectiles fly through and burst at expiry
                if (ally && !P.ProjFriendly) return false;
                if (proj.Projectile.PierceLeft > 0) proj.Projectile.PierceLeft--;
                else proj.Alive = false;
                return Trait.TryFire(world, Trait.Context(world, source: proj, position: e.Position,
                    direction: proj.Body.Velocity, target: e.B, eventId: e.Id));
            }
            case EventKind.ProjectileWall when P.ProjWall:
                return Trait.TryFire(world, Trait.Context(world, source: proj, position: e.Position,
                    direction: proj.Body.Velocity, eventId: e.Id));
            case EventKind.ProjectileExpired when P.ProjTimed:
                return Trait.TryFire(world, Trait.Context(world, source: proj, position: e.Position,
                    direction: proj.Body.Velocity, eventId: e.Id));
            default:
                return false;
        }
    }
}
