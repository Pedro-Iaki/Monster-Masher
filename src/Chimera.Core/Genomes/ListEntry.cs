namespace Chimera.Core.Genomes;

public enum MatchKind { Id, Tag, Family }

/// <summary>
/// One whitelist/blacklist entry: <c>[scope/]kind:value</c>, e.g. <c>action/tag:dash</c> (decision D-007).
/// Scope restricts which partner slots the entry applies to; "modifier" covers both modifier slots.
/// </summary>
public sealed record ListEntry(string? Scope, MatchKind Kind, string Value)
{
    public static ListEntry Parse(string text)
    {
        string? scope = null;
        var body = text.Trim();
        var slash = body.IndexOf('/');
        if (slash >= 0)
        {
            scope = body[..slash].Trim().ToLowerInvariant();
            body = body[(slash + 1)..];
        }
        var colon = body.IndexOf(':');
        if (colon < 0) throw new FormatException($"List entry '{text}' must look like [scope/]kind:value");
        var kind = body[..colon].Trim().ToLowerInvariant() switch
        {
            "id" => MatchKind.Id,
            "tag" => MatchKind.Tag,
            "family" => MatchKind.Family,
            var k => throw new FormatException($"Unknown match kind '{k}' in '{text}'"),
        };
        if (scope is not null && scope != "any" && !KnownScopes.Contains(scope))
            throw new FormatException($"Unknown scope '{scope}' in '{text}'");
        return new ListEntry(scope == "any" ? null : scope, kind, body[(colon + 1)..].Trim());
    }

    private static readonly HashSet<string> KnownScopes =
        ["physical", "passive", "pretrigger", "trigger", "action", "modifier", "triggermodifier", "actionmodifier"];

    public bool AppliesTo(GenomeSlot partnerSlot) => Scope switch
    {
        null => true,
        "physical" => partnerSlot == GenomeSlot.Physical,
        "passive" => partnerSlot == GenomeSlot.Passive,
        "pretrigger" => partnerSlot == GenomeSlot.PreTrigger,
        "trigger" => partnerSlot == GenomeSlot.Trigger,
        "action" => partnerSlot == GenomeSlot.Action,
        "modifier" => partnerSlot.IsModifier(),
        "triggermodifier" => partnerSlot == GenomeSlot.TriggerModifier,
        "actionmodifier" => partnerSlot == GenomeSlot.ActionModifier,
        _ => false,
    };

    public bool Matches(GenomeDefinition partner) => Kind switch
    {
        MatchKind.Id => partner.Id == Value,
        MatchKind.Tag => partner.Tags.Contains(Value),
        MatchKind.Family => partner.Family == Value,
        _ => false,
    };

    public override string ToString() => $"{Scope ?? "any"}/{Kind.ToString().ToLowerInvariant()}:{Value}";
}
