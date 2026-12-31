using Chimera.App;
using Chimera.App.Automation;
using Chimera.Balance.Profiles;
using Chimera.Balance.Tuning;
using Chimera.Core.Content;
using Chimera.Core.Persistence;

string? savePath = null;
string? tourDir = null;
(int width, int height)? size = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--save" when i + 1 < args.Length: savePath = args[++i]; break;
        case "--screenshot-tour" when i + 1 < args.Length: tourDir = Path.GetFullPath(args[++i]); break;
        case "--size" when i + 1 < args.Length && args[++i].Split('x') is [var w, var h] && int.TryParse(w, out var width) && int.TryParse(h, out var height): size = (width, height); break;
        case "--help":
            Console.WriteLine("Chimera prototype\n  --save <path>              collection file (default: user data folder)\n  --screenshot-tour <dir>    scripted walkthrough that saves PNGs and exits\n  --size <width>x<height>    window size, 1200x700 or larger");
            return 0;
    }
}

TuneCatalog catalog;
try { catalog = TuneCatalog.LoadDefault(); }
catch (ContentException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

// The tour must never touch the player's real collection.
savePath ??= tourDir is not null ? Path.Combine(tourDir, "tour-collection.json") : CollectionStore.DefaultPath();
if (tourDir is not null && File.Exists(savePath)) File.Delete(savePath);

var profilesDir = Workspace.ProfilesDir();
var runsDir = Workspace.RunsDir();
if (tourDir is not null)
{
    // The tour works in its own folder and starts clean.
    profilesDir = Path.Combine(tourDir, "profiles");
    runsDir = Path.Combine(tourDir, "runs");
    foreach (var d in new[] { profilesDir, runsDir }) if (Directory.Exists(d)) Directory.Delete(d, true);
}
var app = new ChimeraApp(catalog, savePath, profilesDir, runsDir);
var tour = tourDir is null ? null : new ScreenshotTour(tourDir).Build();
app.Run(tour, size);
if (tour is not null) foreach (var line in tour.Log) Console.WriteLine(line);
return 0;
