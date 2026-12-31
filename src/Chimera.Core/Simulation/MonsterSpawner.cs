using System.Numerics;
using Chimera.Core.Common;
using Chimera.Core.Monsters;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation;

/// <summary>Instantiates blueprints into runtime entities (blueprints never hold runtime state).</summary>
public static class MonsterSpawner
{
    /// <param name="damageScale">Scenario power scaling (weak/strong variants).</param>
    /// <param name="hpScale">Scenario HP scaling.</param>
    public static Entity Spawn(World world, MonsterBlueprint bp, int team, Vector2 position,
        float damageScale = 1, float hpScale = 1)
    {
        var stats = StatBlockBuilder.Build(bp.FreeGenomes.Concat(bp.Physicals).Concat(bp.Passives), world.Content, out var bounce);
        stats.MaxHp *= hpScale;
        stats.DamageMult = damageScale;
        var e = world.CreateEntity(EntityKind.Monster, team, FreePlacement.Instance, name: bp.Name, color: bp.Color, blueprint: bp);
        e.Stats = stats;
        e.Bounce = bounce;
        e.Health = new Health(stats.MaxHp);
        e.Body.Radius = stats.Radius;
        e.Body.Mass = stats.Mass;
        e.Body.Position = world.ClampToArena(position, stats.Radius);
        var angle = world.Rng.Range(0f, MathF.PI * 2);
        e.Body.Angle = angle;
        e.Body.Velocity = MathUtil.FromAngle(angle) * stats.Speed;
        foreach (var trait in bp.Traits) world.AttachTrait(e, trait);
        return e;
    }

    /// <summary>Random spawn point on a team's side of the room.</summary>
    public static Vector2 SidePosition(World world, int team, int teamCount = 2)
    {
        var margin = MathUtil.M(2.5f);
        var laneWidth = (world.Width - margin * 2) / Math.Max(2, teamCount);
        var x0 = margin + laneWidth * team;
        var x = x0 + world.Rng.Range(laneWidth * 0.1f, laneWidth * 0.6f);
        if (team % 2 == 1 && teamCount == 2) x = world.Width - margin - world.Rng.Range(laneWidth * 0.1f, laneWidth * 0.6f);
        var y = world.Rng.Range(margin, world.Height - margin);
        return new Vector2(x, y);
    }
}
