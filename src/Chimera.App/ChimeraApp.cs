using Chimera.App.Automation;
using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.App.Views;
using Chimera.Balance.Profiles;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using Chimera.Core.Persistence;
using Raylib_cs;

namespace Chimera.App;

/// <summary>Composition root: wires content, controllers, presenters, views and the main loop.</summary>
public sealed class ChimeraApp
{
    private readonly ScreenRouter _router;
    private readonly AppServices _services;

    public ChimeraApp(TuneCatalog catalog, string savePath, string profilesDir, string runsDir)
    {
        _router = new ScreenRouter(CreateScreen);
        var provider = new ContentProvider(catalog);
        var balance = new BalanceController(provider, new ProfileStore(profilesDir), new RunStore(runsDir));
        _services = new AppServices(
            provider,
            new CollectionController(provider, new CollectionStore(savePath)),
            new FusionController(provider),
            new ArenaController(provider),
            balance,
            _router,
            new MonsterCardBuilder(provider));
    }

    public ScreenRouter Router => _router;
    public Ui? Ui { get; private set; }
    public AppServices Services => _services;

    private IScreen CreateScreen(ScreenId id) => id switch
    {
        ScreenId.Hub => new ScreenBase<HubVm, HubIntent>("Hub", new HubPresenter(_services), new HubView()),
        ScreenId.Mixer => new ScreenBase<MixerVm, MixerIntent>("Mixer", new MixerPresenter(_services), new MixerView()),
        ScreenId.FusionResults => new ScreenBase<FusionResultsVm, ResultsIntent>("Results", new FusionResultsPresenter(_services), new FusionResultsView()),
        ScreenId.ArenaSetup => new ScreenBase<ArenaSetupVm, ArenaSetupIntent>("Arena setup", new ArenaSetupPresenter(_services), new ArenaSetupView()),
        ScreenId.Arena => new ScreenBase<ArenaVm, ArenaIntent>("Arena", new ArenaPresenter(_services), new ArenaView()),
        ScreenId.Profiles => new ScreenBase<ProfilesVm, ProfilesIntent>("Balance profiles", new ProfilesPresenter(_services), new ProfilesView()),
        ScreenId.Report => new ScreenBase<ReportVm, ReportIntent>("Run report", new ReportPresenter(_services), new ReportView()),
        _ => throw new ArgumentOutOfRangeException(nameof(id)),
    };

    /// <param name="size">Fixed window size instead of one that fits the monitor.</param>
    public void Run(ScreenshotTour? tour = null, (int width, int height)? size = null)
    {
        Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.Msaa4xHint | ConfigFlags.VSyncHint);
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        var (width, height) = size ?? (1600, 900);
        Raylib.InitWindow(width, height, "Chimera - monster fusion prototype");
        // Fit the window to the monitor (leave room for panels/decorations on small displays).
        var monitor = Raylib.GetCurrentMonitor();
        var (mw, mh) = (Raylib.GetMonitorWidth(monitor), Raylib.GetMonitorHeight(monitor));
        if (size is null && mw > 0 && mh > 0 && (mw < 1640 || mh < 960))
        {
            Raylib.SetWindowSize(Math.Min(1600, mw - 40), Math.Min(900, mh - 110));
            Raylib.SetWindowPosition(Math.Max(0, (mw - Raylib.GetScreenWidth()) / 2), 40);
        }
        Raylib.SetWindowMinSize(1200, 700);
        Raylib.SetExitKey(KeyboardKey.Null); // Esc means "back", not "quit"
        Raylib.SetTargetFPS(60);
        using var ui = new Ui();
        Ui = ui;
        ui.LoadFont();
        _router.Push(ScreenId.Hub);
        _router.ApplyPending();

        while (!Raylib.WindowShouldClose() && !_router.QuitRequested)
        {
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Theme.Background);
            ui.BeginFrame();
            _router.Current?.Frame(ui);
            ui.EndFrame();
            tour?.AfterDraw(this);
            Raylib.EndDrawing();
            _router.ApplyPending();
            if (tour is { Finished: true }) break;
        }
        Raylib.CloseWindow();
    }
}
