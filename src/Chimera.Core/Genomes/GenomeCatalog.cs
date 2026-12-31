namespace Chimera.Core.Genomes;

/// <summary>Immutable lookup of all genome definitions loaded from content.</summary>
public sealed class GenomeCatalog
{
    private readonly Dictionary<string, GenomeDefinition> _byId;
    private readonly List<GenomeDefinition> _ordered;

    public GenomeCatalog(IEnumerable<GenomeDefinition> definitions)
    {
        _ordered = definitions.ToList();
        _byId = new Dictionary<string, GenomeDefinition>(StringComparer.Ordinal);
        foreach (var d in _ordered)
        {
            if (!_byId.TryAdd(d.Id, d)) throw new InvalidOperationException($"Duplicate genome id '{d.Id}'");
        }
    }

    public IReadOnlyList<GenomeDefinition> All => _ordered;

    public GenomeDefinition this[string id] =>
        _byId.TryGetValue(id, out var d) ? d : throw new KeyNotFoundException($"Unknown genome '{id}'");

    public bool TryGet(string id, out GenomeDefinition definition) => _byId.TryGetValue(id, out definition!);

    public GenomeDefinition? OppositeOf(GenomeDefinition d) =>
        d.Opposite is not null && _byId.TryGetValue(d.Opposite, out var o) ? o : null;

    /// <summary>Other definitions in the same slot and family, in catalog order (deterministic).</summary>
    public IEnumerable<GenomeDefinition> FamilyMembers(GenomeDefinition d) =>
        _ordered.Where(o => o.Slot == d.Slot && o.Family == d.Family && o.Id != d.Id && !string.IsNullOrEmpty(d.Family));

    public IEnumerable<GenomeDefinition> FreeEligible => _ordered.Where(d => d.FreeEligible);
}
