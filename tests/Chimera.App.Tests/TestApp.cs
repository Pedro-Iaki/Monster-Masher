using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.Balance.Tests;

namespace Chimera.App.Tests;

/// <summary>The real app without a window: its services, in a folder of their own. Presenters never touch raylib.</summary>
public sealed class TestApp : IDisposable
{
    public TestApp()
    {
        Dir = TestCatalog.TempDir();
        App = Start();
    }

    public string Dir { get; }
    public ChimeraApp App { get; private set; }
    public AppServices Services => App.Services;
    public string SavePath => Path.Combine(Dir, "collection.json");
    public string RunsDir => Path.Combine(Dir, "runs");

    /// <summary>Closes and reopens the app on the same files.</summary>
    public void Restart() => App = Start();

    private ChimeraApp Start() => new(TestCatalog.Catalog, SavePath, Path.Combine(Dir, "profiles"), RunsDir);

    /// <summary>Adds the recorded runs of the test data to the app's run folder.</summary>
    public void AddRecordedRuns()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "TestData", "runs"), "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(RunsDir, Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "TestData", "runs"), file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose() => Directory.Delete(Dir, true);
}

public static class PresenterExtensions
{
    /// <summary>Handles intents like a user would send them, one frame each, and returns the next view model.</summary>
    public static TVm Send<TVm, TIntent>(this IPresenter<TVm, TIntent> presenter, params TIntent[] intents)
    {
        foreach (var intent in intents)
        {
            presenter.BuildViewModel();
            presenter.Handle(intent);
        }
        return presenter.BuildViewModel();
    }
}
