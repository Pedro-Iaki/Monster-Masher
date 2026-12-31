using Chimera.Core.Common;
using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>
/// Creates a summoned object that carries the trait's payload traits (doc §3 "Summon actions").
/// HP = share of the creator's max HP; lifetime = action value (s). Param "template": totem | imp.
/// </summary>
public sealed class SummonAction(GenomeDefinition d) : ActionBehavior(d)
{
    private readonly List<Entity> _alive = [];

    public override void Execute(World world, TriggerContext ctx)
    {
        var b = world.Balance;
        if (!world.CanSpawn() || world.CountOwned(ctx.Owner, EntityKind.Summon) >= b.MaxSummonsPerOwner) return;
        _alive.RemoveAll(e => !e.Alive);
        while (_alive.Count >= b.MaxSummonsPerTrait)
        {
            world.Kill(_alive[0], null);
            _alive.RemoveAt(0);
        }

        var template = Definition.ParamString("template") ?? "totem";
        var owner = ctx.Owner;
        var mobile = template == "imp";
        var summon = world.CreateEntity(EntityKind.Summon, owner.Team,
            mobile ? FreePlacement.Instance : StationaryPlacement.Instance, ctx.Actor,
            summon: new SummonPart { Template = template, Lifetime = Magnitude, SpawnedByTraitId = Trait.Id },
            name: $"{owner.Name}'s {template}", color: owner.Color);
        var hp = MathF.Max(5, owner.Stats.MaxHp * b.SummonHpPct * P.SummonHpMult);
        summon.Health = new Health(hp);
        summon.Stats = new StatBlock
        {
            MaxHp = hp,
            Speed = mobile ? MathUtil.M((float)Definition.ParamNumber("speed", 5)) : 0,
            Radius = MathUtil.M((float)Definition.ParamNumber("radius", 0.65)),
            Mass = mobile ? 0.6f : 1000f,
            SpinRate = owner.Stats.SpinRate,
            DamageMult = owner.Stats.DamageMult,
        };
        summon.Body.Radius = summon.Stats.Radius;
        summon.Body.Mass = summon.Stats.Mass;
        var offset = MathUtil.FromAngle(world.Rng.Range(0f, MathF.PI * 2)) * (ctx.Actor.Body.Radius + summon.Body.Radius + 4);
        summon.Body.Position = world.ClampToArena(ctx.ResolvePosition() + offset, summon.Body.Radius);
        if (mobile) summon.Body.Velocity = MathUtil.FromAngle(world.Rng.Range(0f, MathF.PI * 2)) * summon.Stats.Speed;

        foreach (var payload in Trait.Data.Payload)
            world.AttachTrait(summon, payload);

        _alive.Add(summon);
        owner.CombatStats!.Summons++;
    }
}
