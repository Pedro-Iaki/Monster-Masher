namespace Chimera.Balance.Profiles;

/// <summary>Finds the project workspace: the repo root (next to Chimera.sln) or the user data folder (D-043).</summary>
public static class Workspace
{
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Chimera.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create), "ChimeraPrototype");
    }

    public static string ProfilesDir() => Path.Combine(Root(), "profiles");
    public static string RunsDir() => Path.Combine(Root(), "data", "runs");
}
