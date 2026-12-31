namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>"Every X seconds". Internal cooldown belongs to the trigger (doc §3).</summary>
public sealed class TimerTrigger : TriggerBehavior
{
    private float _elapsed;

    public override void OnAttach(World world) => _elapsed = world.Rng.Range(0f, Interval * 0.5f);

    public override void Tick(World world, float dt)
    {
        _elapsed += dt;
        var interval = MathF.Max(0.05f, Interval);
        if (_elapsed < interval) return;
        _elapsed -= interval;
        Trait.TryFire(world, Trait.Context(world));
    }
}
