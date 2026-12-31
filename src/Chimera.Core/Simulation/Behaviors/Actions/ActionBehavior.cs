using Chimera.Core.Common;
using Chimera.Core.Genomes;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>
/// Base of the action family. Actions read only what they need from the <see cref="TriggerContext"/>
/// so any trigger can drive any action (doc §7 "Trigger context").
/// </summary>
public abstract class ActionBehavior(GenomeDefinition definition)
{
    public GenomeDefinition Definition { get; } = definition;
    public TraitRuntime Trait { get; internal set; } = null!;
    protected ActionParams P => Trait.ActionParams;
    protected float Magnitude => (float)P.Magnitude;

    public abstract void Execute(World world, TriggerContext ctx);

    /// <summary>Area radius in world units: definition param "radius" (m) × modifiers.</summary>
    protected float Radius(World world) =>
        MathUtil.M((float)Definition.ParamNumber("radius", world.Balance.DefaultRadiusActionM)) * P.RadiusMult * world.Modifiers.ActionAreaMult;

    /// <summary>Reach in world units for untargeted use: definition param "range" (m) × modifiers.</summary>
    protected float Range(World world) =>
        MathUtil.M((float)Definition.ParamNumber("range", world.Balance.StrikeRangeM)) * P.RangeMult * world.Modifiers.ActionRangeMult;

    protected static DamageKind KindFor(Entity source) => source.Kind switch
    {
        EntityKind.Weapon => DamageKind.Melee,
        EntityKind.Projectile or EntityKind.Hazard => DamageKind.Ranged,
        _ => DamageKind.Ability,
    };

    /// <summary>Deals damage and applies on-hit riders (ignite, chill).</summary>
    protected void Hit(World world, Entity source, Entity target, float amount, DamageKind kind)
    {
        var dealt = world.Damage.Apply(source, target, amount, kind);
        if (dealt <= 0 || !target.Alive) return;
        ApplyRiders(world, target, source.Root);
    }

    protected void ApplyRiders(World world, Entity target, Entity sourceRoot) => StatusEffects.Riders(world, target, sourceRoot, P.IgniteDps, P.ChillPct);
}
