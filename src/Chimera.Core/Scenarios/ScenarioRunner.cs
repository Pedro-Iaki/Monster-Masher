using Chimera.Core.Content;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Combat;

namespace Chimera.Core.Scenarios;

public sealed record ScenarioRunResult(
    string ScenarioId,
    CombatStats Subject,
    bool TeamWon,
    float Duration,
    float AliveFraction,
    bool Looped,
    bool Decided);

/// <summary>Runs one scenario headlessly (no observer, no graphics).</summary>
public static class ScenarioRunner
{
    public static ScenarioRunResult Run(ContentDatabase content, ScenarioDefinition scenario, MonsterBlueprint subject, ulong rosterSeed, ulong worldSeed)
    {
        var setup = ScenarioFactory.FromScenario(content, scenario, subject, rosterSeed);
        var world = ScenarioFactory.CreateWorld(content, setup, worldSeed);
        var loopLimit = content.Balance.Sim.LoopTicksToExclude;
        var subjectEntity = ScenarioFactory.Subject(world);
        var stats = subjectEntity.CombatStats!;
        while (!world.Finished)
        {
            world.Step();
            // Doc §7: an offspring still looping after a few ticks is excluded; stop early.
            if (stats.MaxConsecutiveLoopTicks >= loopLimit) break;
        }
        var looped = stats.MaxConsecutiveLoopTicks >= loopLimit;
        var alive = world.Time > 0 ? Math.Clamp(stats.TimeAlive / world.Time, 0, 1) : 0;
        return new ScenarioRunResult(scenario.Id, stats, world.WinnerTeam == 0, world.Time, alive, looped, world.WinnerTeam is not null);
    }

    /// <summary>Performance value of a run (.spec/design/fusion-algorithm.md §5).</summary>
    public static double Performance(ScenarioRunResult r, ScoringBalance s) =>
        r.Subject.DamageDealt
        + s.HealWeight * (r.Subject.HealingAllies + s.SelfHealShare * r.Subject.HealingSelf)
        + s.ShieldWeight * r.Subject.ShieldGiven
        + s.KillWeight * r.Subject.Kills
        + s.SurvivalWeight * r.AliveFraction
        + (r.TeamWon ? s.WinBonus : 0);
}
