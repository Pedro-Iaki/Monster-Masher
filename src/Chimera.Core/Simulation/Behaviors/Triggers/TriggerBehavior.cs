using Chimera.Core.Simulation.Events;

namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>
/// Base of the trigger family (inheritance: closed family with a shared lifecycle).
/// A trigger calls <see cref="TraitRuntime.TryFire"/> when its condition is met.
/// </summary>
public abstract class TriggerBehavior
{
    public TraitRuntime Trait { get; internal set; } = null!;
    protected TriggerParams P => Trait.TriggerParams;

    /// <summary>Effective seconds value for time-based triggers (value × interval modifiers).</summary>
    protected float Interval => (float)(P.Value * P.IntervalMult);

    public virtual IEnumerable<EventKind> ListensTo => [];
    public virtual void OnAttach(World world) { }
    public virtual void OnDetach(World world) { }
    public virtual void Tick(World world, float dt) { }

    /// <summary>Returns true when this event made the trait fire (the event is then consumed).</summary>
    public virtual bool OnEvent(World world, in SimEvent e) => false;
}
