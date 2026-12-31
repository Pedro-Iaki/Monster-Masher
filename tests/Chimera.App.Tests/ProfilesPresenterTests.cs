using Chimera.App.Presenters;
using Chimera.Balance.Tuning;
using Chimera.Core.Tuning;
using static Chimera.App.Presenters.ProfilesIntent;

namespace Chimera.App.Tests;

public sealed class ProfilesPresenterTests : IDisposable
{
    private readonly TestApp _app = new();
    private readonly ProfilesPresenter _screen;

    public ProfilesPresenterTests()
    {
        _screen = new ProfilesPresenter(_app.Services);
        _screen.Send(new New(), new Rename("Test"));
    }

    public void Dispose() => _app.Dispose();

    private static IEnumerable<ValueVm> Values(ProfilesVm vm) => vm.Lines.SelectMany(l => l switch
    {
        ValueLine v => [v.Value],
        BandLine b => b.Parts,
        TableRowLine t => t.Cells,
        _ => (IEnumerable<ValueVm>)[],
    });

    private static ValueVm Value(ProfilesVm vm, string path) => Values(vm).Single(v => v.Param.Path == path);
    private static SetCategory Category(TuneCategory c) => new((int)c);

    [Fact]
    public void EveryValueCanBeReachedThroughItsCategoryExactlyOnce()
    {
        _screen.Send(new ToggleAdvanced());
        var seen = new List<string>();
        foreach (var c in Enum.GetValues<TuneCategory>())
        {
            var vm = _screen.Send(Category(c));
            for (var i = 0; i < Math.Max(1, vm.Items.Count); i++)
                seen.AddRange(Values(vm.Items.Count == 0 ? vm : _screen.Send(new SetItem(i))).Select(v => v.Param.Path));
        }
        Assert.Equal(_app.Services.Balance.Catalog.Parameters.Select(p => p.Path).Order(StringComparer.Ordinal), seen.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void SearchLooksEverywhereAndCategoriesEndIt()
    {
        var vm = _screen.Send(new Filter("knockback"));
        Assert.True(Values(vm).Select(v => v.Param.Category).Distinct().Count() > 3);
        Assert.DoesNotContain(vm.Categories, c => c.Selected);
        Assert.Empty(vm.Items);
        Assert.Empty(_screen.Send(new Filter("no such value")).Lines);
        vm = _screen.Send(Category(TuneCategory.Arena));
        Assert.Equal("", vm.Filter);
        Assert.All(Values(vm), v => Assert.Equal(TuneCategory.Arena, v.Param.Category));
    }

    [Fact]
    public void FiltersNarrowByChangeAndByFile()
    {
        _screen.Send(new TypeValue("sim.defaultHp", "40"), new TypeValue("code.volley.spreadRad", "20"), new TypeValue("fusion.mutation.Low.avg", "8"));
        var vm = _screen.Send(new ToggleOnlyChanged());
        Assert.Contains(Values(vm), v => v.Param.Path == "sim.defaultHp");
        Assert.All(Values(vm).Where(v => v.Param.Band is null), v => Assert.True(v.Changed));
        Assert.Equal(1, vm.Categories.Single(c => c.Name == "Combat").Changes);
        vm = _screen.Send(new SetSource((int)TuneSource.Code + 1));
        Assert.Equal(["code.volley.spreadRad"], Values(vm).Select(v => v.Param.Path));
    }

    [Fact]
    public void FilteringHidesCategoriesWithoutAMatch()
    {
        var all = Enum.GetValues<TuneCategory>().Length;
        Assert.Equal(all, _screen.BuildViewModel().Categories.Count);
        var vm = _screen.Send(new Filter("knockback"));
        Assert.Equal(Values(vm).Select(v => (int)v.Param.Category).Distinct().Order(), vm.Categories.Select(c => c.Index));
        Assert.True(vm.Categories.Count < all);
        Assert.Empty(_screen.Send(new Filter(""), new ToggleOnlyChanged()).Categories);

        // A file filter that empties the open category moves on to one that has values.
        vm = _screen.Send(Category(TuneCategory.Species), new SetSource((int)TuneSource.Code + 1));
        Assert.DoesNotContain(vm.Categories, c => c.Name == "Species");
        Assert.Single(vm.Categories, c => c.Selected);
        Assert.NotEmpty(Values(vm));
        Assert.Equal(all, _screen.Send(new SetSource(0)).Categories.Count);
    }

    [Fact]
    public void LimitsAreBandsAndRepeatedRowsAreTables()
    {
        var vm = _screen.Send(Category(TuneCategory.Fusion));
        Assert.Equal(["fusion.valueVariationMin", "fusion.valueVariationMax"],
            vm.Lines.OfType<BandLine>().Single(b => b.Name == "Inherited value variation").Parts.Select(p => p.Param.Path));
        Assert.Equal(3, vm.Lines.OfType<BandLine>().Single(b => b.Name == "Low").Parts.Count);
        var quality = vm.Lines.OfType<TableHeadLine>().First(t => t.Name == "Quality");
        Assert.Equal(quality.Columns.Count, vm.Lines.OfType<TableRowLine>().First(r => r.Name.EndsWith('1')).Cells.Count);
    }

    [Theory] // AC-12
    [InlineData("sim.arenaWidthM", "2", "Must be 8 to 200 m")]
    [InlineData("sim.defaultHp", "lots", "")]
    [InlineData("sim.defaultHp", "", "")]
    [InlineData("sim.defaultHp", "NaN", "")]
    public void BadTextIsRefusedWithAReasonAndTheValueStays(string path, string text, string reason)
    {
        var before = _app.Services.Balance.Catalog[path].Default;
        var vm = _screen.Send(new TypeValue(path, text), new JumpTo(path));
        Assert.Equal(before, Value(vm, path).Value);
        Assert.Equal(0, vm.Changes);
        var status = _screen.Send(new TypeValue(path, text)).Status;
        Assert.Contains(reason, status);
        Assert.Contains("It stays", status);
    }

    [Fact]
    public void UnusualValuesAreKeptAndMarked()
    {
        var p = _app.Services.Balance.Catalog.Parameters.First(p => p.IsNumeric && p.Band is null && p.Table is null && p.Item.Length == 0 && p.Max > p.NormalMax * 1.5 && p.Path.StartsWith("sim.", StringComparison.Ordinal) && p.Path != "sim.defaultRadiusM");
        var vm = _screen.Send(new SetValue(p.Path, p.Max), new JumpTo(p.Path));
        Assert.Equal(TuneCheck.Unusual, Value(vm, p.Path).Check);
        Assert.NotNull(Value(vm, p.Path).Note);
    }

    [Fact]
    public void ABrokenProfileKeepsTheGameRunningAndPointsAtTheCause()
    {
        _screen.Send(new Activate(), new TypeValue("sim.defaultHp", "40"));
        var working = _app.Services.Content;
        Assert.Equal(40, working.Balance.Sim.DefaultHp);

        var vm = _screen.Send(new SetValue("sim.defaultRadiusM", 4), Category(TuneCategory.Scoring));
        Assert.Same(working, _app.Services.Content);
        Assert.NotNull(vm.Batch.CannotRun);
        var problem = vm.Problems.Single(p => p.Blocking);
        Assert.True(problem.CanJump);
        vm = _screen.Send(new JumpTo(problem.Path!));
        Assert.Equal(problem.Path, vm.JumpTo);
        Assert.Contains(Values(vm), v => v.Param.Path == problem.Path);
        Assert.Null(_screen.BuildViewModel().JumpTo); // scrolls once, then leaves the user alone

        _screen.Send(new RunBatch());
        Assert.Equal(Controllers.BatchState.Idle, _app.Services.Balance.State);
        vm = _screen.Send(new Undo());
        Assert.Empty(vm.Problems);
        Assert.Equal(40, _app.Services.Content.Balance.Sim.DefaultHp);
    }

    [Fact]
    public void UndoTakesBackOneEditAtATime()
    {
        _screen.Send(new TypeValue("sim.defaultHp", "40"), new TypeValue("sim.defaultHp", "50"), new Reset(["sim.defaultHp"]));
        Assert.Equal(0, _screen.BuildViewModel().Changes);
        double Hp() => _app.Services.Balance.Profiles[1].Overrides.TryGetValue("sim.defaultHp", out var o) ? o.Value.Number : 60;
        _screen.Send(new Undo());
        Assert.Equal(50, Hp());
        _screen.Send(new Undo());
        Assert.Equal(40, Hp());
        Assert.False(_screen.Send(new Undo()).CanUndo);
        Assert.Equal(60, Hp());
    }

    [Fact]
    public void ValuesThatNoLongerExistCanBeRemoved()
    {
        var file = Directory.GetFiles(Path.Combine(_app.Dir, "profiles")).Single();
        File.WriteAllText(file, """{ "name": "Test", "overrides": { "sim.removedValue": 3, "sim.defaultHp": 40 } }""");
        _app.Restart();
        var screen = new ProfilesPresenter(_app.Services);
        var problem = Assert.Single(screen.Send(new Select("Test")).Problems);
        Assert.False(problem.Blocking);
        Assert.False(problem.CanJump);
        var vm = screen.Send(new Reset([problem.Path!]));
        Assert.Empty(vm.Problems);
        Assert.Equal(1, vm.Changes);
    }

    [Fact]
    public void DefaultIsReadOnlyAndDeletingAsksFirst()
    {
        var vm = _screen.Send(new Select("Default"), new SetValue("sim.defaultHp", 40), new Delete());
        Assert.True(vm.ReadOnly);
        Assert.Equal(0, vm.Changes);
        Assert.Null(vm.ConfirmDelete);

        Assert.Contains("Test", _screen.Send(new Select("Test"), new Delete()).ConfirmDelete);
        Assert.Contains(_screen.Send(new AnswerDelete(false)).Profiles, p => p.Name == "Test");
        vm = _screen.Send(new Delete(), new AnswerDelete(true));
        Assert.Null(vm.ConfirmDelete);
        Assert.Equal(["Default"], vm.Profiles.Select(p => p.Name));
    }

    [Fact]
    public void CopiedChangesNameTheFileThatHoldsTheDefault()
    {
        var text = _screen.Send(new TypeValue("sim.defaultHp", "40"), new CopyChanges()).Clipboard!;
        Assert.Contains("balance.json", text);
        Assert.Contains("60 -> 40", text);
        Assert.Null(_screen.BuildViewModel().Clipboard);
    }

    [Fact] // AC-11
    public void EveryValueHasATooltipThatSaysWhatItDoesAndWhereItLives()
    {
        foreach (var p in _app.Services.Balance.Catalog.Parameters)
        {
            var tip = ValueText.Tooltip(new ValueVm(p, p.Default, false, TuneCheck.Ok, null));
            Assert.True(p.Help.Length + p.TableHelp.Length > 0, p.Path);
            Assert.Contains("Default " + p.Format(p.Default), tip);
            Assert.Contains(p.Path, tip);
        }
    }
}
