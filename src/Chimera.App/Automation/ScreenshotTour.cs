using System.Numerics;
using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.App.Presenters;
using Chimera.Core.Scenarios;
using Chimera.Core.Tuning;
using Raylib_cs;

namespace Chimera.App.Automation;

/// <summary>
/// Scripted walkthrough used by the verify skill: drives the real screens through injected intents and
/// saves screenshots, then exits. No human input required.
/// </summary>
public sealed class ScreenshotTour(string outputDir)
{
    private readonly List<Func<ChimeraApp, bool>> _steps = [];
    private int _step;

    public bool Finished => _step >= _steps.Count;
    public List<string> Log { get; } = [];

    public ScreenshotTour Build()
    {
        Directory.CreateDirectory(outputDir);
        Wait(30); Shot("01-hub");
        Do(app =>
        {
            var f = app.Services.Fusion;
            f.RefA = MonsterRef.Species("minotaur"); f.ParentA = app.Services.Collection.Instantiate(f.RefA);
            f.RefB = MonsterRef.Species("totem_shaman"); f.ParentB = app.Services.Collection.Instantiate(f.RefB);
            f.Seed = 2026;
            f.Parameters = f.Parameters with { DegreesOfControl = 2, Controls = [new(f.ParentA!.Id, f.ParentA.AllGenomes.First(g => g.Id == "charge").Uid, true)] };
            app.Router.Push(ScreenId.Mixer);
        });
        Wait(30); Shot("02-mixer");
        Inject<MixerVm, MixerIntent>(new MixerIntent.Fuse());
        Wait(6); Shot("03-mixer-fusing");
        Until(app => app.Router.CurrentId == ScreenId.FusionResults, 60 * 60);
        Wait(30); Shot("04-results");
        Inject<FusionResultsVm, ResultsIntent>(new ResultsIntent.ToggleAll());
        Do(app => Inject(app, new ResultsIntent.Inspect(app.Services.Fusion.Result!.Alternatives[0].Index)));
        Wait(20); Shot("05-results-all");
        Inject<FusionResultsVm, ResultsIntent>(new ResultsIntent.ToggleAll());
        Do(app => Inject(app, new ResultsIntent.Adopt(app.Services.Fusion.Result!.Alternatives[0].Index)));
        Wait(10);
        Do(app => Inject(app, new ResultsIntent.Test(app.Services.Fusion.Result!.Alternatives[0].Index)));
        Wait(20);
        Inject<ArenaSetupVm, ArenaSetupIntent>(new ArenaSetupIntent.Preset("squad"));
        Wait(20); Shot("06-arena-setup");
        Inject<ArenaSetupVm, ArenaSetupIntent>(new ArenaSetupIntent.Start());
        Wait(240);
        Inject<ArenaVm, ArenaIntent>(new ArenaIntent.Follow(1));
        Wait(90); Shot("07-arena");
        Inject<ArenaVm, ArenaIntent>(new ArenaIntent.SetSpeed(8));
        Until(app => app.Services.Arena.World?.Finished == true, 60 * 40);
        Wait(20); Shot("08-arena-stats");
        Do(app =>
        {
            app.Router.Back();
            var setup = new ArenaSetup { Title = "Loop guard demo: Ouroboros vs Swordling", TimeLimit = 30 };
            setup.Slots.Add(new ArenaSetup.Slot(app.Services.Content.GetSpecies("ouroboros").CreateCopy(), 0));
            setup.Slots.Add(new ArenaSetup.Slot(app.Services.Content.GetSpecies("swordling").CreateCopy(), 1));
            app.Services.Arena.Setup = setup;
            app.Services.Arena.ScenarioId = null;
        });
        Wait(5);
        Inject<ArenaSetupVm, ArenaSetupIntent>(new ArenaSetupIntent.Start());
        Wait(300); Shot("09-loop-guard");
        Do(app => { for (var i = 0; i < 4; i++) app.Router.Back(); });
        Wait(20); Shot("10-hub-after-adopt");

        // Balance profiles (FB-14, FB-19): create, edit with real mouse input, break and fix, run two batches, compare.
        Do(app => app.Router.Push(ScreenId.Profiles));
        Wait(10);
        Profiles(new ProfilesIntent.New(), new ProfilesIntent.Rename("Glass cannons"), new ProfilesIntent.Describe("Lower health and stronger contact hits"),
            new ProfilesIntent.TypeValue("sim.defaultHp", "40"), new ProfilesIntent.TypeValue("sim.bodyContactDamage", "3"),
            new ProfilesIntent.SetFusions(10), new ProfilesIntent.SetRuns(2), new ProfilesIntent.Activate());
        Hover(700, 240); Wait(40); Shot("11-profiles-tooltip");
        Drag(700, 240, 760); Wait(5); Shot("11b-profiles-dragged");
        Profiles(new ProfilesIntent.Undo(), new ProfilesIntent.TypeValue("sim.arenaWidthM", "2"));
        Wait(5); Shot("11c-profiles-refused");
        Profiles(new ProfilesIntent.TypeValue("sim.defaultRadiusM", "4"));
        Wait(5); Shot("11d-profiles-problem");
        Profiles(new ProfilesIntent.Reset(["sim.defaultRadiusM"]), new ProfilesIntent.SetCategory((int)TuneCategory.Fusion),
            new ProfilesIntent.TypeValue("fusion.valueVariationMin", "70%"), new ProfilesIntent.TypeValue("fusion.mutation.Low.avg", "8"));
        Wait(5); Shot("12-profiles-fusion-bands-tables");
        Profiles(new ProfilesIntent.SetCategory((int)TuneCategory.Species), new ProfilesIntent.TypeValue("species.minotaur.traits.on_damaged>charge.action", "3"));
        Wait(5); Shot("12b-profiles-species");
        Profiles(new ProfilesIntent.SetCategory((int)TuneCategory.Scenarios));
        Wait(5); Shot("12c-profiles-scenarios");
        Profiles(new ProfilesIntent.SetCategory((int)TuneCategory.Projectiles), new ProfilesIntent.TypeValue("code.volley.spreadRad", "20"));
        Wait(5); Shot("12d-profiles-code-values");
        Profiles(new ProfilesIntent.Filter("knockback"));
        Wait(5); Shot("12e-profiles-search");
        Profiles(new ProfilesIntent.Filter(""), new ProfilesIntent.ToggleOnlyChanged());
        Wait(5); Shot("12f-profiles-changed");
        Profiles(new ProfilesIntent.RunBatch());
        Wait(20); Shot("12g-profiles-running");
        Until(app => app.Services.Balance.State != BatchState.Running, 60 * 120);
        Wait(5);
        Profiles(new ProfilesIntent.Delete());
        Wait(5); Shot("12h-profiles-confirm");
        Profiles(new ProfilesIntent.AnswerDelete(false), new ProfilesIntent.OpenReport());
        Wait(20); Shot("13-report-compare");
        Hover(420, 200); Wait(40); Shot("13b-report-tooltip");
        Hover(5, 5);
        foreach (var (scroll, name) in new[] { (420, "13c-report-species"), (840, "13d-report-dots-pacing"), (10_000, "13e-report-fusion-settings") })
        {
            Do(app => app.Ui!.SetScroll("report", scroll));
            Wait(5); Shot(name);
        }
        Inject<ReportVm, ReportIntent>(new ReportIntent.SetMode(1));
        Do(app => app.Ui!.SetScroll("report", 420));
        Wait(5); Shot("13f-report-change-mode");
        // Another seed: no fair baseline exists, so the report says so and offers to run one.
        Do(app => app.Router.Back());
        Wait(5);
        Do(app => app.Services.Balance.WithBaseline = false);
        Profiles(new ProfilesIntent.RerollSeed(), new ProfilesIntent.SetFusions(0), new ProfilesIntent.RunBatch());
        Wait(5);
        Until(app => app.Services.Balance.State != BatchState.Running, 60 * 120);
        Wait(5);
        Profiles(new ProfilesIntent.OpenReport());
        Wait(10); Shot("13g-report-no-baseline");
        Do(app => Inject(app, new ReportIntent.SetBaseline(app.Services.Balance.ListRuns().First(r => r.Profile == "Default").RunId)));
        Wait(10); Shot("13h-report-unfair");
        Do(app => { app.Router.Back(); app.Router.Back(); });
        Wait(20); Shot("14-hub-active-profile");
        return this;
    }

