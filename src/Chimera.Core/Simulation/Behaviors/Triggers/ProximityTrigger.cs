using Chimera.Core.Common;

namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>"When an entity comes within X". Fixed internal cooldown (D-014).</summary>
public sealed class ProximityTrigger : TriggerBehavior
{
    private float _cooldown;

    public override void Tick(World world, float dt)
    {
        _cooldown -= dt;
        if (_cooldown > 0) return;
        var holder = Trait.Holder;
        var enemy = world.NearestEnemy(holder, MathUtil.M((float)P.Value) * world.Modifiers.TriggerRangeMult);
        if (enemy is null) return;
        _cooldown = world.Balance.ProximityCooldown * (float)P.IntervalMult;
        // Direction points away from the approaching entity: blink/dash flee by default.
        Trait.TryFire(world, Trait.Context(world, target: enemy,
            direction: holder.Body.Position - enemy.Body.Position, position: holder.Body.Position));
    }
}
