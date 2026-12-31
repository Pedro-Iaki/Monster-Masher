using System.Diagnostics;
using Chimera.Core.Common;
using Chimera.Core.Economy;
using Chimera.Core.Fusion;
using Chimera.Core.Fusion.Stages;
using Chimera.Core.Monsters;
using Chimera.Core.Persistence;
using Xunit.Abstractions;
using static Chimera.Core.Tests.TestContent;

namespace Chimera.Core.Tests;

public class FusionTests(ITestOutputHelper output)
{
    // ---------------------------------------------------------------- doc §4 duplicate table (AC-1), X = 10%

    [Fact]
    public void DuplicateLifesteal() { var g = G("lifesteal", 20); LeftoverStage.MergeSame(g, 10, 0.10); Assert.Equal(21, g.Value, 6); }

    [Fact]
    public void DuplicateTimersMergeInActivationSpace()
    {
        var g = G("timer", 3);
        LeftoverStage.MergeSame(g, 5, 0.10);
        Assert.Equal(60 / 21.2, g.Value, 4); // about every 2.8 s
    }

    [Fact]
    public void DuplicateChanceIsCapped()
    {
        var g = G("on_contact", 40);
        LeftoverStage.MergeSame(g, 20, 0.10);
        Assert.Equal(42, g.Value, 6);
        var high = G("on_contact", 95);
        LeftoverStage.MergeSame(high, 90, 0.10);
        Assert.Equal(100, high.Value, 6);
    }

    [Fact]
    public void OppositeValuesAverageThenAdd()
    {
        var kept = G("speed_down", 30);
        LeftoverStage.MergeOpposite(kept, G("speed_up", 50), 0.10, Db.Genomes);
        Assert.Equal("speed_up", kept.Id);
        Assert.Equal(15, kept.Value, 6);
    }

    // ---------------------------------------------------------------- pipeline invariants

    private static FusionRequest Request(MonsterBlueprint a, MonsterBlueprint b, ulong seed, FusionParameters? p = null) =>
        new(a, b, p ?? new FusionParameters(), seed);

    [Fact]
    public void GeneratedOffspringRespectInvariantsAcrossManyPairs()
    {
        var gen = new OffspringGenerator(Db);
        var species = Db.StandardSpecies.ToList();
        var rng = new Rng(42);
        var levels = Enum.GetValues<MutationLevel>();
        var invalid = 0;
        for (var i = 0; i < 300; i++)
        {
            var a = rng.Pick(species).CreateCopy();
            var b = rng.Pick(species).CreateCopy();
            var p = new FusionParameters
            {
                GenomeCountPct = rng.Range(0.4, 1.0),
                Integrity = rng.NextDouble(),
                Mutation = levels[rng.Int(levels.Length)],
            };
            var d = gen.Generate(Request(a, b, (ulong)i, p), i);
            if (!d.IsValid) { invalid++; output.WriteLine(string.Join("; ", d.Problems)); continue; }
            var child = d.Child;
            Assert.Equal(1, child.FusionDepth);
            Assert.True(child.SlotsUsed <= Db.Balance.Fusion.SlotsForDepth(1));
            Assert.All(child.AllTraits, t => Assert.Null(t.Validate()));
            Assert.All(child.EveryGenome, g => Assert.True(!g.Definition.IsChance || g.Value <= 100));
        }
        Assert.Equal(0, invalid);
    }

    [Fact]
    public void FullGenomeCountFillsAllSlots()
    {
        var gen = new OffspringGenerator(Db);
        var d = gen.Generate(Request(Species("totem_shaman"), Species("medic_moth"), 5,
            new FusionParameters { GenomeCountPct = 1.0, Integrity = 1.0 }), 0);
        Assert.True(d.IsValid);
        Assert.Equal(4, d.Child.AllTraits.Count(t => !t.IsSummon)); // 4 parent slot traits, 4 slots at depth 1
    }

    [Fact]
    public void HighIntegrityKeepsMinotaurDashIntact()
    {
        var gen = new OffspringGenerator(Db);
        var kept = 0;
        for (var i = 0; i < 20; i++)
        {
            var d = gen.Generate(Request(Species("minotaur"), Species("archer_imp"), 9, new FusionParameters { Integrity = 1, GenomeCountPct = 1, Mutation = MutationLevel.None }), i);
            if (d.Child.AllTraits.Any(t => t.Trigger.Id == "on_damaged" && t.Action.Id == "charge")) kept++;
        }
        Assert.Equal(20, kept);
    }

    [Fact]
    public void DegreesOfControlForceAndExclude()
    {
        var a = Species("minotaur");
        var b = Species("archer_imp");
        var charge = a.AllGenomes.First(g => g.Id == "charge");
        var frail = b.AllGenomes.First(g => g.Id == "frail");
        var p = new FusionParameters
        {
            GenomeCountPct = 0.4,
            Integrity = 0,
            DegreesOfControl = 2,
            Controls = [new ControlPick(a.Id, charge.Uid, true), new ControlPick(b.Id, frail.Uid, false)],
        };
        var gen = new OffspringGenerator(Db);
        for (var i = 0; i < 15; i++)
        {
            var d = gen.Generate(Request(a, b, 77, p), i);
            Assert.Contains(d.Child.AllGenomes, g => g.Id == "charge");
            Assert.DoesNotContain(d.Child.AllGenomes, g => g.Id == "frail");
        }
    }

