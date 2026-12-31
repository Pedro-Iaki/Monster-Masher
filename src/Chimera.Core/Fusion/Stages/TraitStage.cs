using Chimera.Core.Genomes;
using Chimera.Core.Traits;

namespace Chimera.Core.Fusion.Stages;

/// <summary>
/// Builds the offspring's traits in order (doc §4 "Process" and "Integrity"). High integrity copies parent
/// traits intact; low integrity assembles new trigger/action pairs from the pool. Traits are always complete.
/// </summary>
public sealed class TraitStage : IFusionStage
{
    public string Name => "Traits";

    public void Run(OffspringDraft d)
    {
        var parentSlotTraits = d.Seeds.Count(s => !s.IsSummon);
        var pct = d.Parameters.GenomeCountPct;
        var target = pct >= 0.999 ? d.Slots : Math.Min(d.Slots, (int)Math.Round(pct * parentSlotTraits));
        if (parentSlotTraits > 0) target = Math.Max(1, target);

        // Forced cores first, then interleaved by relative position (A0, B0, A1, B1...).
        var seeds = d.Seeds.OrderByDescending(s => s.HasForcedCore).ThenBy(s => s.OrderKey).ThenBy(s => s.Parent).ToList();
        var built = 0;
        var guard = 0;
        var forcedAttempted = false;
        while (built < target && guard++ < 64)
        {
            Trait? trait = null;
            var nextSeed = seeds.FirstOrDefault(s => s.Intact);
            // A loose forced trigger/action gets one dedicated assembly attempt; afterwards integrity applies normally.
            var forcedLoose = !forcedAttempted && d.Pool.Any(p => p.Forced && !p.Used && p.Slot is GenomeSlot.Trigger or GenomeSlot.Action);
            if (forcedLoose) forcedAttempted = true;
            var copyIntact = nextSeed is not null && (nextSeed.HasForcedCore || (!forcedLoose && d.Rng.Chance(d.Parameters.Integrity)));
            if (copyIntact) trait = CopySeed(d, nextSeed!);
            trait ??= Assemble(d);
            if (trait is null && nextSeed is not null) trait = CopySeed(d, nextSeed);
            if (trait is null) break; // no valid trigger/action pair left: the trait is not created
            d.FlatTraits.Add(trait);
            if (!trait.IsSummon) built++;
        }
    }

    private static Trait? CopySeed(OffspringDraft d, TraitSeed seed)
    {
        if (!seed.Intact) return null;
        if (!Compatibility.Compatible(seed.Trigger!.Definition, seed.Action!.Definition)) return null;
        var trait = new Trait(d.Take(seed.Trigger), d.Take(seed.Action));
        var keep = 0.5 + 0.5 * d.Parameters.Integrity;
        foreach (var p in seed.PreTriggers.Where(p => !p.Used))
            if ((p.Forced || d.Rng.Chance(keep)) && trait.Accepts(p.Definition)) trait.PreTriggers.Add(d.Take(p));
        foreach (var m in seed.Modifiers.Where(m => !m.Used))
        {
            var sticky = m.Definition.Tags.Contains("appearance"); // D-016
            if ((sticky || m.Forced || d.Rng.Chance(keep)) && trait.Accepts(m.Definition)) trait.Modifiers.Add(d.Take(m));
        }
        d.Note($"inherited {(seed.Parent == 0 ? "A" : "B")} trait {trait}");
        return trait;
    }

    private static Trait? Assemble(OffspringDraft d)
    {
        var actions = Unused(d, GenomeSlot.Action);
        var triggers = Unused(d, GenomeSlot.Trigger);
        foreach (var action in actions)
        {
            var compatible = triggers.Where(t => Compatibility.Compatible(t.Definition, action.Definition)).ToList();
            if (compatible.Count == 0) continue;
            var trigger = compatible.FirstOrDefault(t => t.Forced) ?? d.Rng.Pick(compatible);
            var trait = new Trait(d.Take(trigger), d.Take(action));

            // The weapon's appearance travels with the weapon trigger (D-016).
            if (trigger.Seed is { } ts)
                foreach (var m in ts.Modifiers.Where(m => !m.Used && m.Definition.Tags.Contains("appearance") && trait.Accepts(m.Definition)))
                    trait.Modifiers.Add(d.Take(m));

            var mods = Unused(d, GenomeSlot.TriggerModifier).Concat(Unused(d, GenomeSlot.ActionModifier))
                .Where(m => trait.Accepts(m.Definition)).ToList();
            var count = d.Rng.IntInclusive(0, d.Balance.AssemblyMaxModifiers);
            foreach (var m in mods.OrderByDescending(m => m.Forced).Take(count))
                if (trait.Accepts(m.Definition)) trait.Modifiers.Add(d.Take(m));

            if (d.Rng.Chance(d.Balance.AssemblyPreTriggerChance))
            {
                var pres = Unused(d, GenomeSlot.PreTrigger).Where(p => trait.Accepts(p.Definition)).ToList();
                if (pres.Count > 0) trait.PreTriggers.Add(d.Take(d.Rng.Pick(pres)));
            }
            d.Note($"assembled trait {trait}");
            return trait;
        }
        return null;
    }

    /// <summary>Unused pool genomes of a slot, forced first, otherwise shuffled.</summary>
    private static List<PoolGenome> Unused(OffspringDraft d, GenomeSlot slot)
    {
        var list = d.Pool.Where(p => !p.Used && p.Slot == slot).ToList();
        d.Rng.Shuffle(list);
        return list.OrderByDescending(p => p.Forced).ToList();
    }
}
