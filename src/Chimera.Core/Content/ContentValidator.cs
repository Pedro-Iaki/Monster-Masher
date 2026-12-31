using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation.Behaviors;

namespace Chimera.Core.Content;

/// <summary>Cross-checks loaded content. Returns readable problems; empty means valid.</summary>
public static class ContentValidator
{
    public static List<string> Validate(ContentDatabase db)
    {
        var problems = new List<string>();
        var catalog = db.Genomes;
        var allTags = catalog.All.SelectMany(d => d.Tags).ToHashSet();
        var allFamilies = catalog.All.Select(d => d.Family).ToHashSet();

        foreach (var d in catalog.All)
        {
            var where = $"genome '{d.Id}'";
            if (d.Whitelist.Count > 0 && d.Blacklist.Count > 0) problems.Add($"{where}: has both a whitelist and a blacklist");
            if (d.HasValue && (d.BaseValue < d.Min || d.BaseValue > d.Max)) problems.Add($"{where}: baseValue outside [min,max]");
            if (d.IsChance && d.BaseValue > 100) problems.Add($"{where}: chance base above 100");
            if (d.Harmful && d.Slot != GenomeSlot.Action) problems.Add($"{where}: only actions can be harmful");
            if (d.FrequencyModifier && !d.Slot.IsModifier()) problems.Add($"{where}: frequencyModifier must be a modifier");
            if (d.Opposite is not null)
            {
                if (!catalog.TryGet(d.Opposite, out var o)) problems.Add($"{where}: opposite '{d.Opposite}' not found");
                else
                {
                    if (o.Opposite != d.Id) problems.Add($"{where}: opposite '{o.Id}' does not point back");
                    if (o.Slot != d.Slot) problems.Add($"{where}: opposite in a different slot");
                    if (o.ConflictGroup is null || o.ConflictGroup != d.ConflictGroup) problems.Add($"{where}: opposites must share a conflictGroup (D-010)");
                    if (o.Drawback == d.Drawback) problems.Add($"{where}: exactly one of an opposite pair must be a drawback");
                }
            }
            foreach (var e in d.Whitelist.Concat(d.Blacklist))
            {
                var ok = e.Kind switch
                {
                    MatchKind.Id => catalog.TryGet(e.Value, out _),
                    MatchKind.Tag => allTags.Contains(e.Value),
                    MatchKind.Family => allFamilies.Contains(e.Value),
                    _ => false,
                };
                if (!ok) problems.Add($"{where}: list entry '{e}' matches nothing");
            }
            var behaviorRequired = d.Slot is GenomeSlot.Trigger or GenomeSlot.PreTrigger or GenomeSlot.Action;
            if (behaviorRequired && d.Behavior is null) problems.Add($"{where}: {d.Slot} needs a behavior");
            if (d.Behavior is not null && !BehaviorRegistry.IsKnown(d.Slot, d.Behavior))
                problems.Add($"{where}: unknown behavior '{d.Behavior}' for slot {d.Slot}");
            if (d.Effect is not null && !EffectKeys.All.Contains(d.Effect))
                problems.Add($"{where}: unknown effect '{d.Effect}'");
            if (!behaviorRequired && d.Behavior is null && d.Effect is null)
                problems.Add($"{where}: needs an effect or behavior");
        }

        foreach (var s in db.Species)
        {
            var slots = db.Balance.Fusion.SlotsForDepth(0);
            foreach (var p in s.Template.Validate(slots)) problems.Add($"species '{s.Id}': {p}");
        }
        if (!db.Species.Any(s => s.Id == db.Balance.Scoring.BenchmarkSpeciesId))
            problems.Add($"benchmark species '{db.Balance.Scoring.BenchmarkSpeciesId}' missing");
        if (db.Species.Select(s => s.Id).Distinct().Count() != db.Species.Count) problems.Add("duplicate species ids");
        if (db.Balance.Fusion.Quality.Count == 0) problems.Add("balance: quality table empty");
        if (db.Scenarios.Count == 0) problems.Add("no scenarios defined");
        if (db.Scenarios.Select(s => s.Id).Distinct().Count() != db.Scenarios.Count) problems.Add("duplicate scenario ids");
        return problems;
    }
}
