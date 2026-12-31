using System.Text.Json;
using System.Text.Json.Serialization;
using Chimera.Balance.Tuning;

namespace Chimera.Balance.Profiles;

/// <summary>
/// A named set of overrides on top of the shipped values (D-042). Only differing values are stored, by path
/// (e.g. <c>sim.defaultHp</c>, <c>fusion.quality.2.offspring</c>, <c>genomes.strike.baseCost</c>).
/// </summary>
public sealed class BalanceProfile
{
    public const string DefaultName = "Default";

    public string Name { get; set; } = DefaultName;
    public string Description { get; set; } = "";
    public SortedDictionary<string, ProfileOverride> Overrides { get; set; } = new(StringComparer.Ordinal);

    [JsonIgnore] public bool IsDefault => Name == DefaultName;

    /// <summary>Path -> value, as the tuning code expects it.</summary>
    [JsonIgnore] public IReadOnlyDictionary<string, TuneValue> Values => Overrides.ToDictionary(o => o.Key, o => o.Value.Value, StringComparer.Ordinal);

    public static BalanceProfile CreateDefault() => new() { Description = "The shipped values (read-only)" };

    public BalanceProfile Copy(string name) => new()
    {
        Name = name,
        Description = Description,
        Overrides = new SortedDictionary<string, ProfileOverride>(Overrides, StringComparer.Ordinal),
    };

    /// <summary>Overrides a value. A value equal to the default removes the override.</summary>
    public void Set(TuneParameter p, TuneValue value)
    {
        value = p.Clean(value);
        if (value.Same(p.Default)) Overrides.Remove(p.Path);
        else Overrides[p.Path] = new ProfileOverride(value, p.Default);
    }
}

/// <param name="Default">The shipped value when the override was made; null in files from before it was recorded.</param>
[JsonConverter(typeof(ProfileOverrideConverter))]
public sealed record ProfileOverride(TuneValue Value, TuneValue? Default = null);

/// <summary>Reads both the original format (<c>"sim.steerRate": 1</c>) and the current one (<c>{ "value": 1, "default": 2 }</c>).</summary>
public sealed class ProfileOverrideConverter : JsonConverter<ProfileOverride>
{
    public override ProfileOverride Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject) return new ProfileOverride(JsonSerializer.Deserialize<TuneValue>(ref reader, options));
        TuneValue? value = null, start = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            if (name == "value") value = JsonSerializer.Deserialize<TuneValue>(ref reader, options);
            else if (name == "default") start = JsonSerializer.Deserialize<TuneValue>(ref reader, options);
            else reader.Skip();
        }
        return new ProfileOverride(value ?? throw new JsonException("override without a value"), start);
    }

    public override void Write(Utf8JsonWriter writer, ProfileOverride o, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("value");
        JsonSerializer.Serialize(writer, o.Value, options);
        if (o.Default is { } d)
        {
            writer.WritePropertyName("default");
            JsonSerializer.Serialize(writer, d, options);
        }
        writer.WriteEndObject();
    }
}