    [Fact]
    public void FreeGenomesPersistStackAndBlockIncompatible()
    {
        var a = Species("blink_fox"); // has speed_up
        var b = Species("pyre_slime"); // has speed_down
        a.FreeGenomes.Add(G("vitality", 10, free: true));
        b.FreeGenomes.Add(G("vitality", 10, free: true));
        b.FreeGenomes.Add(G("speed_up", 20, free: true));
        var gen = new OffspringGenerator(Db);
        for (var i = 0; i < 10; i++)
        {
            var d = gen.Generate(Request(a, b, 3, new FusionParameters { Mutation = MutationLevel.Extreme, GenomeCountPct = 1 }), i);
            var child = d.Child;
            Assert.Contains(child.FreeGenomes, g => g.Id == "vitality" && Math.Abs(g.Value - 20) < 1e-9);
            Assert.Contains(child.FreeGenomes, g => g.Id == "speed_up" && Math.Abs(g.Value - 20) < 1e-9);
            // speed_down conflicts with the free speed_up and can never appear (doc §6 priority)
            Assert.DoesNotContain(child.AllGenomes, g => g.Id == "speed_down");
            // a regular speed_up conflicts with the free one too
            Assert.DoesNotContain(child.Physicals, g => g.Id == "speed_up");
            Assert.Equal(0, new CostCalculator(Db.Balance.Fusion).GenomeCost(child.FreeGenomes[0]));
        }
    }

    [Fact]
    public void FreeGenomeLimitIsEnforced()
    {
        var a = Species("minotaur");
        var b = Species("swordling");
        a.FreeGenomes.AddRange([G("armor", 1, true), G("regen", 1, true)]);
        b.FreeGenomes.AddRange([G("lifesteal", 5, true), G("dodge", 5, true)]);
        var d = new OffspringGenerator(Db).Generate(Request(a, b, 1), 0);
        Assert.Equal(Db.Balance.Fusion.FreeGenomeLimit, d.Child.FreeGenomes.Count);
    }

    [Theory]
    [InlineData(MutationLevel.None)]
    [InlineData(MutationLevel.Medium)]
    [InlineData(MutationLevel.Extreme)]
    public void MutationStaysWithinItsRange(MutationLevel level)
    {
        var range = Db.Balance.Fusion.MutationFor(level.ToString());
        var gen = new OffspringGenerator(Db);
        for (var i = 0; i < 20; i++)
        {
            var d = gen.Generate(Request(Species("stone_golem"), Species("totem_shaman"), 11, new FusionParameters { Mutation = level }), i);
            var n = d.ChildGenomeCount;
            Assert.InRange(d.MutatedCount, 0, Math.Max((int)Math.Ceiling(range.Min * n), (int)Math.Ceiling(range.Max * n)));
            if (level == MutationLevel.Extreme) Assert.True(d.MutatedCount >= (int)Math.Ceiling(range.Min * n) - 1);
        }
    }

    [Fact]
    public void InheritanceFollowsDocRules()
    {
        var a = Species("minotaur"); a.Wins = 6; a.UsedInRun = true; a.LifespanRemaining = 2;
        var b = Species("archer_imp"); b.Wins = 2; b.UsedInRun = true; b.LifespanRemaining = 4;
        var d = new OffspringGenerator(Db).Generate(Request(a, b, 1), 0);
        var c = d.Child;
        Assert.Equal(6, c.Wins);
        Assert.Equal(2, c.LifespanRemaining);
        Assert.Equal(0.75, c.ParentShares[0].Share, 6);
        Assert.Equal(0.25, c.ParentShares[1].Share, 6);
        Assert.Equal(0.75, c.SpeciesShares["minotaur"], 6);
        Assert.Contains(a.Id, c.Lineage);

        b.UsedInRun = false; // fresh monster acquired this run: the other parent holds it all
        Assert.Equal((1.0, 0.0), InheritanceStage.Shares(a, b));
        a.Wins = 0; b.Wins = 0; b.UsedInRun = true;
        Assert.Equal((0.5, 0.5), InheritanceStage.Shares(a, b));
    }

    [Fact]
    public void LowMutationReachesItsAverageOnSmallOffspring()
    {
        var gen = new OffspringGenerator(Db);
        var species = Db.StandardSpecies.ToList();
        double mutated = 0, genomes = 0;
        var i = 0;
        foreach (var a in species)
        foreach (var b in species)
        {
            var d = gen.Generate(Request(a.CreateCopy(), b.CreateCopy(), 99, new FusionParameters { Mutation = MutationLevel.Low }), i++);
            mutated += d.MutatedCount;
            genomes += d.ChildGenomeCount;
        }
        Assert.InRange(mutated / genomes, 0.03, 0.08); // intended average 5%
    }

