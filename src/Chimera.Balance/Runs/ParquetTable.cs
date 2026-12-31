using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Parquet.Serialization;

namespace Chimera.Balance.Runs;

/// <summary>
/// One Parquet file = one list of row records (D-048). Reading goes by column name and tolerates missing
/// columns, so it opens files from older versions and from other tools.
/// </summary>
public static class ParquetTable
{
    public static void Write<T>(string path, IEnumerable<T> rows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        using (var file = File.Create(temp)) ParquetSerializer.SerializeAsync(rows, file).GetAwaiter().GetResult();
        File.Move(temp, path, overwrite: true);
    }

    public static List<T> Read<T>(string path) => ReadColumns(path).Select(Map<T>).ToList();

    /// <summary>Rows as column name -> value, for columns no row type declares.</summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, object?>> ReadColumns(string path)
    {
        using var file = File.OpenRead(path);
        return ParquetSerializer.DeserializeUntypedAsync(file).GetAwaiter().GetResult().Data
            .Select(row => (IReadOnlyDictionary<string, object?>)row.ToDictionary(c => c.Key, c => (object?)c.Value)).ToList();
    }

    private static T Map<T>(IReadOnlyDictionary<string, object?> row)
    {
        var constructor = typeof(T).GetConstructors().MaxBy(c => c.GetParameters().Length)!;
        return (T)constructor.Invoke(constructor.GetParameters().Select(p => Value(p, typeof(T).GetProperty(p.Name!)!, row)).ToArray());
    }

    private static object? Value(ParameterInfo parameter, PropertyInfo property, IReadOnlyDictionary<string, object?> row)
    {
        var column = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
        var type = parameter.ParameterType;
        if (row.TryGetValue(column, out var value) && value is not null)
            return value is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        if (parameter.HasDefaultValue) return parameter.DefaultValue;
        if (!row.ContainsKey(column)) throw new InvalidDataException($"column '{column}' is missing");
        return type == typeof(string) ? "" : Activator.CreateInstance(type);
    }
}
