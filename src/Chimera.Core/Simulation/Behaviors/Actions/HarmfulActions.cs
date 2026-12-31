using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Combat;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>Harmful action: damage the actor itself.</summary>
public sealed class SelfHarmAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx) =>
        world.Damage.Apply(ctx.Actor, ctx.Actor, Magnitude, DamageKind.Self);
}

/// <summary>Harmful action: damage allies around the context position (not the actor).</summary>
public sealed class BackfireAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var pos = ctx.ResolvePosition();
        var radius = Radius(world);
        foreach (var ally in world.AlliesInRadius(ctx.Actor.Team, pos, radius))
            if (ally != ctx.Actor) world.Damage.Apply(ctx.Actor, ally, Magnitude, DamageKind.Self);
        world.Observer?.OnArea(pos, radius, AreaKind.Backfire, ctx.Actor.Team);
    }
}

/// <summary>Harmful action: slow the actor.</summary>
public sealed class StumbleAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx) =>
        StatusEffects.Slow(ctx.Actor, Magnitude, (float)Definition.ParamNumber("duration", 2));
}
