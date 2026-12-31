using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Scenarios;
using Chimera.Core.Traits;

namespace Chimera.Core.Content;

/// <summary>Loads and validates content/*.json into a <see cref="ContentDatabase"/>.</summary>
public static class ContentLoader
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Finds the content folder next to the executable, or walking up from it (dev runs).</summary>
    public static string LocateContentDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "content");
            if (File.Exists(Path.Combine(candidate, "genomes.json"))) return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find a 'content' folder with genomes.json");
    }

    public static ContentDatabase LoadDefault() => Load(LocateContentDirectory());

    public static ContentDatabase Load(string directory) => Build(ReadSource(directory));

    /// <summary>Reads content/*.json without linking or validating it.</summary>
    public static ContentSource ReadSource(string directory)
    {
        var balance = File.Exists(Path.Combine(directory, "balance.json"))
            ? JsonSerializer.Deserialize<BalanceConfig>(File.ReadAllText(Path.Combine(directory, "balance.json")), JsonOptions) ?? new BalanceConfig()
            : new BalanceConfig();

        var genomeFile = JsonSerializer.Deserialize<GenomeFileDto>(File.ReadAllText(Path.Combine(directory, "genomes.json")), JsonOptions)
                         ?? throw new ContentException(["genomes.json is empty"]);
        var speciesFile = JsonSerializer.Deserialize<SpeciesFileDto>(File.ReadAllText(Path.Combine(directory, "species.json")), JsonOptions)
                          ?? throw new ContentException(["species.json is empty"]);
        var scenarioPath = Path.Combine(directory, "scenarios.json");
        var scenarioFile = File.Exists(scenarioPath)
            ? JsonSerializer.Deserialize<ScenarioFileDto>(File.ReadAllText(scenarioPath), JsonOptions) ?? new ScenarioFileDto()
            : new ScenarioFileDto();
        return new ContentSource { Balance = balance, Genomes = genomeFile, Species = speciesFile, Scenarios = scenarioFile };
    }

    /// <summary>Links and validates content. Throws a <see cref="ContentException"/> listing every problem.</summary>
    public static ContentDatabase Build(ContentSource source)
    {
        var problems = new List<string>();
        var balance = source.Balance;
        var definitions = new List<GenomeDefinition>();
        foreach (var dto in source.Genomes.Genomes)
        {
            try { definitions.Add(ToDefinition(dto)); }
            catch (Exception e) when (e is FormatException or ArgumentException) { problems.Add($"genome '{dto.Id}': {e.Message}"); }
        }
        if (problems.Count > 0) throw new ContentException(problems);

        GenomeCatalog catalog;
        try { catalog = new GenomeCatalog(definitions); }
        catch (InvalidOperationException e) { throw new ContentException([e.Message]); }

        var species = new List<Species>();
        foreach (var dto in source.Species.Species)
        {
            try { species.Add(ToSpecies(dto, catalog, balance)); }
            catch (Exception e) when (e is KeyNotFoundException or ArgumentException or FormatException)
            {
                problems.Add($"species '{dto.Id}': {e.Message}");
            }
        }

        var db = new ContentDatabase(catalog, species, balance, source.Scenarios.Scenarios, source.Tuning);
        problems.AddRange(ContentValidator.Validate(db));
        if (problems.Count > 0) throw new ContentException(problems);
        return db;
    }

    private static GenomeDefinition ToDefinition(GenomeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Id)) throw new ArgumentException("missing id");
        var slot = Enum.Parse<GenomeSlot>(dto.Slot, ignoreCase: true);
        var scale = dto.Scale is null ? ValueScale.Amount : Enum.Parse<ValueScale>(dto.Scale, ignoreCase: true);
        var baseValue = dto.BaseValue ?? (scale == ValueScale.None ? 1 : throw new ArgumentException("missing baseValue"));
        var isChance = dto.Tags?.Contains("chance") == true;
        return new GenomeDefinition
        {
            Id = dto.Id,
            Name = string.IsNullOrWhiteSpace(dto.Name) ? dto.Id : dto.Name,
            Description = dto.Description ?? "",
            Slot = slot,
            Scale = scale,
            BaseValue = baseValue,
            Min = dto.Min ?? (scale == ValueScale.Seconds ? baseValue * 0.05 : baseValue * 0.05),
            Max = dto.Max ?? (isChance ? 100 : baseValue * 20),
            BaseCost = dto.BaseCost,
            Drawback = dto.Drawback,
            Harmful = dto.Harmful,
            Behavior = dto.Behavior,
            Effect = dto.Effect,
            Tags = new HashSet<string>(dto.Tags ?? []),
            Family = dto.Family ?? "",
            ConflictGroup = dto.ConflictGroup,
            Opposite = dto.Opposite,
            FreeEligible = dto.FreeEligible,
            FrequencyModifier = dto.FrequencyModifier,
            Whitelist = (dto.Whitelist ?? []).Select(ListEntry.Parse).ToList(),
            Blacklist = (dto.Blacklist ?? []).Select(ListEntry.Parse).ToList(),
            Params = (dto.Params ?? new()).ToDictionary(kv => kv.Key, kv => kv.Value.ValueKind switch
            {
                JsonValueKind.Number => kv.Value.GetDouble().ToString(CultureInfo.InvariantCulture),
                JsonValueKind.String => kv.Value.GetString() ?? "",
                _ => kv.Value.GetRawText(),
            }),
        };
    }

    private static Species ToSpecies(SpeciesDto dto, GenomeCatalog catalog, BalanceConfig balance)
    {
        Genome Ref(GenomeRefDto r) => new(catalog[r.Id], r.Value);
        var bp = new MonsterBlueprint
        {
            Name = dto.Name,
            SpeciesId = dto.Id,
            Color = ParseColor(dto.Color),
            FusionDepth = 0,
            LifespanRemaining = balance.Fusion.BaseLifespan,
        };
        bp.Physicals.AddRange((dto.Physicals ?? []).Select(Ref));
        bp.Passives.AddRange((dto.Passives ?? []).Select(Ref));
        var flat = new List<Trait>();
        foreach (var t in dto.Traits ?? [])
        {
            var trait = new Trait(Ref(t.Trigger), Ref(t.Action));
            trait.PreTriggers.AddRange((t.PreTriggers ?? []).Select(Ref));
            trait.Modifiers.AddRange((t.Modifiers ?? []).Select(Ref));
            flat.Add(trait);
        }
        bp.Traits.AddRange(TraitSequence.Nest(flat));
        bp.SpeciesShares[dto.Id] = 1.0;
        bp.ReassignUids();
        return new Species
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description ?? "",
            Role = dto.Role is null ? SpeciesRole.Standard : Enum.Parse<SpeciesRole>(dto.Role, ignoreCase: true),
            Template = bp,
        };
    }

    public static uint ParseColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return 0x8899AA;
        return uint.Parse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
