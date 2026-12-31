using System.Numerics;
using Chimera.Core.Simulation;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;

namespace Chimera.App.Presenters;

public enum EffectKind { Ring, Number, Line, Spark, Label }

/// <summary>A transient visual produced from simulation events. Positions are in world units.</summary>
public sealed class Effect
{
    public EffectKind Kind;
    public Vector2 A, B;
    public float Radius;
    public uint Color;
    public float Age, Life;
    public string? Text;
    public float Fraction => Life <= 0 ? 1 : Age / Life;
}

/// <summary>
/// Presentation-side observer of the simulation: turns model events into short-lived effects and keeps
/// live "looping" badges. Bounded so a chaotic fight cannot flood the renderer.
/// </summary>
public sealed class ArenaEffects(int maxEffects) : ISimulationObserver
{
    private readonly List<Effect> _effects = [];
    public IReadOnlyList<Effect> Effects => _effects;
    public Dictionary<int, float> LoopBadges { get; } = [];
    public Dictionary<int, float> Flash { get; } = [];

    public void Update(float dt)
    {
        for (var i = _effects.Count - 1; i >= 0; i--)
            if ((_effects[i].Age += dt) >= _effects[i].Life) _effects.RemoveAt(i);
        foreach (var k in LoopBadges.Keys.ToList()) if ((LoopBadges[k] -= dt) <= 0) LoopBadges.Remove(k);
        foreach (var k in Flash.Keys.ToList()) if ((Flash[k] -= dt) <= 0) Flash.Remove(k);
    }

    public void Clear()
    {
        _effects.Clear();
        LoopBadges.Clear();
        Flash.Clear();
    }

    private void Add(Effect e)
    {
        if (_effects.Count >= maxEffects) _effects.RemoveAt(0);
        _effects.Add(e);
    }

    public void OnDamage(Entity target, Entity attacker, float amount, DamageKind kind)
    {
        Flash[target.Id] = 0.12f;
        if (amount < 0.99f && kind == DamageKind.Burn) return;
        var color = kind switch { DamageKind.Burn => 0xFF9030u, DamageKind.Self => 0xC060FFu, DamageKind.Thorns => 0xB0B070u, _ => 0xFFFFFFu };
        Add(new Effect { Kind = EffectKind.Number, A = target.Body.Position + new Vector2(0, -target.Body.Radius), Text = MathF.Round(amount).ToString("0"), Color = color, Life = 0.8f });
    }

    public void OnDodge(Entity target) =>
        Add(new Effect { Kind = EffectKind.Number, A = target.Body.Position + new Vector2(0, -target.Body.Radius), Text = "dodge", Color = 0x9AD0FF, Life = 0.7f });

    public void OnHeal(Entity target, float amount)
    {
        if (amount < 1) return;
        Add(new Effect { Kind = EffectKind.Number, A = target.Body.Position + new Vector2(0, -target.Body.Radius), Text = "+" + MathF.Round(amount).ToString("0"), Color = 0x70E090, Life = 0.8f });
    }

    public void OnAction(TraitRuntime trait, TriggerContext ctx) { }

    public void OnStrike(Entity source, Entity target) =>
        Add(new Effect { Kind = EffectKind.Spark, A = target.Body.Position, Radius = target.Body.Radius * 0.9f, Color = 0xFFF0C0, Life = 0.18f });

    public void OnArea(Vector2 position, float radius, AreaKind kind, int team)
    {
        var color = kind switch
        {
            AreaKind.Burn => 0xFF7A30u, AreaKind.Frost => 0x70C8FFu, AreaKind.Stun => 0xFFE060u, AreaKind.Heal => 0x70E090u,
            AreaKind.Shockwave => 0xE8E8E8u, AreaKind.Haste => 0x60FFD0u, AreaKind.Pebble => 0xB09070u, _ => 0xC060FFu,
        };
        Add(new Effect { Kind = EffectKind.Ring, A = position, Radius = radius, Color = color, Life = kind == AreaKind.Pebble ? 0.3f : 0.45f });
    }

    public void OnBlink(Entity entity, Vector2 from, Vector2 to) =>
        Add(new Effect { Kind = EffectKind.Line, A = from, B = to, Color = 0xB0A0FF, Life = 0.35f });

    public void OnDeath(Entity entity)
    {
        if (entity.Kind is EntityKind.Monster or EntityKind.Summon)
            Add(new Effect { Kind = EffectKind.Ring, A = entity.Body.Position, Radius = entity.Body.Radius * 2.2f, Color = entity.Color, Life = 0.6f });
    }

    public void OnClash(Vector2 position) =>
        Add(new Effect { Kind = EffectKind.Spark, A = position, Radius = 14, Color = 0xFFE080, Life = 0.25f });

    public void OnLoopSuppressed(Entity root) => LoopBadges[root.Id] = 1.5f;
}
