using System.Numerics;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation;

public enum AreaKind { Burn, Frost, Stun, Heal, Shockwave, Haste, Pebble, Backfire }

/// <summary>
/// Optional presentation feed. Headless runs pass null; the arena implements it to spawn visual effects.
/// Keeps drawing concerns out of the model (constitution P1/P5).
/// </summary>
public interface ISimulationObserver
{
    void OnDamage(Entity target, Entity attacker, float amount, DamageKind kind);
    void OnDodge(Entity target);
    void OnHeal(Entity target, float amount);
    void OnAction(TraitRuntime trait, TriggerContext ctx);
    void OnStrike(Entity source, Entity target);
    void OnArea(Vector2 position, float radius, AreaKind kind, int team);
    void OnBlink(Entity entity, Vector2 from, Vector2 to);
    void OnDeath(Entity entity);
    void OnClash(Vector2 position);
    void OnLoopSuppressed(Entity root);
}
