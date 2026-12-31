using Chimera.Balance.Profiles;
using Chimera.Balance.Tuning;

namespace Chimera.Balance.Tests;

/// <summary>The real parameter catalog, built once, and shorthand for profiles.</summary>
public static class TestCatalog
{
    private static readonly Lazy<TuneCatalog> Lazy = new(TuneCatalog.LoadDefault);
    public static TuneCatalog Catalog => Lazy.Value;

    public static BalanceProfile Profile(string name, params (string path, TuneValue value)[] values)
    {
        var p = new BalanceProfile { Name = name };
        foreach (var (path, value) in values) p.Set(Catalog[path], value);
        return p;
    }

    public static string TempDir() => Directory.CreateTempSubdirectory("chimera-test").FullName;
}
