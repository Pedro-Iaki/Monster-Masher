using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chimera.Balance.Tuning;

public enum TuneKind { Number, Integer, Toggle, Choice }

/// <summary>A tunable value: a number, an on/off value or one of several named options (FR-68).</summary>
[JsonConverter(typeof(TuneValueConverter))]
public readonly record struct TuneValue
{
    public double Number { get; private init; }
    public bool? Flag { get; private init; }
    public string? Option { get; private init; }

    public static TuneValue Of(double number) => new() { Number = number };
    public static TuneValue Of(bool flag) => new() { Flag = flag };
    public static TuneValue Of(string option) => new() { Option = option };

    public static implicit operator TuneValue(double number) => Of(number);

    public bool Matches(TuneKind kind) => kind switch
    {
        TuneKind.Toggle => Flag is not null,
        TuneKind.Choice => Option is not null,
        _ => Flag is null && Option is null,
    };

    /// <summary>Equal, ignoring floating point noise from float/double conversions.</summary>
    public bool Same(TuneValue other) =>
        Flag == other.Flag && Option == other.Option && Math.Abs(Number - other.Number) <= 1e-9 * Math.Max(1, Math.Abs(Number));

    /// <summary>Storage text (not for display): "1.5", "true", "Duelist".</summary>
    public override string ToString() => Option ?? (Flag is { } f ? (f ? "true" : "false") : Number.ToString("R", CultureInfo.InvariantCulture));

    public static TuneValue Parse(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? Of(n)
        : bool.TryParse(text, out var b) ? Of(b)
        : Of(text);
}

public sealed class TuneValueConverter : JsonConverter<TuneValue>
{
    public override TuneValue Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Number => TuneValue.Of(reader.GetDouble()),
        JsonTokenType.True or JsonTokenType.False => TuneValue.Of(reader.GetBoolean()),
        JsonTokenType.String => TuneValue.Of(reader.GetString()!),
        _ => throw new JsonException("expected a number, true/false or text"),
    };

    public override void Write(Utf8JsonWriter writer, TuneValue value, JsonSerializerOptions options)
    {
        if (value.Flag is { } f) writer.WriteBooleanValue(f);
        else if (value.Option is { } o) writer.WriteStringValue(o);
        else writer.WriteNumberValue(value.Number);
    }
}
