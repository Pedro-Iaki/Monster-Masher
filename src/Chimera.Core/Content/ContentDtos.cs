using System.Text.Json;
using Chimera.Core.Tuning;

namespace Chimera.Core.Content;

// Plain JSON shapes. Kept separate from the domain so content format can evolve independently.

public sealed class GenomeDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Slot { get; set; } = "";
    public string? Scale { get; set; }
    [Tune("Base value", TuneCategory.Genomes, Max = 100_000, Band = "value", Part = BandPart.Middle,
        Help = "The value the genome's cost is based on, and the value it gets when a monster does not set its own. Species set their own values: change those under Species.")]
    public double? BaseValue { get; set; }
    [Tune("Smallest value", TuneCategory.Genomes, Max = 100_000, Band = "value", Part = BandPart.Low, Help = "Values never drop below this, whatever fusion or mutation does.")]
    public double? Min { get; set; }
    [Tune("Largest value", TuneCategory.Genomes, Max = 100_000, Band = "value", Part = BandPart.High, Help = "Values never grow above this through fusion or mutation. Free genomes can exceed it.")]
    public double? Max { get; set; }
    [Tune("Cost", TuneCategory.Genomes, Max = 1000, Help = "Chimeric level cost at the base value; drawbacks subtract it. For pre-triggers it multiplies the trait's cost, and for frequency modifiers it is a weight.")]
    public double BaseCost { get; set; }
    public bool Drawback { get; set; }
    public bool Harmful { get; set; }
    public string? Behavior { get; set; }
    public string? Effect { get; set; }
    public List<string>? Tags { get; set; }
    public string? Family { get; set; }
    public string? ConflictGroup { get; set; }
    public string? Opposite { get; set; }
    [Tune("Can be a free genome", TuneCategory.Genomes, Help = "Whether this genome can be granted as a free genome: no cost, and immune to variation and mutation.")]
    public bool FreeEligible { get; set; }
    public bool FrequencyModifier { get; set; }
    public List<string>? Whitelist { get; set; }
    public List<string>? Blacklist { get; set; }
    [TuneKey("length", "Weapon length factor", TuneCategory.Genomes, Min = 0.05, Max = 10, Editor = TuneEditor.Multiplier, Help = "Multiplies the weapon length for this appearance.")]
    [TuneKey("range", "Reach", TuneCategory.Genomes, Min = 0.05, Max = 200, Unit = "m", Help = "How far the ability reaches when it has no target. 'Ability reach' multiplies it.")]
    [TuneKey("radius", "Radius", TuneCategory.Genomes, Min = 0.05, Max = 200, Unit = "m", Help = "Area radius of the ability, or body radius of the summon.")]
    [TuneKey("duration", "Duration", TuneCategory.Genomes, Min = 0.05, Max = 120, Unit = "s", Help = "How long the effect lasts.")]
    [TuneKey("damage", "Damage per hit", TuneCategory.Genomes, Max = 10_000, Unit = "HP", Help = "Damage of each pebble or needle.")]
    [TuneKey("knockback", "Push", TuneCategory.Genomes, Max = 300, Unit = "m/s", Help = "Push given to enemies in the area. 'Ability knockback' multiplies it.")]
    [TuneKey("speed", "Speed", TuneCategory.Genomes, Max = 100, Unit = "m/s", Help = "Movement speed of the summon.")]
    public Dictionary<string, JsonElement>? Params { get; set; }
}

public sealed class GenomeRefDto
{
    public string Id { get; set; } = "";
    /// <summary>Tunable per species. Name, unit and range come from the genome it refers to.</summary>
    public double? Value { get; set; }
}

public sealed class TraitDto
{
    public List<GenomeRefDto>? PreTriggers { get; set; }
    public GenomeRefDto Trigger { get; set; } = new();
    public GenomeRefDto Action { get; set; } = new();
    public List<GenomeRefDto>? Modifiers { get; set; }
}

public sealed class SpeciesDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Color { get; set; }
    public string? Role { get; set; }
    public List<GenomeRefDto>? Physicals { get; set; }
    public List<GenomeRefDto>? Passives { get; set; }
    public List<TraitDto>? Traits { get; set; }
}

public sealed class GenomeFileDto
{
    public List<GenomeDto> Genomes { get; set; } = [];
}

public sealed class SpeciesFileDto
{
    public List<SpeciesDto> Species { get; set; } = [];
}
