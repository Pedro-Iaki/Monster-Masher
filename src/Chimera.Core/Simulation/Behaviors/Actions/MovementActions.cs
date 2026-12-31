using Chimera.Core.Common;
using Chimera.Core.Genomes;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>Dash X meters along the context direction (optionally dealing touch damage).</summary>
public sealed class DashAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var actor = ctx.Actor;
        if (!actor.Placement.PhysicsDriven) return;
        var dir = ctx.ResolveDirection();
        var speed = MathF.Max(actor.Stats.Speed, MathUtil.M(world.Balance.DefaultSpeedM)) * (float)Definition.ParamNumber("speedMult", 3);
        var s = actor.Status;
        s.DashSpeed = speed;
        s.DashTime = MathF.Min(2f, MathUtil.M(Magnitude) / speed);
        s.DashUntilWall = false;
        s.DashTouchDamage = P.DashTouchDamage;
        s.DashHitIds.Clear();
        s.DashDirection = dir;
        actor.Body.Velocity = dir * speed;
    }
}

/// <summary>Dash until the next wall hit (Minotaur). Value = speed multiplier.</summary>
public sealed class ChargeAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var actor = ctx.Actor;
        if (!actor.Placement.PhysicsDriven) return;
        var dir = ctx.ResolveDirection();
        var speed = MathF.Max(actor.Stats.Speed, MathUtil.M(world.Balance.DefaultSpeedM)) * MathF.Max(1.2f, Magnitude);
        var s = actor.Status;
        s.DashSpeed = speed;
        s.DashTime = 3f;
        s.DashUntilWall = true;
        s.DashTouchDamage = P.DashTouchDamage;
        s.DashHitIds.Clear();
        s.DashDirection = dir;
        actor.Body.Velocity = dir * speed;
    }
}

/// <summary>Teleport X meters along the context direction.</summary>
public sealed class BlinkAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var actor = ctx.Actor;
        if (!actor.Placement.PhysicsDriven) return;
        var from = actor.Body.Position;
        var to = world.ClampToArena(from + ctx.ResolveDirection() * MathUtil.M(Magnitude), actor.Body.Radius);
        actor.Body.Position = to;
        world.Observer?.OnBlink(actor, from, to);
    }
}
