using Chimera.App.Controllers;
using Chimera.App.Presenters;
using Chimera.Balance.Batches;

namespace Chimera.App.Tests;

public sealed class ReportPresenterTests : IDisposable
{
    private readonly TestApp _app = new();
    private readonly ReportPresenter _screen;

    public ReportPresenterTests()
    {
        _app.AddRecordedRuns();
        _screen = new ReportPresenter(_app.Services);
    }

    public void Dispose() => _app.Dispose();

    private BalanceController Balance => _app.Services.Balance;
    private string Run(string profile) => Balance.ListRuns().First(r => r.Profile == profile).RunId;

    [Fact]
    public void WithoutAFairBaselineTheReportSaysSoAndAnUnfairChoiceIsExplained()
    {
        // The recorded Default run has another seed.
        var vm = _screen.Send(new ReportIntent.Show(Run("Low steer")));
        Assert.True(vm.AutomaticBaseline);
        Assert.Null(vm.BaselineTitle);
        Assert.NotEqual("", vm.NoBaselineText);
        Assert.True(vm.CanRunBaseline);
        Assert.All(vm.Figures, f => Assert.Null(f.Delta));

        vm = _screen.Send(new ReportIntent.SetBaseline(Run("Default")));
        Assert.Contains(vm.Warnings, w => w.Contains("Different seeds"));
        Assert.NotEmpty(vm.Figures);
        Assert.All(vm.Figures, f => Assert.NotNull(f.Delta));
        Assert.All(vm.Species.SelectMany(s => s.Cells.Skip(1)), c => Assert.NotNull(c!.Delta));
        Assert.Contains(vm.Settings, s => s.Name == "Homing strength");
    }

    [Fact]
    public void TheBaselineCanBeChosenReturnedAndTurnedOff()
    {
        var (shown, chosen) = (Run("Low steer"), Run("Default"));
        var vm = _screen.Send(new ReportIntent.Show(shown), new ReportIntent.SetBaseline(chosen));
        Assert.False(vm.AutomaticBaseline);
        Assert.Equal(chosen, vm.Runs.Single(r => r.IsBaseline).RunId);
        Assert.True(_screen.Send(new ReportIntent.SetBaseline(chosen)).AutomaticBaseline); // a second click takes the choice back

        // Showing the run that is the baseline must not compare it with itself.
        vm = _screen.Send(new ReportIntent.SetBaseline(chosen), new ReportIntent.Show(chosen));
        Assert.DoesNotContain(vm.Runs, r => r.IsBaseline && r.IsShown);

        vm = _screen.Send(new ReportIntent.Show(shown), new ReportIntent.SetComparing(false));
        Assert.Null(vm.BaselineTitle);
        Assert.Empty(vm.Changes);
        Assert.All(vm.Figures, f => Assert.Null(f.Delta));
    }

    [Fact]
    public void ChangeModesShowTheDifferenceInTheCells()
    {
        var vm = _screen.Send(new ReportIntent.Show(Run("Low steer")), new ReportIntent.SetBaseline(Run("Default")), new ReportIntent.SetMode(1));
        var cells = vm.Species.SelectMany(s => s.Cells.Skip(1)).ToList();
        Assert.All(cells, c => Assert.Matches(@"^([+-]\d+|0)$", c!.Text));
        vm = _screen.Send(new ReportIntent.SetMode(2));
        Assert.All(vm.Species.SelectMany(s => s.Cells.Skip(1)), c => Assert.Matches(@"^(([+-]\d+|0)%|-)$", c!.Text));
    }

    [Fact]
    public void ADamagedRunIsExplainedAndTheOthersStayReadable()
    {
        var broken = Run("Low steer");
        File.WriteAllText(Path.Combine(_app.RunsDir, broken, "fights.parquet"), "not parquet");
        var vm = _screen.Send(new ReportIntent.Show(broken));
        Assert.NotNull(vm.Error);
        Assert.Empty(vm.Figures);
        vm = _screen.Send(new ReportIntent.Show(Run("Default")));
        Assert.Null(vm.Error);
        Assert.NotEmpty(vm.Figures);
    }

    [Fact]
    public void DeletingARunAsksFirst()
    {
        var id = Run("Low steer");
        Assert.NotNull(_screen.Send(new ReportIntent.Delete(id)).ConfirmDelete);
        Assert.Contains(_screen.Send(new ReportIntent.AnswerDelete(false)).Runs, r => r.RunId == id);
        var vm = _screen.Send(new ReportIntent.Delete(id), new ReportIntent.AnswerDelete(true));
        Assert.Null(vm.ConfirmDelete);
        Assert.DoesNotContain(vm.Runs, r => r.RunId == id);
        Assert.False(Directory.Exists(Path.Combine(_app.RunsDir, id)));
    }

    [Fact]
    public void NoRunsIsAReadableState()
    {
        using var empty = new TestApp();
        var vm = new ReportPresenter(empty.Services).BuildViewModel();
        Assert.Equal("No runs yet", vm.Title);
        Assert.Null(vm.Error);
    }

    [Fact]
    public void ABatchBringsItsOwnBaseline()
    {
        var profiles = new ProfilesPresenter(_app.Services);
        Balance.Settings = new BatchSettings(Fusions: 0, RunsPerFight: 1, Seed: 77);
        profiles.Send(new ProfilesIntent.New(), new ProfilesIntent.TypeValue("sim.defaultHp", "40"), new ProfilesIntent.RunBatch());
        var limit = DateTime.UtcNow.AddMinutes(2);
        while (Balance.State == BatchState.Running && DateTime.UtcNow < limit) { Thread.Sleep(20); profiles.Update(0.02f); }
        Assert.Equal(BatchState.Idle, Balance.State);
        Assert.True(profiles.BuildViewModel().Batch.HasNewReport);

        profiles.Send(new ProfilesIntent.OpenReport());
        var vm = _screen.BuildViewModel();
        Assert.Equal("New profile", vm.Title);
        Assert.True(vm.AutomaticBaseline);
        Assert.StartsWith("compared with Default", vm.BaselineTitle);
        Assert.Empty(vm.Warnings);
        Assert.Equal(["Base health"], vm.Settings.Select(s => s.Name));
    }
}
