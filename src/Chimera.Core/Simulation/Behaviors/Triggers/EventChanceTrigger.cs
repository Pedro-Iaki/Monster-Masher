using Chimera.Core.Simulation.Events;

namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>Absolute triggers: on contact, on wall hit, on damaged, social... with a % chance (doc §3 "Absolute triggers").</summary>
public sealed class EventChanceTrigger(TriggerEvent ev) : TriggerBehavior
{
    public TriggerEvent Event { get; } = ev;

    public override IEnumerable<EventKind> ListensTo => [EventMatch.KindOf(Event)];

    public override bool OnEvent(World world, in SimEvent e)
    {
        if (!EventMatch.Matches(Event, Trait.Holder, e)) return false;
        // IntervalMult > 1 (e.g. summon payload penalty) makes the trigger proportionally rarer.
        if (!world.Rng.Chance(P.Value / 100.0 / P.IntervalMult)) return false;
        return Trait.TryFire(world, EventMatch.BuildContext(Event, Trait, world, e));
    }
}
