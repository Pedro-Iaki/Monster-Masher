namespace Chimera.Core.Tuning;

/// <summary>
/// Immutable set of <see cref="TuneGroupAttribute"/> instances for one content database. A class that is not in
/// the set uses the defaults written in its own source, so rules work without any registration.
/// </summary>
public sealed class TuningSet(IEnumerable<object> groups)
{
    public static readonly TuningSet Defaults = new([]);

    private readonly Dictionary<Type, object> _groups = groups.ToDictionary(g => g.GetType());

    public T Get<T>() where T : class, new() => _groups.TryGetValue(typeof(T), out var g) ? (T)g : Default<T>.Instance;

    private static class Default<T> where T : class, new()
    {
        public static readonly T Instance = new();
    }
}
