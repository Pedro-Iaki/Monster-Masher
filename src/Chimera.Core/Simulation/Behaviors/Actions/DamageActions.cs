using System.Numerics;
using Chimera.Core.Common;
using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>Pebbles and needles: trait-less hazards thrown by actions.</summary>
[TuneGroup("hazards")]
public sealed class HazardTuning
{
    [Tune("Pebble fall time", TuneCategory.Abilities, Min = 0.02, Max = 10, NormalMax = 3, Unit = "s", Band = "pebbleFuse", Part = BandPart.Low,
        Help = "Each pebble of a Pebble rain lands after a random delay in this range. Longer = easier to escape.")]
    public float PebbleFuseMinS { get; init; } = 0.35f;

    [Tune("Pebble fall time (longest)", TuneCategory.Abilities, Min = 0.02, Max = 10, NormalMax = 3, Unit = "s", Band = "pebbleFuse", Part = BandPart.High,
        Help = "Longest delay before a pebble lands.")]
    public float PebbleFuseMaxS { get; init; } = 0.9f;

    [Tune("Pebble impact area", TuneCategory.Abilities, Min = 0.05, Max = 20, NormalMax = 4, Unit = "m", Help = "Radius each pebble damages when it lands. 'Ability area size' multiplies it.")]
    public float PebbleAreaM { get; init; } = 0.9f;

    [Tune("Needle speed", TuneCategory.Projectiles, Min = 0.5, Max = 300, NormalMin = 2, NormalMax = 60, Unit = "m/s", Help = "Speed of Needle spray needles. 'All shot speeds' multiplies it.")]
    public float NeedleSpeedM { get; init; } = 16;

    [Tune("Needle size", TuneCategory.Projectiles, Min = 0.01, Max = 5, NormalMax = 1, Unit = "m", Help = "Hit radius of Needle spray needles.")]
    public float NeedleRadiusM { get; init; } = 0.15f;
}

/// <summary>Deal X damage to the context target, or the nearest enemy within range (D-013).</summary>
public sealed class StrikeAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var target = ctx.ResolveTarget(world, Range(world));
        if (target is null) return;
        var source = ctx.ResolveSource();
        Hit(world, source, target, Magnitude, KindFor(source));
        world.Observer?.OnStrike(source, target);
    }
}

/// <summary>Knockback + damage to enemies in a radius around the context position.</summary>
public sealed class ShockwaveAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var pos = ctx.ResolvePosition();
        var radius = Radius(world);
        var push = MathUtil.M((float)Definition.ParamNumber("knockback", 9)) * world.Modifiers.AbilityKnockbackMult;
        foreach (var e in world.EnemiesInRadius(ctx.Actor.Team, pos, radius))
        {
            Hit(world, ctx.Actor, e, Magnitude, DamageKind.Ability);
            if (e.Placement.PhysicsDriven)
                e.Body.Velocity += MathUtil.SafeNormalize(e.Body.Position - pos, Vector2.UnitX) * push / MathF.Max(0.3f, e.Stats.Mass);
        }
        world.Observer?.OnArea(pos, radius, AreaKind.Shockwave, ctx.Actor.Team);
    }
}

/// <summary>Rain X pebbles that land after a short delay in a radius (Minotaur's earthquake).</summary>
public sealed class PebbleRainAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var center = ctx.ResolvePosition();
        var radius = Radius(world);
        var count = Math.Clamp((int)MathF.Round(Magnitude), 1, 30);
        var damage = (float)Definition.ParamNumber("damage", 4);
        var tuning = world.Content.Tuning.Get<HazardTuning>();
        for (var i = 0; i < count && world.CanSpawn(); i++)
        {
            var offset = MathUtil.FromAngle(world.Rng.Range(0f, MathF.PI * 2)) * radius * MathF.Sqrt(world.Rng.NextFloat());
            var pebble = world.CreateEntity(EntityKind.Hazard, ctx.Actor.Team, LaunchedPlacement.Instance, ctx.Actor,
                projectile: new ProjectilePart
                {
                    DirectDamage = damage, DirectBurnDps = P.IgniteDps, DirectSlowPct = P.ChillPct,
                    Fuse = world.Rng.Range(tuning.PebbleFuseMinS, tuning.PebbleFuseMaxS), AreaRadius = MathUtil.M(tuning.PebbleAreaM) * world.Modifiers.ActionAreaMult, Lifetime = 2f,
                });
            pebble.Body.Position = world.ClampToArena(center + offset, 4);
            pebble.Body.Radius = MathUtil.M(0.3f);
        }
    }
}

/// <summary>Fire X needles radially from the actor.</summary>
public sealed class NeedleSprayAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var count = Math.Clamp((int)MathF.Round(Magnitude), 1, 32);
        var damage = (float)Definition.ParamNumber("damage", 3);
        var start = world.Rng.Range(0f, MathF.PI * 2);
        var tuning = world.Content.Tuning.Get<HazardTuning>();
        var speed = MathUtil.M(tuning.NeedleSpeedM) * world.Modifiers.ProjectileSpeedMult;
        var lifetime = MathUtil.M((float)Definition.ParamNumber("range", 6)) * P.RangeMult * world.Modifiers.ActionRangeMult / speed;
        for (var i = 0; i < count && world.CanSpawn(); i++)
        {
            var dir = MathUtil.FromAngle(start + i * MathF.PI * 2 / count);
            var needle = world.CreateEntity(EntityKind.Hazard, ctx.Actor.Team, LaunchedPlacement.Instance, ctx.Actor,
                projectile: new ProjectilePart { DirectDamage = damage, DirectBurnDps = P.IgniteDps, DirectSlowPct = P.ChillPct, Lifetime = lifetime });
            needle.Body.Position = ctx.Actor.Body.Position + dir * ctx.Actor.Body.Radius;
            needle.Body.Velocity = dir * speed;
            needle.Body.Radius = MathUtil.M(tuning.NeedleRadiusM);
        }
    }
}
