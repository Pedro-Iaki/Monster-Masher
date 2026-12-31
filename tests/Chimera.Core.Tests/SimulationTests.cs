using System.Diagnostics;
using System.Numerics;
using Chimera.Core.Scenarios;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Xunit.Abstractions;
using static Chimera.Core.Tests.TestContent;

namespace Chimera.Core.Tests;

public class SimulationTests(ITestOutputHelper output)
{
    [Fact]
    public void SameSeedSameFight()
    {
        long Hash()
        {
            var setup = ScenarioFactory.FromScenario(Db, Db.GetScenario("squad"), Species("minotaur"), 7);
            var world = ScenarioFactory.CreateWorld(Db, setup, 99);
            world.Run(10);
            return world.StateHash();
        }
        Assert.Equal(Hash(), Hash());
    }

    [Fact]
    public void EverySpeciesCompletesEveryScenario()
    {
        var sw = Stopwatch.StartNew();
        var runs = 0;
        foreach (var species in Db.Species)
        foreach (var scenario in Db.Scenarios)
        {
            var r = ScenarioRunner.Run(Db, scenario, species.CreateCopy(), 1, 2);
            Assert.True(r.Duration > 0);
            if (species.Id != "ouroboros") Assert.False(r.Looped, $"{species.Id} looped in {scenario.Id}");
            runs++;
        }
        output.WriteLine($"{runs} runs in {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void OuroborosIsDetectedAsLoopAndWorldKeepsRunning()
    {
        var r = ScenarioRunner.Run(Db, Db.GetScenario("duel"), Species("ouroboros"), 3, 3);
        Assert.True(r.Looped);
        Assert.True(r.Subject.SuppressedActions > 0);

        // Live safeguard: a full fight with the looper still ends and stays bounded per tick.
        var setup = new ArenaSetup { TimeLimit = 15 };
        setup.Slots.Add(new ArenaSetup.Slot(Species("ouroboros"), 0));
        setup.Slots.Add(new ArenaSetup.Slot(Species("swordling"), 1));
        var world = ScenarioFactory.CreateWorld(Db, setup, 5);
        var maxEvents = 0;
        while (!world.Finished) { world.Step(); maxEvents = Math.Max(maxEvents, world.EventsLastTick); }
        Assert.True(maxEvents <= Db.Balance.Sim.MaxEventsPerTick);
    }

    [Fact]
    public void PreTriggerNeedsADifferentEvent()
    {
        // Bomb tick: pre_contact(100%) ▸ on_contact(100%) → shockwave. One contact must NOT fire it; two must.
        var bp = Species("bomb_tick");
        bp.Traits[0].PreTriggers[0].SetValue(100);
        var world = new World(Db, 1);
        var tick = MonsterSpawner.Spawn(world, bp, 0, new Vector2(200, 200));
        var dummy = MonsterSpawner.Spawn(world, Species("training_ball"), 1, new Vector2(400, 400));
        var trait = tick.Traits[0];

        void Contact() => trait.OnEvent(world, new SimEvent(world.NewEventId(), EventKind.Contact, tick, dummy, Position: tick.Body.Position, Direction: Vector2.UnitX));

        Contact();
        Assert.Equal(0, trait.Activations);
        Assert.True(trait.PreTriggers[0].Armed);
        Contact();
        Assert.Equal(1, trait.Activations);
        Assert.False(trait.PreTriggers[0].Armed);
    }

    [Fact]
    public void TimerPreTriggerArmsAfterItsInterval()
    {
        var bp = Species("stone_golem");
        var world = new World(Db, 1);
        var golem = MonsterSpawner.Spawn(world, bp, 0, new Vector2(200, 200));
        var pre = golem.Traits[0].PreTriggers[0];
        Assert.False(pre.Armed);
        pre.Tick(world, 4.1f);
        Assert.True(pre.Armed);
    }

    [Fact]
    public void TotemShamanSpawnsShootingTotem()
    {
        var setup = new ArenaSetup { TimeLimit = 20 };
        setup.Slots.Add(new ArenaSetup.Slot(Species("totem_shaman"), 0));
        var dummy = Species("training_ball");
        dummy.Passives.Add(G("vitality", 500));
        setup.Slots.Add(new ArenaSetup.Slot(dummy, 1));
        var world = ScenarioFactory.CreateWorld(Db, setup, 11);
        var sawTotemWithTrait = false;
        var sawTotemProjectile = false;
        for (var i = 0; i < 60 * 15 && !world.Finished; i++)
        {
            world.Step();
            foreach (var e in world.Entities)
            {
                if (e.Kind == EntityKind.Summon && e.Traits.Count == 1) sawTotemWithTrait = true;
                if (e.Kind == EntityKind.Projectile && e.Owner?.Kind == EntityKind.Summon) sawTotemProjectile = true;
            }
        }
        Assert.True(sawTotemWithTrait);
        Assert.True(sawTotemProjectile);
    }

    [Fact]
    public void NestedSummonChainsStayWithinTheEntityBudget()
    {
        // Five nested "every 0.5 s -> summon imp (60 s)" traits: exponential growth without a budget.
        var bp = new Chimera.Core.Monsters.MonsterBlueprint { Name = "Brood" };
        var flat = Enumerable.Range(0, 5).Select(_ => T("timer", 0.5, "summon_imp", 60)).ToList();
        bp.Traits.AddRange(Chimera.Core.Traits.TraitSequence.Nest(flat));
        var setup = new ArenaSetup { TimeLimit = 20 };
        setup.Slots.Add(new ArenaSetup.Slot(bp, 0));
        var dummy = Species("training_ball");
        dummy.Passives.Add(G("vitality", 500));
        setup.Slots.Add(new ArenaSetup.Slot(dummy, 1));
        var world = ScenarioFactory.CreateWorld(Db, setup, 3);
        var sw = Stopwatch.StartNew();
        var max = 0;
        while (!world.Finished) { world.Step(); max = Math.Max(max, world.Entities.Count); }
        Assert.True(max <= Db.Balance.Sim.MaxEntities);
        Assert.True(world.Entities.Count(e => e.Kind == EntityKind.Summon) <= Db.Balance.Sim.MaxSummonsPerOwner);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"took {sw.Elapsed}");
    }

    [Fact]
    public void SummonPayloadPenaltySlowsTheTriggerAtRuntime()
    {
        var trait = T("timer", 4, "summon_totem", 8, G("extra_vessel", 2)); // capacity 3
        var (tp, _) = Chimera.Core.Simulation.Behaviors.TraitParamsBuilder.Build(trait, Db.Balance.Fusion.SummonPayloadPenalty);
        Assert.Equal(2.0, tp.IntervalMult, 6); // 1 + 0.5 x (3 - 1)
    }

    [Fact]
    public void SolidWeaponsClash()
    {
        // Durable lancers so the fight lasts long enough for the spears to meet; any of a few seeds must clash.
        var clashes = 0;
        var observer = new CountingObserver(() => clashes++);
        for (ulong seed = 1; seed <= 5 && clashes == 0; seed++)
        {
            var setup = new ArenaSetup { TimeLimit = 40 };
            for (var team = 0; team < 2; team++)
            {
                var lancer = Species("lancer_beetle");
                lancer.Passives.Add(G("vitality", 500));
                setup.Slots.Add(new ArenaSetup.Slot(lancer, team));
            }
            var world = ScenarioFactory.CreateWorld(Db, setup, seed, observer);
            world.Run(40);
        }
        Assert.True(clashes > 0);
    }

    private sealed class CountingObserver(Action onClash) : ISimulationObserver
    {
        public void OnDamage(Entity target, Entity attacker, float amount, Simulation.Combat.DamageKind kind) { }
        public void OnDodge(Entity target) { }
        public void OnHeal(Entity target, float amount) { }
        public void OnAction(Simulation.Behaviors.TraitRuntime trait, Simulation.Behaviors.TriggerContext ctx) { }
        public void OnStrike(Entity source, Entity target) { }
        public void OnArea(Vector2 position, float radius, AreaKind kind, int team) { }
        public void OnBlink(Entity entity, Vector2 from, Vector2 to) { }
        public void OnDeath(Entity entity) { }
        public void OnClash(Vector2 position) => onClash();
        public void OnLoopSuppressed(Entity root) { }
    }
}
