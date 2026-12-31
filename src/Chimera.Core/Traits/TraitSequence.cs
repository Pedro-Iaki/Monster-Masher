namespace Chimera.Core.Traits;

/// <summary>
/// Converts a flat, ordered trait list into the nested form: each summon trait takes the next
/// traits (up to its capacity) as payload (doc §3 "Summon actions", §7 "Trait order").
/// </summary>
public static class TraitSequence
{
    public static List<Trait> Nest(IEnumerable<Trait> flat)
    {
        var result = new List<Trait>();
        var open = new Stack<Trait>(); // summons still accepting payload, innermost on top
        foreach (var trait in flat)
        {
            while (open.Count > 0 && open.Peek().Payload.Count >= open.Peek().SummonCapacity) open.Pop();
            if (open.Count > 0) open.Peek().Payload.Add(trait);
            else result.Add(trait);
            if (trait.IsSummon && trait.SummonCapacity > 0) open.Push(trait);
        }
        return result;
    }

    public static IEnumerable<Trait> Flatten(IEnumerable<Trait> nested) => nested.SelectMany(t => t.SelfAndPayload());
}
