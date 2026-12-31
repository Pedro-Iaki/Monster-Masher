using Chimera.Core.Genomes;

namespace Chimera.Core.Traits;

/// <summary>
/// An active trait: [pre-triggers] -> trigger -> action (+ modifiers). Always complete (FR-03).
/// A summon trait carries the traits that follow it in generation order as its <see cref="Payload"/> (FR-06).
/// </summary>
public sealed class Trait
{
    public Trait(Genome trigger, Genome action)
    {
        if (trigger.Slot != GenomeSlot.Trigger) throw new ArgumentException($"{trigger.Id} is not a trigger");
        if (action.Slot != GenomeSlot.Action) throw new ArgumentException($"{action.Id} is not an action");
        Trigger = trigger;
        Action = action;
    }

    public List<Genome> PreTriggers { get; } = [];
    public Genome Trigger { get; private set; }
    public Genome Action { get; private set; }
    public List<Genome> Modifiers { get; } = [];

    /// <summary>Traits carried by the summoned object. Only meaningful when <see cref="IsSummon"/>.</summary>
    public List<Trait> Payload { get; } = [];

    public const string SummonBehavior = "summon";
    public const string SummonCapacityEffect = "summon_capacity";

    public bool IsSummon => Action.Definition.Behavior == SummonBehavior;

    /// <summary>How many following traits the summon carries (1 + extra vessels, D-015).</summary>
    public int SummonCapacity =>
        !IsSummon ? 0 : 1 + (int)Math.Round(Modifiers.Where(m => m.Definition.Effect == SummonCapacityEffect).Sum(m => m.Value));

    /// <summary>The parts of this trait (not including payload traits).</summary>
    public IEnumerable<Genome> Parts
    {
        get
        {
            foreach (var p in PreTriggers) yield return p;
            yield return Trigger;
            yield return Action;
            foreach (var m in Modifiers) yield return m;
        }
    }

    public int PartCount => PreTriggers.Count + 2 + Modifiers.Count;

    /// <summary>This trait followed by its payload traits, recursively, in order.</summary>
    public IEnumerable<Trait> SelfAndPayload()
    {
        yield return this;
        foreach (var p in Payload)
        foreach (var t in p.SelfAndPayload())
            yield return t;
    }

    public void ReplacePart(Genome oldPart, Genome newPart)
    {
        if (ReferenceEquals(Trigger, oldPart)) { Trigger = newPart; return; }
        if (ReferenceEquals(Action, oldPart)) { Action = newPart; return; }
        var i = PreTriggers.IndexOf(oldPart);
        if (i >= 0) { PreTriggers[i] = newPart; return; }
        i = Modifiers.IndexOf(oldPart);
        if (i >= 0) { Modifiers[i] = newPart; return; }
        throw new InvalidOperationException("Part not in trait");
    }

    /// <summary>Can <paramref name="candidate"/> join this trait without breaking lists or conflict groups?</summary>
    public bool Accepts(GenomeDefinition candidate, Genome? ignoring = null) =>
        Parts.Where(p => !ReferenceEquals(p, ignoring)).All(p => Compatibility.Compatible(candidate, p.Definition));

    /// <summary>Returns null when valid, otherwise a reason.</summary>
    public string? Validate()
    {
        var parts = Parts.ToList();
        for (var i = 0; i < parts.Count; i++)
        for (var j = i + 1; j < parts.Count; j++)
        {
            if (!Compatibility.ListsCompatible(parts[i].Definition, parts[j].Definition))
                return $"{parts[i].Id} incompatible with {parts[j].Id}";
            if (Compatibility.Conflicts(parts[i].Definition, parts[j].Definition))
                return $"{parts[i].Id} conflicts with {parts[j].Id}";
        }
        if (PreTriggers.Any(p => p.Slot != GenomeSlot.PreTrigger)) return "pre-trigger slot mismatch";
        if (Modifiers.Any(m => !m.Slot.IsModifier())) return "modifier slot mismatch";
        if (!IsSummon && Payload.Count > 0) return "payload on non-summon trait";
        if (IsSummon && Payload.Count > SummonCapacity) return "payload exceeds summon capacity";
        foreach (var p in Payload)
        {
            var r = p.Validate();
            if (r is not null) return r;
        }
        return null;
    }

    public Trait DeepClone()
    {
        var t = new Trait(Trigger.Clone(), Action.Clone());
        t.PreTriggers.AddRange(PreTriggers.Select(p => p.Clone()));
        t.Modifiers.AddRange(Modifiers.Select(m => m.Clone()));
        t.Payload.AddRange(Payload.Select(p => p.DeepClone()));
        return t;
    }

    public override string ToString()
    {
        var pre = PreTriggers.Count > 0 ? string.Join(" > ", PreTriggers) + " > " : "";
        var mods = Modifiers.Count > 0 ? " +" + string.Join(" +", Modifiers) : "";
        return $"{pre}{Trigger} -> {Action}{mods}";
    }
}
