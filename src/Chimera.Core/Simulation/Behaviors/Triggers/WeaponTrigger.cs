using Chimera.Core.Common;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;

namespace Chimera.Core.Simulation.Behaviors.Triggers;

/// <summary>
/// Weapon trigger (doc §3 "Weapon trigger"): spawns an attached weapon entity and performs the action
/// when the weapon touches an enemy. Value = per-target re-hit cooldown (D-011).
/// </summary>
public sealed class WeaponTrigger : TriggerBehavior
{
    private readonly Dictionary<int, float> _nextHit = [];
    public Entity? Weapon { get; private set; }

    public override IEnumerable<EventKind> ListensTo => [EventKind.WeaponTouch];

    public override void OnAttach(World world)
    {
        var holder = Trait.Holder;
        var b = world.Balance;
        var part = new WeaponPart
        {
            Length = MathUtil.M(b.WeaponBaseLengthM) * P.WeaponLengthMult * MathF.Max(0.6f, holder.Body.Radius / MathUtil.M(b.DefaultRadiusM)),
            SpinRate = holder.Stats.SpinRate + P.WeaponExtraSpinDeg * MathF.PI / 180f,
            Aim = P.WeaponAim,
            Tangible = P.WeaponTangible,
            MaxDurability = P.WeaponDurability,
            Durability = P.WeaponDurability,
            Knockback = P.Knockback,
            Appearance = P.Appearance,
        };
        Weapon = world.CreateEntity(EntityKind.Weapon, holder.Team, new AttachedPlacement(), holder, part: part, name: $"{holder.Name}'s {part.Appearance}");
        Weapon.Body.IsSegment = true;
        Weapon.Body.Thickness = MathUtil.M(b.WeaponThicknessM);
        Weapon.Body.Angle = world.Rng.Range(0f, MathF.PI * 2);
        // Random handedness: identical spinners turning the same way would never meet.
        part.SpinDirection = world.Rng.Chance(0.5) ? 1 : -1;
        Weapon.Placement.Update(world, Weapon, 0);
    }

    public override void OnDetach(World world)
    {
        if (Weapon is not null) Weapon.Alive = false;
    }

    public override bool OnEvent(World world, in SimEvent e)
    {
        if (e.A != Weapon || e.B is null) return false;
        var target = e.B;
        if (_nextHit.TryGetValue(target.Id, out var next) && world.Time < next) return false;
        _nextHit[target.Id] = world.Time + MathF.Max(0.05f, Interval);
        if (Weapon.Weapon!.Knockback > 0 && target.Placement.PhysicsDriven)
            target.Body.Velocity += e.Direction * MathUtil.M(Weapon.Weapon.Knockback) * world.Modifiers.WeaponKnockbackMult / MathF.Max(0.3f, target.Stats.Mass);
        return Trait.TryFire(world, Trait.Context(world, source: Weapon, position: e.Position, direction: e.Direction, target: target, eventId: e.Id));
    }
}
