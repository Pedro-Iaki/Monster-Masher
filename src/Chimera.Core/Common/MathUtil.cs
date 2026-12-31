using System.Numerics;

namespace Chimera.Core.Common;

public static class MathUtil
{
    /// <summary>World units per meter. Genome values are expressed in meters.</summary>
    public const float UnitsPerMeter = 20f;

    public static float M(float meters) => meters * UnitsPerMeter;

    public static Vector2 SafeNormalize(Vector2 v, Vector2 fallback)
    {
        var len = v.Length();
        return len > 1e-5f ? v / len : fallback;
    }

    public static Vector2 FromAngle(float radians) => new(MathF.Cos(radians), MathF.Sin(radians));

    public static float AngleOf(Vector2 v) => MathF.Atan2(v.Y, v.X);

    public static Vector2 Rotate(Vector2 v, float radians)
    {
        var c = MathF.Cos(radians);
        var s = MathF.Sin(radians);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>Smallest signed difference between two angles, in (-π, π].</summary>
    public static float AngleDelta(float from, float to)
    {
        var d = (to - from) % (MathF.PI * 2);
        if (d > MathF.PI) d -= MathF.PI * 2;
        if (d < -MathF.PI) d += MathF.PI * 2;
        return d;
    }

    public static Vector2 ClosestPointOnSegment(Vector2 a, Vector2 b, Vector2 p)
    {
        var ab = b - a;
        var lenSq = ab.LengthSquared();
        if (lenSq < 1e-6f) return a;
        var t = Math.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f);
        return a + ab * t;
    }

    public static bool SegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2, float thickness, out Vector2 point)
    {
        // Distance-based test so thick segments clash slightly before they geometrically cross.
        var c1 = ClosestPointOnSegment(q1, q2, p1);
        var c2 = ClosestPointOnSegment(q1, q2, p2);
        var c3 = ClosestPointOnSegment(p1, p2, q1);
        var c4 = ClosestPointOnSegment(p1, p2, q2);
        var best = float.MaxValue;
        point = p1;
        void Check(Vector2 a, Vector2 b, ref float bestRef, ref Vector2 pt)
        {
            var d = Vector2.DistanceSquared(a, b);
            if (d < bestRef) { bestRef = d; pt = (a + b) * 0.5f; }
        }
        Check(p1, c1, ref best, ref point);
        Check(p2, c2, ref best, ref point);
        Check(q1, c3, ref best, ref point);
        Check(q2, c4, ref best, ref point);
        if (ProperIntersection(p1, p2, q1, q2, out var ip)) { point = ip; return true; }
        return best <= thickness * thickness;
    }

    private static bool ProperIntersection(Vector2 p, Vector2 p2, Vector2 q, Vector2 q2, out Vector2 point)
    {
        var r = p2 - p;
        var s = q2 - q;
        var denom = r.X * s.Y - r.Y * s.X;
        point = default;
        if (MathF.Abs(denom) < 1e-6f) return false;
        var t = ((q.X - p.X) * s.Y - (q.Y - p.Y) * s.X) / denom;
        var u = ((q.X - p.X) * r.Y - (q.Y - p.Y) * r.X) / denom;
        if (t < 0 || t > 1 || u < 0 || u > 1) return false;
        point = p + r * t;
        return true;
    }
}
