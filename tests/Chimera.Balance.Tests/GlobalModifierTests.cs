using System.Numerics;
using Chimera.Balance.Tuning;
using Chimera.Core.Common;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Entities;
using static Chimera.Core.Tests.TestContent;

namespace Chimera.Balance.Tests;

/// <summary>FB-17: global modifiers are editable in profiles and change behavior where applied.</summary>
public class GlobalModifierTests
{
    private static World WorldWith(params (string path, double value)[] overrides)
    {
        var tuned = TuneOverrides.Apply(TestCatalog.Catalog, overrides.ToDictionary(o => o.path, o => TuneValue.Of(o.value)));
        Assert.Empty(tuned.Problems);
        return new World(tuned.Content!, 1);
    }

    private static MonsterBlueprint With(params Core.Traits.Trait[] traits)
    {
        var bp = new MonsterBlueprint { Name = "Probe" };
        bp.Traits.AddRange(traits);
        return bp;
    }

    /// <summary>Subject at (100,160), target dummy <paramref name="meters"/> to its right, both still.</summary>
    private static (Entity subject, Entity dummy) Pair(World w, MonsterBlueprint subject, float meters)
    {
        var s = MonsterSpawner.Spawn(w, subject, 0, new Vector2(100, 160));
        var d = MonsterSpawner.Spawn(w, Species("training_ball"), 1, new Vector2(100 + MathUtil.M(meters), 160));
        s.Body.Velocity = d.Body.Velocity = Vector2.Zero;
        return (s, d);
    }

    [Fact]
    public void ModifiersAppearInTheProfileEditor()
    {
        var paths = TestCatalog.Catalog.Parameters.Select(p => p.Path).ToHashSet();
        foreach (var p in new[] { "actionRangeMult", "actionAreaMult", "triggerRangeMult", "projectileSpeedMult",
                     "aimTurnRateMult", "aimSpreadDeg", "contactKnockback", "projectileKnockback", "weaponKnockbackMult", "abilityKnockbackMult" })
            Assert.Contains("modifiers." + p, paths);
    }

    [Theory]
    [InlineData(1.0, false)]
    [InlineData(2.0, true)]
    public void ActionAreaMultWidensAreas(double mult, bool hits)
    {
        var w = WorldWith(("modifiers.actionAreaMult", mult));
        var (s, d) = Pair(w, With(T("timer", 100, "shockwave", 5)), 4.5f); // radius 3 m + dummy 0.9 m < 4.5 m
        var trait = s.Traits[0];
        trait.Action.Execute(w, trait.Context(w));
        Assert.Equal(hits, d.Health!.Current < d.Health.Max);
    }

    [Theory]
    [InlineData(1.0, false)]
    [InlineData(2.0, true)]
    public void ActionRangeMultExtendsUntargetedStrikes(double mult, bool hits)
    {
        var w = WorldWith(("modifiers.actionRangeMult", mult));
        var (s, d) = Pair(w, With(T("timer", 100, "strike", 6)), 4.5f); // strike range 3 m
        var trait = s.Traits[0];
        trait.Action.Execute(w, trait.Context(w));
        Assert.Equal(hits, d.Health!.Current < d.Health.Max);
    }

    [Theory]
    [InlineData(1.0, 0)]
    [InlineData(2.0, 1)]
    public void TriggerRangeMultExtendsProximity(double mult, int activations)
    {
        var w = WorldWith(("modifiers.triggerRangeMult", mult));
        var (s, _) = Pair(w, With(T("on_proximity", 3, "shield", 5)), 5f); // 3 m + radii < 5 m
        s.Traits[0].Trigger.Tick(w, w.Balance.Dt);
        Assert.Equal(activations, s.Traits[0].Activations);
    }

    [Fact]
    public void ContactKnockbackPushesCollidingEnemiesApart()
    {
        float SpeedAfterContact(double k)
        {
            var w = WorldWith(("modifiers.contactKnockback", k), ("sim.bodyContactDamage", 0));
            var (s, d) = Pair(w, With(), 1.7f); // overlapping bodies (radii 0.9 + 0.9)
            s.Body.Velocity = new Vector2(20, 0);
            w.Step();
            return d.Body.Velocity.X;
        }
        Assert.True(SpeedAfterContact(10) > SpeedAfterContact(0) + MathUtil.M(5));
    }

    [Fact]
    public void ProjectileSpeedMultScalesShots()
    {
        float ShotSpeed(double mult)
        {
            var w = WorldWith(("modifiers.projectileSpeedMult", mult));
            Pair(w, With(T("projectile", 0.3, "strike", 5, G("proj_aim"))), 8f);
            for (var i = 0; i < 40; i++)
            {
                w.Step();
                var p = w.Entities.FirstOrDefault(e => e.Kind == EntityKind.Projectile);
                if (p is not null) return p.Body.Velocity.Length();
            }
            return 0;
        }
        Assert.Equal((double)ShotSpeed(1) * 2, ShotSpeed(2), 1);
    }

    [Fact]
    public void ProjectileKnockbackPushesTheTarget()
    {
        float DummySpeed(double k)
        {
            var w = WorldWith(("modifiers.projectileKnockback", k), ("sim.steerRate", 0), ("sim.speedRelaxRate", 0));
            var (_, d) = Pair(w, With(T("projectile", 0.3, "strike", 1, G("proj_aim"))), 6f);
            var max = 0f;
            for (var i = 0; i < 90; i++) { w.Step(); max = MathF.Max(max, d.Body.Velocity.Length()); }
            return max;
        }
        Assert.True(DummySpeed(15) > DummySpeed(0) + MathUtil.M(5));
    }
}