    private void Profiles(params ProfilesIntent[] intents)
    {
        foreach (var intent in intents) Inject<ProfilesVm, ProfilesIntent>(intent);
    }

    private void Hover(float x, float y) => Do(app => app.Ui!.ScriptedMouse = (new Vector2(x, y), false));

    private void Drag(float x, float y, float toX)
    {
        Do(app => app.Ui!.ScriptedMouse = (new Vector2(x, y), true));
        Wait(3);
        Do(app => app.Ui!.ScriptedMouse = (new Vector2(toX, y), true));
        Wait(3);
        Do(app => app.Ui!.ScriptedMouse = (new Vector2(toX, y), false));
    }

    private void Wait(int frames)
    {
        var remaining = frames;
        _steps.Add(_ => --remaining <= 0);
    }

    private void Until(Func<ChimeraApp, bool> condition, int timeoutFrames)
    {
        var remaining = timeoutFrames;
        _steps.Add(app =>
        {
            if (condition(app)) return true;
            if (--remaining > 0) return false;
            Log.Add("timeout waiting for condition");
            return true;
        });
    }

    private void Do(Action<ChimeraApp> action) => _steps.Add(app => { action(app); return true; });

    private void Inject<TVm, TIntent>(TIntent intent) => Do(app => Inject(app, intent));

    private void Inject<TIntent>(ChimeraApp app, TIntent intent)
    {
        var screen = app.Router.Current;
        var method = screen?.GetType().GetMethod("Inject");
        if (method is null || !method.GetParameters()[0].ParameterType.IsInstanceOfType(intent))
        {
            Log.Add($"cannot inject {intent} into {screen?.Title}");
            return;
        }
        method.Invoke(screen, [intent]);
    }

    private void Shot(string name) => Do(_ =>
    {
        Rlgl.DrawRenderBatchActive(); // flush pending draws so the capture matches what EndDrawing shows
        var image = Raylib.LoadImageFromScreen();
        var path = Path.Combine(outputDir, name + ".png");
        Raylib.ExportImage(image, path);
        Raylib.UnloadImage(image);
        Log.Add($"saved {path}");
    });

    /// <summary>Runs the current step once per frame, after the frame has been drawn.</summary>
    public void AfterDraw(ChimeraApp app)
    {
        while (!Finished)
        {
            var done = _steps[_step](app);
            if (!done) return;
            _step++;
            return; // one step per frame keeps the script predictable
        }
    }
}
