using System.Numerics;
using Chimera.Core.Common;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Behaviors.Bounce;

/// <summary>Strength of the special bounces at genome value 1.</summary>
[TuneGroup("bounce")]
public sealed class BounceTuning
{
    [Tune("Erratic bounce angle", TuneCategory.Movement, Max = 1.2, Unit = "°", DisplayScale = TuneAttribute.Degrees, Editor = TuneEditor.Angle,
        Help = "Largest random deflection of an Erratic bounce, to either side, at genome value 1.")]
    public float ErraticRad { get; init; } = 0.6f;

    [Tune("Seeking bounce pull", TuneCategory.Movement, Max = 1, Unit = "%", DisplayScale = TuneAttribute.Percent, Editor = TuneEditor.Percent,
        Help = "How much a Seeking bounce turns toward the nearest enemy at genome value 1. 100% = straight at it.")]
    public float SeekingBlend { get; init; } = 0.5f;

    [Tune("Springy bounce boost", TuneCategory.Movement, Max = 5, NormalMax = 2, Unit = "%", DisplayScale = TuneAttribute.Percent,
        Help = "Extra speed gained from a Springy bounce at genome value 1. It fades with 'Speed recovery'.")]
    public float SpringyBoost { get; init; } = 0.6f;
}

/// <summary>How a ball leaves a wall (physical genome "bounce type"). Elastic reflection is already applied.</summary>
public abstract class BounceBehavior
{
    public float Intensity { get; init; } = 1;
    public abstract void OnWallBounce(World world, Entity self, Vector2 normal);
}

/// <summary>Default: pure reflection.</summary>
public sealed class ElasticBounce : BounceBehavior
{
    public static readonly ElasticBounce Instance = new();
    public override void OnWallBounce(World world, Entity self, Vector2 normal) { }
}

/// <summary>Random deflection, scaled by intensity.</summary>
public sealed class ErraticBounce : BounceBehavior
{
    public override void OnWallBounce(World world, Entity self, Vector2 normal)
    {
        var max = MathF.Min(1.2f, world.Content.Tuning.Get<BounceTuning>().ErraticRad * Intensity);
        var v = MathUtil.Rotate(self.Body.Velocity, world.Rng.Range(-max, max));
        if (Vector2.Dot(v, normal) < 0) v = Vector2.Reflect(v, normal);
        self.Body.Velocity = v;
    }
}

/// <summary>Steers the rebound toward the nearest enemy by a share of intensity.</summary>
public sealed class SeekingBounce : BounceBehavior
{
    public override void OnWallBounce(World world, Entity self, Vector2 normal)
    {
        var target = world.NearestEnemy(self, float.MaxValue);
        if (target is null) return;
        var speed = self.Body.Velocity.Length();
        var toward = MathUtil.SafeNormalize(target.Body.Position - self.Body.Position, normal);
        var blend = Math.Clamp(world.Content.Tuning.Get<BounceTuning>().SeekingBlend * Intensity, 0, 1);
        var dir = MathUtil.SafeNormalize(Vector2.Lerp(MathUtil.SafeNormalize(self.Body.Velocity, normal), toward, blend), normal);
        if (Vector2.Dot(dir, normal) < 0.1f) dir = MathUtil.SafeNormalize(dir + normal * 0.3f, normal);
        self.Body.Velocity = dir * speed;
    }
}

/// <summary>Gains a burst of speed off walls that then relaxes away.</summary>
public sealed class SpringyBounce : BounceBehavior
{
    public override void OnWallBounce(World world, Entity self, Vector2 normal) =>
        self.Body.Velocity *= 1 + world.Content.Tuning.Get<BounceTuning>().SpringyBoost * Intensity;
}
