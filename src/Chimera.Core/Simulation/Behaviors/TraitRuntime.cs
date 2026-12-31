using Chimera.Core.Simulation.Behaviors.Actions;
using Chimera.Core.Simulation.Behaviors.PreTriggers;
using Chimera.Core.Simulation.Behaviors.Triggers;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Chimera.Core.Traits;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>
/// Runtime composition of a trait: pre-triggers + trigger + action + parameter bags.
/// Implements the pre-trigger AND sequence (doc §3 "Pre-triggers", FR-32).
/// </summary>
public sealed class TraitRuntime
{
    internal TraitRuntime(int id, Trait data, Entity holder, TriggerBehavior trigger,
        IReadOnlyList<PreTriggerBehavior> preTriggers, ActionBehavior action, TriggerParams tp, ActionParams ap)
    {
        Id = id;
        Data = data;
        Holder = holder;
        Trigger = trigger;
        PreTriggers = preTriggers;
        Action = action;
        TriggerParams = tp;
        ActionParams = ap;
        trigger.Trait = this;
        action.Trait = this;
        foreach (var p in preTriggers) p.Trait = this;
    }

    public int Id { get; }
    public Trait Data { get; }
    /// <summary>The entity that holds the trait (monster or summon).</summary>
    public Entity Holder { get; }
    /// <summary>The monster the trait belongs to.</summary>
    public Entity Owner => Holder.Root;
    public TriggerBehavior Trigger { get; }
    public IReadOnlyList<PreTriggerBehavior> PreTriggers { get; }
    public ActionBehavior Action { get; }
    public TriggerParams TriggerParams { get; }
    public ActionParams ActionParams { get; }
    public int Activations { get; internal set; }

    public IEnumerable<EventKind> ListensTo => Trigger.ListensTo.Concat(PreTriggers.SelectMany(p => p.ListensTo)).Distinct();

    public void Attach(World world) => Trigger.OnAttach(world);
    public void Detach(World world) => Trigger.OnDetach(world);

    public void Tick(World world, float dt)
    {
        if (!Holder.Alive) return;
        foreach (var p in PreTriggers) p.Tick(world, dt);
        Trigger.Tick(world, dt);
    }

    public void OnEvent(World world, in SimEvent e)
    {
        if (!Holder.Alive) return;
        // One event, one trigger: if the main trigger consumed the event it cannot also arm a pre-trigger.
        if (Trigger.OnEvent(world, e)) return;
        foreach (var p in PreTriggers)
            if (!p.Armed) p.OnEvent(world, e);
    }

    /// <summary>Fires the action if every pre-trigger is armed by a different event. Returns true if fired.</summary>
    public bool TryFire(World world, TriggerContext ctx)
    {
        if (!Holder.Alive) return false;
        foreach (var p in PreTriggers)
            if (!p.Armed || p.ArmedByEventId == ctx.EventId) return false;
        foreach (var p in PreTriggers) p.Reset();
        world.ExecuteAction(this, ctx);
        return true;
    }

    public TriggerContext Context(World world, Entity? source = null, System.Numerics.Vector2? position = null,
        System.Numerics.Vector2? direction = null, Entity? target = null, float? strength = null, long? eventId = null) => new()
    {
        Owner = Owner,
        Actor = Holder,
        Source = source,
        Position = position,
        Direction = direction,
        Target = target,
        Strength = strength,
        EventId = eventId ?? world.NewEventId(),
    };

    public override string ToString() => Data.ToString();
}