    [Fact]
    public void ForcedGenomeWinsItsConflictGroup()
    {
        var a = Species("archer_imp");
        var b = Species("blink_fox");
        var forced = a.Physicals.First(g => g.Id == "speed_up");
        var p = new FusionParameters { GenomeCountPct = 1, DegreesOfControl = 1, Controls = [new ControlPick(a.Id, forced.Uid, true)], Mutation = MutationLevel.None };
        var gen = new OffspringGenerator(Db);
        for (var i = 0; i < 40; i++)
        {
            var d = gen.Generate(Request(a, b, 4, p), i);
            var speed = d.Child.Physicals.Single(g => g.Id == "speed_up");
            Assert.True(d.Origin[speed].Parent == 0, "the forced parent's speed_up must be the one kept");
        }
    }

    [Fact]
    public void FreeGenomesStackPastTheirMaximum()
    {
        var a = Species("minotaur");
        var b = Species("swordling");
        a.FreeGenomes.Add(G("armor", 6, true));
        b.FreeGenomes.Add(G("armor", 6, true));
        var d = new OffspringGenerator(Db).Generate(Request(a, b, 1), 0);
        Assert.Equal(12, d.Child.FreeGenomes.Single().Value, 6); // armor max is 10
    }

    // ---------------------------------------------------------------- engine

    [Fact]
    public void FullFusionIsDeterministicAndFast()
    {
        var engine = new FusionEngine(Db);
        var a = Species("minotaur");
        var b = Species("archer_imp");
        var sw = Stopwatch.StartNew();
        var r1 = engine.Fuse(Request(a, b, 1234));
        var elapsed = sw.Elapsed;
        var r2 = engine.Fuse(Request(a, b, 1234));
        output.WriteLine($"fusion took {elapsed.TotalMilliseconds:0} ms; valid {r1.Valid}/{r1.Generated}, loops {r1.ExcludedLoops}");
        foreach (var alt in r1.Alternatives)
            output.WriteLine($"  #{alt.Rank} {alt.Blueprint.Name} final {alt.FinalScore:0.0} fight {alt.FightScore:0.0} mat {alt.MaterialScore:0.0} {alt.Category} lvl {alt.ChimericLevel:0.0}");
        Assert.Equal(3, r1.Alternatives.Count);
        Assert.Equal(r1.All.Select(o => o.FinalScore), r2.All.Select(o => o.FinalScore));
        Assert.Equal(r1.Alternatives.Select(o => o.Index), r2.Alternatives.Select(o => o.Index));
        Assert.True(elapsed < TimeSpan.FromSeconds(10), $"fusion took {elapsed}");
    }

    [Fact]
    public void LoopingOffspringAreExcluded()
    {
        var engine = new FusionEngine(Db);
        var a = Db.GetSpecies("ouroboros").CreateCopy();
        var b = Db.GetSpecies("ouroboros").CreateCopy();
        var r = engine.Fuse(Request(a, b, 5, new FusionParameters { Quality = 1, Mutation = MutationLevel.None, Integrity = 1, GenomeCountPct = 1 }));
        Assert.True(r.ExcludedLoops > 0);
        Assert.All(r.Alternatives, alt => Assert.False(alt.Excluded));
    }

    [Fact]
    public void TopZeroAlwaysPicksTheBest()
    {
        var ranked = Enumerable.Range(0, 10).Select(i => new OffspringReport
        {
            Index = i, Blueprint = new MonsterBlueprint(), ChimericLevel = 0, MutatedCount = 0, Notes = [], Rank = i + 1,
        }).ToList();
        var picks = FusionEngine.DrawAlternatives(ranked, 0, 2, new Rng(1));
        Assert.Equal([1, 2], picks.Select(p => p.Rank));
    }

    [Fact]
    public void AdoptedOffspringRoundTripsAndFusesAgain()
    {
        var engine = new FusionEngine(Db);
        var r = engine.Fuse(Request(Species("totem_shaman"), Species("swordling"), 8, new FusionParameters { Quality = 1 }));
        var child = r.Alternatives[0].Blueprint;
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "c.json");
        var store = new CollectionStore(path);
        store.Save([child]);
        var loaded = store.Load(Db.Genomes).Single();
        Assert.Equal(child.Id, loaded.Id);
        Assert.Equal(child.GenomeCount, loaded.GenomeCount);
        Assert.Equal(child.AllTraits.Count(), loaded.AllTraits.Count());
        var cost = new CostCalculator(Db.Balance.Fusion);
        Assert.Equal(cost.ChimericLevel(child), cost.ChimericLevel(loaded), 6);

        var second = engine.Fuse(Request(loaded, Species("minotaur"), 9, new FusionParameters { Quality = 1 }));
        Assert.All(second.Alternatives, alt => Assert.Equal(2, alt.Blueprint.FusionDepth));
    }
}
