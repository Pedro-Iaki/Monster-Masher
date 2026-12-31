using System.Numerics;

namespace Chimera.Core.Simulation.Entities;

/// <summary>Physical state. Circles by default; weapons are segments from <see cref="Position"/> to <see cref="SegmentEnd"/>.</summary>
public sealed class Body
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Radius;
    public float Mass = 1;
    public float Angle;

    public bool IsSegment;
    public Vector2 SegmentEnd;
    public float Thickness;

    public Vector2 Direction => Velocity.LengthSquared() > 1e-6f ? Vector2.Normalize(Velocity) : new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
}
