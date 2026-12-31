using Chimera.Core.Simulation.Events;

namespace Chimera.Core.Simulation.Behaviors.PreTriggers;

/// <summary>
/// Pre-triggers are a separate genome type (doc §3 "Pre-triggers"): once armed they stay armed until
/// the action happens, then reset.
/// </summary>
public abstract class PreTriggerBehavior
{
    public TraitRuntime Trait { get; internal set; } = null!;
    public bool Armed { get; protected set; }
    /// <summary>Event that armed it (-1 for time-based). Prevents one event counting twice.</summary>
    public long ArmedByEventId { get; protected set; } = -1;

    public virtual IEnumerable<EventKind> ListensTo => [];
    public virtual void Tick(World world, float dt) { }
    public virtual void OnEvent(World world, in SimEvent e) { }

    public virtual void Reset()
    {
        Armed = false;
        ArmedByEventId = -1;
    }
}

/// <summary>"After X seconds" since the last activation.</summary>
public sealed class TimerPreTrigger(double seconds) : PreTriggerBehavior
{
    private float _elapsed;

    public override void Tick(World world, float dt)
    {
        if (Armed) return;
        _elapsed += dt;
        if (_elapsed >= seconds) { Armed = true; ArmedByEventId = -1; }
    }

    public override void Reset()
    {
        base.Reset();
        _elapsed = 0;
    }
}

/// <summary>"After a contact / wall hit / damage / ally touch" with a chance.</summary>
public sealed class EventPreTrigger(TriggerEvent ev, double chancePct) : PreTriggerBehavior
{
    public override IEnumerable<EventKind> ListensTo => [EventMatch.KindOf(ev)];

    public override void OnEvent(World world, in SimEvent e)
    {
        if (Armed || !EventMatch.Matches(ev, Trait.Holder, e)) return;
        if (!world.Rng.Chance(chancePct / 100.0)) return;
        Armed = true;
        ArmedByEventId = e.Id;
    }
}
