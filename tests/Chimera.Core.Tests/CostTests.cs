using Chimera.Core.Economy;
using static Chimera.Core.Tests.TestContent;

namespace Chimera.Core.Tests;

/// <summary>Reproduces the numeric examples of design doc §5 (AC-1).</summary>
public class CostTests
{
    private readonly CostCalculator _cost = new(Db.Balance.Fusion);

    [Theory]
    [InlineData(100, 0.6)]
    [InlineData(10, 6)]
    [InlineData(1, 60)]
    public void TimerTriggerCostTable(double seconds, double expected) =>
        Assert.Equal(expected, _cost.GenomeCost(G("timer", seconds)), 6);

    [Theory]
    [InlineData(100, 5, 1.1)]
    [InlineData(10, 5, 11)]
    [InlineData(1, 5, 110)]
    [InlineData(100, 200, 20.6)]
    [InlineData(10, 200, 206)]
    [InlineData(1, 200, 2060)]
    public void TimeBasedTraitCostTable(double seconds, double actionPoints, double expected)
    {
        // Strike has base cost 6 at 6 damage, so value = points gives cost = points.
        var trait = T("timer", seconds, "strike", actionPoints);
        Assert.Equal(expected, _cost.TraitCost(trait), 6);
    }

    [Fact]
    public void PreTriggersHalveAtBaseValue()
    {
        // Doc: with a multiplier of 0.5, 110 → 55 → 27.5.
        var one = T("timer", 1, "strike", 5, G("pre_timer"));
        var two = T("timer", 1, "strike", 5, G("pre_timer"), G("pre_timer"));
        Assert.Equal(55, _cost.TraitCost(one), 6);
        Assert.Equal(27.5, _cost.TraitCost(two), 6);
    }

    [Fact]
    public void RarerPreTriggerDiscountsMore()
    {
        Assert.True(_cost.PreTriggerMultiplier(G("pre_timer", 8)) < _cost.PreTriggerMultiplier(G("pre_timer", 4)));
        Assert.True(_cost.PreTriggerMultiplier(G("pre_timer", 2)) > 0.5);
    }

    [Fact]
    public void HarmfulTraitDropsTriggerBaseCost()
    {
        // self_harm base cost 5 at 5: a -5 action is worth -5 at base, -50 at 10× frequency.
        Assert.Equal(-5, _cost.TraitCost(T("timer", 10, "self_harm", 5)), 6);
        Assert.Equal(-50, _cost.TraitCost(T("timer", 1, "self_harm", 5)), 6);
        Assert.True(_cost.TraitCost(T("timer", 1, "self_harm", 5, G("pre_timer"))) > -50);
    }

    [Fact]
    public void AbsoluteTriggersScaleWithChance()
    {
        var at40 = _cost.TraitCost(T("on_contact", 40, "strike", 6));
        var at80 = _cost.TraitCost(T("on_contact", 80, "strike", 6));
        Assert.Equal(at40 * 2, at80, 6);
    }

    [Fact]
    public void DrawbacksAndAppearancesAndFreeGenomes()
    {
        Assert.True(_cost.GenomeCost(G("speed_down")) < 0);
        Assert.Equal(0, _cost.GenomeCost(G("appearance_sword")));
        Assert.Equal(0, _cost.GenomeCost(G("vitality", 30, free: true)));
    }

    [Fact]
    public void FrequencyModifiersScaleTheWholeTrait()
    {
        var plain = _cost.TraitCost(T("timer", 10, "strike", 6));
        var rapid = _cost.TraitCost(T("timer", 10, "strike", 6, G("rapid")));
        Assert.Equal(plain * 1.33, rapid, 6);
    }

    [Fact]
    public void ChimericLevelSumsGenomesAndTraits()
    {
        var bp = Species("minotaur");
        var expected = bp.Physicals.Concat(bp.Passives).Sum(_cost.GenomeCost) + bp.AllTraits.Sum(_cost.TraitCost);
        Assert.Equal(expected, _cost.ChimericLevel(bp), 6);
        Assert.True(expected > 0);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(1, 4)]
    [InlineData(5, 8)]
    [InlineData(20, 8)]
    public void SlotsGrowWithDepth(int depth, int slots) => Assert.Equal(slots, _cost.TraitSlots(depth));
}
