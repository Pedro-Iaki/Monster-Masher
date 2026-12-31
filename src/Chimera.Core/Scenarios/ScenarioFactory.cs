using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Scenarios;

/// <summary>A concrete fight setup: who is on which team, with which scaling.</summary>
public sealed class ArenaSetup
{
    public sealed record Slot(MonsterBlueprint Blueprint, int Team, float DamageScale = 1, float HpScale = 1);

    public List<Slot> Slots { get; } = [];
    public float TimeLimit { get; set; } = 60;
    public string Title { get; set; } = "Custom fight";
}

/// <summary>Builds arena setups and worlds. Shared by headless evaluation and the live arena.</summary>
public static class ScenarioFactory
{
    /// <summary>
    /// Builds the setup for a scenario. The roster depends only on <paramref name="rosterSeed"/>, so every
    /// offspring (and the benchmark) meets the same opponents for the same seed.
    /// </summary>
    public static ArenaSetup FromScenario(ContentDatabase content, ScenarioDefinition scenario, MonsterBlueprint subject, ulong rosterSeed)
    {
        var rng = new Rng(rosterSeed);
        var pool = content.StandardSpecies.ToList();
        var setup = new ArenaSetup { TimeLimit = scenario.Duration, Title = $"{scenario.Name}: {subject.Name}" };
        setup.Slots.Add(new ArenaSetup.Slot(subject, 0));
        for (var i = 0; i < scenario.Allies; i++)
            setup.Slots.Add(new ArenaSetup.Slot(rng.Pick(pool).CreateCopy(), 0, scenario.AllyScale, scenario.AllyScale));
        for (var i = 0; i < scenario.Enemies; i++)
            setup.Slots.Add(new ArenaSetup.Slot(rng.Pick(pool).CreateCopy(), 1, scenario.EnemyScale, scenario.EnemyHpMult));
        return setup;
    }

    public static World CreateWorld(ContentDatabase content, ArenaSetup setup, ulong seed, ISimulationObserver? observer = null)
    {
        var world = new World(content, seed, observer) { TimeLimit = setup.TimeLimit };
        var teamCount = Math.Max(2, setup.Slots.Select(s => s.Team).Distinct().Count());
        foreach (var slot in setup.Slots)
            MonsterSpawner.Spawn(world, slot.Blueprint, slot.Team, MonsterSpawner.SidePosition(world, slot.Team, teamCount), slot.DamageScale, slot.HpScale);
        return world;
    }

    /// <summary>The subject is always the first monster spawned.</summary>
    public static Entity Subject(World world) => world.Monsters[0];
}
