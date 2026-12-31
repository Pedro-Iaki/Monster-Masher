using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Behaviors.Actions;
using Chimera.Core.Simulation.Behaviors.Bounce;
using Chimera.Core.Simulation.Behaviors.PreTriggers;
using Chimera.Core.Simulation.Behaviors.Triggers;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Traits;

namespace Chimera.Core.Simulation.Behaviors;

/// <summary>
/// Binds content behaviour keys to runtime classes (decision D-003). Add new behaviours here.
/// </summary>
public static class BehaviorRegistry
{
    private static readonly Dictionary<string, Func<Genome, TriggerBehavior>> Triggers = new()
    {
        ["timer"] = _ => new TimerTrigger(),
        ["event_chance"] = g => new EventChanceTrigger(EventMatch.Parse(g.Definition.ParamString("event"))),
        ["proximity"] = _ => new ProximityTrigger(),
        ["weapon"] = _ => new WeaponTrigger(),
        ["projectile"] = _ => new ProjectileTrigger(),
    };

    private static readonly Dictionary<string, Func<Genome, PreTriggerBehavior>> PreTriggers = new()
    {
        ["pre_timer"] = g => new TimerPreTrigger(g.Value),
        ["pre_event"] = g => new EventPreTrigger(EventMatch.Parse(g.Definition.ParamString("event")), g.Value),
    };

    private static readonly Dictionary<string, Func<GenomeDefinition, ActionBehavior>> Actions = new()
    {
        ["strike"] = d => new StrikeAction(d),
        ["dash"] = d => new DashAction(d),
        ["charge"] = d => new ChargeAction(d),
        ["blink"] = d => new BlinkAction(d),
        ["heal_self"] = d => new HealSelfAction(d),
        ["aura_heal"] = d => new AuraHealAction(d),
        ["aura_status"] = d => new AuraStatusAction(d),
        ["shockwave"] = d => new ShockwaveAction(d),
        ["pebble_rain"] = d => new PebbleRainAction(d),
        ["needle_spray"] = d => new NeedleSprayAction(d),
        ["shield"] = d => new ShieldAction(d),
        ["evade"] = d => new EvadeAction(d),
        ["haste_allies"] = d => new HasteAlliesAction(d),
        [Trait.SummonBehavior] = d => new SummonAction(d),
        ["self_harm"] = d => new SelfHarmAction(d),
        ["backfire"] = d => new BackfireAction(d),
        ["stumble"] = d => new StumbleAction(d),
    };

    private static readonly Dictionary<string, Func<float, BounceBehavior>> Bounces = new()
    {
        ["erratic"] = i => new ErraticBounce { Intensity = i },
        ["seeking"] = i => new SeekingBounce { Intensity = i },
        ["springy"] = i => new SpringyBounce { Intensity = i },
    };

    public static bool IsKnown(GenomeSlot slot, string key) => slot switch
    {
        GenomeSlot.Trigger => Triggers.ContainsKey(key),
        GenomeSlot.PreTrigger => PreTriggers.ContainsKey(key),
        GenomeSlot.Action => Actions.ContainsKey(key),
        GenomeSlot.Physical => Bounces.ContainsKey(key),
        _ => false,
    };

    public static BounceBehavior CreateBounce(Genome g) =>
        g.Definition.Behavior is { } key && Bounces.TryGetValue(key, out var f) ? f((float)g.Value) : ElasticBounce.Instance;

    public static TraitRuntime CreateRuntime(int id, Trait trait, Entity holder, double summonPayloadPenalty = 0)
    {
        var (tp, ap) = TraitParamsBuilder.Build(trait, summonPayloadPenalty);
        var trigger = Triggers[trait.Trigger.Definition.Behavior!](trait.Trigger);
        var pres = trait.PreTriggers.Select(p => PreTriggers[p.Definition.Behavior!](p)).ToList();
        var action = Actions[trait.Action.Definition.Behavior!](trait.Action.Definition);
        return new TraitRuntime(id, trait, holder, trigger, pres, action, tp, ap);
    }
}
