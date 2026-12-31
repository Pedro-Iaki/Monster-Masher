namespace Chimera.Core.Genomes;

/// <summary>
/// Whitelist/blacklist and conflict-group rules (doc §3 "Whitelists and blacklists", §7 "Compatibility").
/// </summary>
public static class Compatibility
{
    /// <summary>Does <paramref name="a"/>'s list allow <paramref name="b"/> as a partner?</summary>
    public static bool Allows(GenomeDefinition a, GenomeDefinition b)
    {
        if (a.Whitelist.Count > 0)
        {
            var applicable = a.Whitelist.Where(e => e.AppliesTo(b.Slot)).ToList();
            if (applicable.Count > 0 && !applicable.Any(e => e.Matches(b))) return false;
        }
        if (a.Blacklist.Count > 0 && a.Blacklist.Any(e => e.AppliesTo(b.Slot) && e.Matches(b))) return false;
        return true;
    }

    /// <summary>Both lists agree, and the two are not in the same conflict group.</summary>
    public static bool Compatible(GenomeDefinition a, GenomeDefinition b) =>
        Allows(a, b) && Allows(b, a) && !Conflicts(a, b);

    /// <summary>Lists only (ignores conflict groups).</summary>
    public static bool ListsCompatible(GenomeDefinition a, GenomeDefinition b) => Allows(a, b) && Allows(b, a);

    public static bool Conflicts(GenomeDefinition a, GenomeDefinition b) =>
        a.ConflictGroup is not null && a.ConflictGroup == b.ConflictGroup;

    /// <summary>Is <paramref name="candidate"/> compatible with every genome in <paramref name="partners"/>?</summary>
    public static bool CompatibleWithAll(GenomeDefinition candidate, IEnumerable<GenomeDefinition> partners) =>
        partners.All(p => Compatible(candidate, p));

    /// <summary>Free genomes take priority: any genome incompatible (by lists) with one can't appear (doc §6).</summary>
    public static bool AllowedByFree(GenomeDefinition candidate, IEnumerable<Genome> freeGenomes) =>
        freeGenomes.All(f => ListsCompatible(candidate, f.Definition) &&
                             (!candidate.Slot.IsMonsterLevel() || !Conflicts(candidate, f.Definition)));
}
