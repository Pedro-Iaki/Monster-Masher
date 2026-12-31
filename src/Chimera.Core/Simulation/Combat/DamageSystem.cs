using Chimera.Core.Common;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Combat;

/// <summary>Limits and timings of the damage pipeline.</summary>
[TuneGroup("damage")]
public sealed class DamageTuning
{
    [Tune("Burn tick interval", TuneCategory.Combat, Min = 0.05, Max = 5, NormalMin = 0.1, NormalMax = 2, Unit = "s",
        Help = "Time between burn damage ticks. Damage per second stays the same; shorter ticks fire 'On damaged' triggers more often.")]
    public float BurnTickS { get; init; } = 0.5f;

    [Tune("Highest dodge chance", TuneCategory.Combat, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "Cap on the total chance to dodge a hit, from Evasive and the Evade ability together.")]
    public float MaxDodge { get; init; } = 0.9f;
}

/// <summary>
/// Damage pipeline: dodge -> shield -> armor -> damage taken -> HP -> events -> lifesteal -> thorns -> death
/// (.spec/design/simulation.md §9).
/// </summary>
public sealed class DamageSystem(World world)
{
    private readonly DamageTuning _tuning = world.Content.Tuning.Get<DamageTuning>();

    /// <summary>Applies damage; returns the HP actually removed.</summary>
    public float Apply(Entity attacker, Entity target, float amount, DamageKind kind)
    {
        if (!target.Alive || target.Health is null || amount <= 0) return 0;
        var root = attacker.Root;
        var hostile = root.IsEnemyOf(target);
        if (kind is not (DamageKind.Burn or DamageKind.Self or DamageKind.Thorns)) amount *= root.Stats.DamageMult;

        if (kind is not (DamageKind.Burn or DamageKind.Self))
        {
            var dodge = (target.Stats.DodgePct + target.Status.DodgeBuffPct) / 100f;
            if (dodge > 0 && world.Rng.Chance(Math.Min(dodge, _tuning.MaxDodge)))
            {
                world.Observer?.OnDodge(target);
                return 0;
            }
        }

        if (target.Status.Shield > 0)
        {
            var absorbed = MathF.Min(target.Status.Shield, amount);
            target.Status.Shield -= absorbed;
            amount -= absorbed;
            if (amount <= 0) return 0;
        }

        var armor = kind is DamageKind.Burn or DamageKind.Self ? 0 : target.Stats.Armor;
        var dmg = MathF.Max(world.Balance.MinDamage, amount - armor) * MathF.Max(0.1f, target.Stats.DamageTakenMult);
        dmg = MathF.Min(dmg, target.Health.Current);
        target.Health.Current -= dmg;

        if (hostile && root.CombatStats is { } rs) rs.DamageDealt += dmg;
        if (target.CombatStats is { } ts) ts.DamageTaken += dmg;
        world.Observer?.OnDamage(target, attacker, dmg, kind);

        var away = MathUtil.SafeNormalize(target.Body.Position - attacker.Body.Position, target.Body.Direction);
        world.Emit(EventKind.Damaged, target, root, attacker, target.Body.Position, away, dmg);

        if (hostile && root.Alive && root.Stats.LifestealPct > 0 && kind is DamageKind.Contact or DamageKind.Melee or DamageKind.Ranged or DamageKind.Ability)
            Heal(root, root, dmg * root.Stats.LifestealPct / 100f);

        if (hostile && kind is DamageKind.Contact or DamageKind.Melee && target.Stats.Thorns > 0 && root.Alive)
            Apply(target, root, target.Stats.Thorns, DamageKind.Thorns);

        if (target.Health.Current <= 0.001f) world.Kill(target, attacker);
        return dmg;
    }

    public float Heal(Entity healer, Entity target, float amount)
    {
        if (!target.Alive || target.Health is null || amount <= 0) return 0;
        var actual = MathF.Min(amount, target.Health.Max - target.Health.Current);
        if (actual <= 0) return 0;
        target.Health.Current += actual;
        var stats = healer.Root.CombatStats;
        if (stats is not null)
        {
            if (target.Root == healer.Root) stats.HealingSelf += actual;
            else stats.HealingAllies += actual;
        }
        world.Observer?.OnHeal(target, actual);
        return actual;
    }

    /// <summary>Burn (ticks at an interval, D-032, so on-damaged triggers are not spammed), regen and decay.</summary>
    public void TickStatuses(Entity e, float dt)
    {
        if (e.Health is null || !e.Alive) return;
        var s = e.Status;
        if (s.BurnDps > 0)
        {
            s.BurnTick += dt;
            if (s.BurnTick >= _tuning.BurnTickS)
            {
                s.BurnTick -= _tuning.BurnTickS;
                Apply(s.BurnSource is { } src ? src : e, e, s.BurnDps * _tuning.BurnTickS, DamageKind.Burn);
            }
        }
        else s.BurnTick = 0;
        if (!e.Alive) return;
        if (e.Stats.Regen > 0) Heal(e, e, e.Stats.Regen * dt);
        if (e.Stats.Decay > 0)
        {
            e.Health.Current -= e.Stats.Decay * dt;
            if (e.Health.Current <= 0.001f) world.Kill(e, e);
        }
    }
}
