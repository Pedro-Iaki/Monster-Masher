namespace Chimera.Core.Common;

/// <summary>
/// Seeded, forkable random number generator (xoshiro256**). Every random rule decision in the core
/// must go through an instance of this class (constitution P2).
/// </summary>
public sealed class Rng
{
    private ulong _s0, _s1, _s2, _s3;

    public Rng(ulong seed)
    {
        var sm = seed;
        _s0 = SplitMix(ref sm);
        _s1 = SplitMix(ref sm);
        _s2 = SplitMix(ref sm);
        _s3 = SplitMix(ref sm);
    }

    public Rng(int seed) : this((ulong)(uint)seed) { }

    /// <summary>Deterministically derives a seed from a base seed and a path of integers.</summary>
    public static ulong Derive(ulong seed, params long[] path)
    {
        var h = seed ^ 0x9E3779B97F4A7C15UL;
        foreach (var p in path)
        {
            h ^= (ulong)p + 0x9E3779B97F4A7C15UL + (h << 6) + (h >> 2);
            h = SplitMix(ref h);
        }
        return h;
    }

    /// <summary>Creates an independent child generator; the parent advances by one step.</summary>
    public Rng Fork(long salt = 0) => new(Derive(NextULong(), salt));

    public ulong NextULong()
    {
        var result = RotL(_s1 * 5, 7) * 9;
        var t = _s1 << 17;
        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = RotL(_s3, 45);
        return result;
    }

    /// <summary>Uniform in [0, 1).</summary>
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

    public float NextFloat() => (float)NextDouble();

    /// <summary>Uniform in [min, max).</summary>
    public double Range(double min, double max) => min + (max - min) * NextDouble();

    public float Range(float min, float max) => min + (max - min) * NextFloat();

    /// <summary>Uniform integer in [0, maxExclusive).</summary>
    public int Int(int maxExclusive)
    {
        if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        return (int)(NextULong() % (ulong)maxExclusive);
    }

    /// <summary>Uniform integer in [min, maxInclusive].</summary>
    public int IntInclusive(int min, int maxInclusive) => min + Int(maxInclusive - min + 1);

    /// <summary>True with probability p (0..1).</summary>
    public bool Chance(double p) => p >= 1 || (p > 0 && NextDouble() < p);

    public T Pick<T>(IReadOnlyList<T> items) => items[Int(items.Count)];

    public void Shuffle<T>(IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = Int(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private static ulong RotL(ulong x, int k) => (x << k) | (x >> (64 - k));

    private static ulong SplitMix(ref ulong x)
    {
        var z = x += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
