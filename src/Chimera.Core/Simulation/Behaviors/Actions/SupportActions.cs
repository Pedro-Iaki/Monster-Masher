using Chimera.Core.Genomes;

namespace Chimera.Core.Simulation.Behaviors.Actions;

public sealed class HealSelfAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx) => world.Damage.Heal(ctx.Actor, ctx.Actor, Magnitude);
}

/// <summary>Heal every ally body (including self) in a radius.</summary>
public sealed class AuraHealAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var pos = ctx.ResolvePosition();
        var radius = Radius(world);
        foreach (var ally in world.AlliesInRadius(ctx.Actor.Team, pos, radius))
            world.Damage.Heal(ctx.Actor, ally, Magnitude);
        world.Observer?.OnArea(pos, radius, AreaKind.Heal, ctx.Actor.Team);
    }
}

/// <summary>Apply a status (burn, slow, stun) to enemies in a radius. Param "status".</summary>
public sealed class AuraStatusAction(GenomeDefinition d) : ActionBehavior(d)
{
    private readonly string _status = d.ParamString("status") ?? "burn";

    public override void Execute(World world, TriggerContext ctx)
    {
        var pos = ctx.ResolvePosition();
        var radius = Radius(world);
        var duration = (float)Definition.ParamNumber("duration", 3);
        foreach (var e in world.EnemiesInRadius(ctx.Actor.Team, pos, radius))
        {
            switch (_status)
            {
                case "burn": StatusEffects.Burn(e, ctx.Owner, Magnitude * ctx.Owner.Stats.DamageMult, duration); break;
                case "slow": StatusEffects.Slow(e, Magnitude, duration); break;
                case "stun": StatusEffects.Stun(e, Magnitude); break;
            }
            ApplyRiders(world, e, ctx.Owner);
        }
        var kind = _status switch { "slow" => AreaKind.Frost, "stun" => AreaKind.Stun, _ => AreaKind.Burn };
        world.Observer?.OnArea(pos, radius, kind, ctx.Actor.Team);
    }
}

/// <summary>Gain a temporary shield.</summary>
public sealed class ShieldAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var s = ctx.Actor.Status;
        var gained = MathF.Max(0, Magnitude - s.Shield); // only credit shield that was actually added
        s.Shield = MathF.Max(s.Shield, Magnitude);
        s.ShieldTime = (float)Definition.ParamNumber("duration", 4);
        ctx.Owner.CombatStats!.ShieldGiven += gained;
    }
}

/// <summary>Gain temporary dodge %.</summary>
public sealed class EvadeAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var s = ctx.Actor.Status;
        s.DodgeBuffPct = MathF.Max(s.DodgeBuffPct, MathF.Min(Magnitude, 90));
        s.DodgeBuffTime = (float)Definition.ParamNumber("duration", 2);
    }
}

/// <summary>Speed buff for allies (and self) in a radius — a social action.</summary>
public sealed class HasteAlliesAction(GenomeDefinition d) : ActionBehavior(d)
{
    public override void Execute(World world, TriggerContext ctx)
    {
        var pos = ctx.ResolvePosition();
        var radius = Radius(world);
        foreach (var ally in world.AlliesInRadius(ctx.Actor.Team, pos, radius))
            StatusEffects.Haste(ally, Magnitude, (float)Definition.ParamNumber("duration", 3));
        world.Observer?.OnArea(pos, radius, AreaKind.Haste, ctx.Actor.Team);
    }
}
