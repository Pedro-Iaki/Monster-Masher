using System.Reflection;
using Chimera.Balance.Tuning;
using Chimera.Core.Content;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Tuning;
using static Chimera.Balance.Tests.TestCatalog;

namespace Chimera.Balance.Tests;

public class TuneCatalogTests
{
    [Fact]
    public void CatalogCoversEverySourceAndSkipsLockedValues()
    {
        Assert.Equal(60, Catalog["sim.defaultHp"].Default.Number);
        Assert.Equal(TuneKind.Integer, Catalog["fusion.quality.2.offspring"].Kind);
        Assert.Equal("Level 3", Catalog["fusion.quality.2.offspring"].Row);
        foreach (var path in new[] { "fusion.mutation.Low.avg", "fusion.duplicateX.Action", "genomes.strike.baseValue", "genomes.shockwave.params.radius",
                     "species.minotaur.traits.on_damaged>charge.action", "scenarios.duel.duration", "code.damage.burnTickS", "code.report.decidedMin" })
            Assert.NotNull(Catalog.Find(path));
        Assert.Null(Catalog.Find("sim.dt"));
        foreach (var category in Enum.GetValues<TuneCategory>()) Assert.Contains(Catalog.Parameters, p => p.Category == category);
    }

    [Fact] // AC-14
    public void EveryTunableValueIsFullyDescribed()
    {
        var problems = new List<string>();
        foreach (var p in Catalog.Parameters)
        {
            void Require(bool ok, string what) { if (!ok) problems.Add($"{p.Path}: {what}"); }
            Require(p.Name.Length is > 0 and <= 40, "needs a short designer name");
            Require(p.Help.Length > 5 || p.TableHelp.Length > 5, "needs help text");
            Require(p.Location.Length > 0, "needs a location");
            if (!p.IsNumeric) continue;
            Require(double.IsFinite(p.Min) && double.IsFinite(p.Max) && p.Min < p.Max, "needs a hard range");
            Require(p.NormalMin >= p.Min && p.NormalMax <= p.Max && p.NormalMin < p.NormalMax, $"normal range {p.NormalMin}..{p.NormalMax} must be inside {p.Min}..{p.Max}");
            Require(p.Default.Number >= p.Min && p.Default.Number <= p.Max, $"default {p.Default} is outside {p.Min}..{p.Max}");
            Require(p.Step > 0, "needs a step");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryBalanceNumberIsTunableOrLocked()
    {
        var missing = new List<string>();
        void Check(Type type)
        {
            foreach (var p in type.GetProperties().Where(p => p.CanWrite))
            {
                if (type == typeof(BalanceConfig)) { Check(p.PropertyType); continue; }
                if (p.PropertyType != typeof(string) && p.GetCustomAttribute<TuneAttribute>() is null) missing.Add($"{type.Name}.{p.Name}");
            }
        }
        Check(typeof(BalanceConfig));
        foreach (var g in TuneCatalog.GroupTypes()) Check(g);
        Assert.True(missing.Count == 0, "Add [Tune] to: " + string.Join(", ", missing));
    }

    [Fact]
    public void BandsAreCompleteAndOrdered()
    {
        foreach (var band in Catalog.Parameters.Where(p => p.Band is not null).GroupBy(p => p.Band))
        {
            var parts = band.OrderBy(p => p.Part).ToList();
            Assert.Equal(parts.Count, parts.Select(p => p.Part).Distinct().Count());
            Assert.DoesNotContain(parts, p => p.Part == BandPart.None);
            for (var i = 1; i < parts.Count; i++) Assert.True(parts[i - 1].Default.Number <= parts[i].Default.Number, band.Key);
        }
    }

    [Fact] // AC-12
    public void OverridesReachEverySourceAndLeaveTheBaseAlone()
    {
        var p = Profile("All sources", ("sim.defaultHp", 45), ("fusion.baseLifespan", 9), ("genomes.strike.baseValue", 11),
            ("species.minotaur.traits.on_damaged>charge.action", 5), ("scenarios.duel.duration", 12), ("scenarios.duel.category", TuneValue.Of("Tank")),
            ("genomes.strike.freeEligible", TuneValue.Of(Catalog["genomes.strike.freeEligible"].Default.Flag != true)), ("code.damage.burnTickS", 0.25));
        var tuned = TuneOverrides.Apply(Catalog, p.Values);
        Assert.Empty(tuned.Problems);
        var (now, before) = (tuned.Content!, Catalog.Base);

        Assert.Equal((45f, 60f), (now.Balance.Sim.DefaultHp, before.Balance.Sim.DefaultHp));
        Assert.Equal(9, now.GetSpecies("minotaur").Template.LifespanRemaining);
        Assert.Equal((11d, Catalog["genomes.strike.baseValue"].Default.Number), (now.Genomes["strike"].BaseValue, before.Genomes["strike"].BaseValue));
        Assert.Equal(5, now.GetSpecies("minotaur").Template.Traits.Single(t => t.Trigger.Id == "on_damaged" && t.Action.Id == "charge").Action.Value);
        Assert.Equal(12, now.GetScenario("duel").Duration);
        Assert.Equal(Core.Scenarios.MonsterCategory.Tank, now.GetScenario("duel").Category);
        Assert.NotEqual(before.Genomes["strike"].FreeEligible, now.Genomes["strike"].FreeEligible);
        Assert.Equal((0.25f, 0.5f), (now.Tuning.Get<DamageTuning>().BurnTickS, before.Tuning.Get<DamageTuning>().BurnTickS));
    }

    [Theory] // AC-11
    [InlineData("sim.arenaWidthM", 0, "Must be")]
    [InlineData("sim.defaultRadiusM", 50, "Must be")]
    [InlineData("sim.defaultRadiusM", 5, "do not fit in the arena")]
    [InlineData("sim.defaultHp", 1e39, "Must be")]
    [InlineData("sim.defaultHp", double.NaN, "Must be")]
    [InlineData("sim.loopTicksToExclude", 0, "Must be")]
    [InlineData("fusion.valueVariationMin", 1.8, "is above")]
    public void BadValuesAreRefusedWithAReadableMessage(string path, double value, string message)
    {
        var tuned = TuneOverrides.Apply(Catalog, new Dictionary<string, TuneValue> { [path] = value });
        Assert.Null(tuned.Content);
        var problem = tuned.Blocking.First();
        Assert.Contains(message, problem.Message);
        Assert.Contains(Catalog[path].Name, problem.Message);
        Assert.DoesNotContain(path, problem.Message);
    }

    [Fact]
    public void WrongTypesAndUnknownPathsAreReported()
    {
        var tuned = TuneOverrides.Apply(Catalog, new Dictionary<string, TuneValue>
        {
            ["sim.defaultHp"] = TuneValue.Of("lots"), ["scenarios.duel.category"] = TuneValue.Of("Wizard"), ["nope.nothing"] = 1,
        });
        Assert.Null(tuned.Content);
        Assert.Equal(2, tuned.Blocking.Count());
        Assert.Contains(tuned.Problems, p => !p.Blocking && p.Path == "nope.nothing");
        Assert.NotNull(TuneOverrides.Apply(Catalog, new Dictionary<string, TuneValue> { ["nope.nothing"] = 1 }).Content);
    }

    /// <summary>Slow but complete: no single value inside its allowed range may break loading.</summary>
    [Fact]
    public void ExtremeAllowedValuesAlwaysLoadOrExplainThemselves()
    {
        foreach (var p in Catalog.Parameters.Where(p => p.IsNumeric))
            foreach (var value in new[] { p.Min, p.Max })
            {
                var tuned = TuneOverrides.Apply(Catalog, new Dictionary<string, TuneValue> { [p.Path] = value });
                Assert.True(tuned.Content is not null || tuned.Blocking.Any(), $"{p.Path} = {value}");
            }
    }

    [Theory]
    [InlineData("fusion.valueVariationMin", "90,5", 0.905)]
    [InlineData("modifiers.actionAreaMult", "x2", 2)]
    [InlineData("sim.defaultHp", "75 HP", 75)]
    [InlineData("code.report.decidedMin", "55%", 0.55)]
    public void TypedTextIsReadInDesignerUnits(string path, string text, double expected)
    {
        Assert.True(Catalog[path].TryRead(text, out var value, out var error), error);
        Assert.Equal(expected, value.Number, 6);
        Assert.True(Catalog[path].TryRead(Catalog[path].Format(value), out var again, out _));
        Assert.Equal(expected, again.Number, 6);
    }

    [Fact]
    public void EveryDefaultSurvivesFormattingAndReading()
    {
        foreach (var p in Catalog.Parameters.Where(p => p.IsNumeric && p.Check(p.Default) == TuneCheck.Ok))
        {
            Assert.True(p.TryRead(p.Format(p.Default), out var value, out var error), $"{p.Path} '{p.Format(p.Default)}': {error}");
            Assert.Equal(p.Default.Number, value.Number, 2);
        }
    }
}
