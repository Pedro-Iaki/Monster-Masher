using System.Text.Json;
using Chimera.Balance.Tuning;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Persistence;

namespace Chimera.Balance.Profiles;

/// <summary>Saves balance profiles written by the app. Designers never edit these files by hand.</summary>
public sealed class ProfileStore(string directory)
{
    // The file a profile was loaded from: its name in the file is what counts, not the file's name.
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    public string Directory { get; } = directory;

    public List<BalanceProfile> LoadAll(TuneCatalog catalog, List<string>? warnings = null)
    {
        _files.Clear();
        var list = new List<BalanceProfile> { BalanceProfile.CreateDefault() };
        if (!System.IO.Directory.Exists(Directory)) return list;
        foreach (var file in System.IO.Directory.GetFiles(Directory, "*.json").Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(file);
            try
            {
                var p = JsonSerializer.Deserialize<BalanceProfile>(File.ReadAllText(file), ContentLoader.JsonOptions);
                if (p is null || p.IsDefault) warnings?.Add($"Skipped {name}: it has no profile name of its own.");
                else if (list.Any(x => x.Name == p.Name)) warnings?.Add($"Skipped {name}: another file already defines '{p.Name}'.");
                else
                {
                    Migrate(p, catalog);
                    _files[p.Name] = file;
                    list.Add(p);
                }
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                warnings?.Add($"Could not read profile file {name}: {e.Message}");
            }
        }
        return list;
    }

    public void Save(BalanceProfile profile)
    {
        if (profile.IsDefault) return;
        if (!_files.TryGetValue(profile.Name, out var path)) _files[profile.Name] = path = NewPath(profile.Name);
        AtomicFile.WriteAllText(path, JsonSerializer.Serialize(profile, ContentLoader.JsonOptions));
    }

    public void Delete(string name)
    {
        if (_files.Remove(name, out var path)) File.Delete(path);
    }

    public void Rename(BalanceProfile profile, string newName)
    {
        var old = profile.Name;
        profile.Name = newName;
        Save(profile); // the old file goes only once the new one exists
        Delete(old);
    }

    /// <summary>A file no other profile uses: names that differ only by case or symbols get a suffix.</summary>
    private string NewPath(string name)
    {
        var safe = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')).ToLowerInvariant();
        var path = Path.Combine(Directory, safe + ".json");
        return File.Exists(path) ? Path.Combine(Directory, $"{safe}-{(uint)StableHash.Of(name):x8}.json") : path;
    }

    /// <summary>"Homing mult" was merged into "Homing strength" (D-054): same turn speed, one value.</summary>
    private static void Migrate(BalanceProfile p, TuneCatalog catalog)
    {
        if (!p.Overrides.Remove("modifiers.homingMult", out var mult)) return;
        var strength = catalog["sim.steerRate"];
        var start = p.Overrides.TryGetValue(strength.Path, out var own) ? own.Value : strength.Default;
        p.Set(strength, start.Number * mult.Value.Number);
    }
}
