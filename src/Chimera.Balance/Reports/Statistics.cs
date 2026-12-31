namespace Chimera.Balance.Reports;

/// <summary>A measured value with its uncertainty. <paramref name="Variance"/> is that of the value itself; NaN = unknown.</summary>
/// <param name="Freedom">Degrees of freedom behind the variance: few make it unreliable, and claims stricter.</param>
/// <param name="Samples">Fights or offspring behind the value, for tooltips.</param>
public readonly record struct Estimate(double Value, double Variance, double Freedom, int Samples)
{
    public double StandardError => Math.Sqrt(Variance);
    public bool HasError => double.IsFinite(Variance) && Freedom > 0;
    public static Estimate Unknown(double value, int samples) => new(value, double.NaN, 0, samples);
}

public enum Confidence { Unknown, Unclear, Likely }

/// <summary>Difference between a run and its baseline, treating both as independent measurements (D-056).</summary>
public readonly record struct Delta(Estimate Before, Estimate After)
{
    public double Change => After.Value - Before.Value;
    public double? Percent => Math.Abs(Before.Value) < 1e-9 ? null : Change / Math.Abs(Before.Value) * 100;
    public double StandardError => Math.Sqrt(Before.Variance + After.Variance);

    /// <summary>Size of the change in standard errors, reduced when the error itself rests on few samples.</summary>
    public double? Sigmas
    {
        get
        {
            if (!Before.HasError || !After.HasError) return null;
            if (Math.Abs(Change) < 1e-12) return 0;
            var total = Before.Variance + After.Variance;
            if (total <= 0) return null;
            // Welch-Satterthwaite degrees of freedom, then Wallace's conversion from Student's t to a normal score.
            var freedom = total * total / (Before.Variance * Before.Variance / Before.Freedom + After.Variance * After.Variance / After.Freedom);
            var t = Change * Change / total;
            return (8 * freedom + 1) / (8 * freedom + 3) * Math.Sqrt(freedom * Math.Log(1 + t / freedom));
        }
    }

    public Confidence Confidence(double sigmas) =>
        Sigmas is not { } s ? Reports.Confidence.Unknown : s >= sigmas ? Reports.Confidence.Likely : Reports.Confidence.Unclear;
}

public static class Statistics
{
    /// <summary>Correlation of two series; 0 when either does not vary.</summary>
    public static double Pearson(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        if (x.Count < 2) return 0;
        double mx = x.Average(), my = y.Average(), num = 0, dx = 0, dy = 0;
        for (var i = 0; i < x.Count; i++)
        {
            num += (x[i] - mx) * (y[i] - my);
            dx += (x[i] - mx) * (x[i] - mx);
            dy += (y[i] - my) * (y[i] - my);
        }
        return dx == 0 || dy == 0 ? 0 : num / Math.Sqrt(dx * dy);
    }

    public static double Median(IEnumerable<double> values)
    {
        var s = values.Order().ToList();
        return s.Count == 0 ? 0 : s[s.Count / 2];
    }

    /// <summary>
    /// Mean of strata means, where each stratum is a scenario and each value one cluster of related fights.
    /// The spread is pooled over the strata, because each holds only a few clusters.
    /// </summary>
    public static Estimate ClusterMean(IReadOnlyList<IReadOnlyList<double>> strata, int samples)
    {
        var value = strata.Average(s => s.Average());
        var freedom = strata.Sum(s => s.Count - 1);
        if (freedom == 0) return Estimate.Unknown(value, samples);
        var variance = strata.Sum(s => SquaredDeviations(s) / Math.Max(1, s.Count - 1) / s.Count) / (strata.Count * (double)strata.Count);
        return new Estimate(value, variance, freedom, samples);
    }

    /// <summary>
    /// Leave-one-group-out (jackknife) estimate. Offspring of one fusion resemble each other, so the group
    /// (the fusion) is the independent unit, not the row.
    /// </summary>
    public static Estimate Jackknife<T>(IReadOnlyList<IReadOnlyList<T>> groups, Func<IReadOnlyList<T>, double> metric)
    {
        var all = groups.SelectMany(g => g).ToList();
        var value = metric(all);
        if (groups.Count < 3) return Estimate.Unknown(value, all.Count);
        var partial = Enumerable.Range(0, groups.Count).Select(i => metric(groups.Where((_, j) => j != i).SelectMany(g => g).ToList())).ToList();
        return new Estimate(value, SquaredDeviations(partial) * (groups.Count - 1) / groups.Count, groups.Count - 1, all.Count);
    }

    /// <summary>Raises the variance of a share to what plain chance gives, so "10 of 10" is never treated as exact.</summary>
    public static Estimate ShareFloor(Estimate share, int units)
    {
        var p = (share.Value * units + 1) / (units + 2);
        return share.HasError ? share with { Variance = Math.Max(share.Variance, p * (1 - p) / units) } : share;
    }

    public static double SquaredDeviations(IReadOnlyList<double> values)
    {
        var mean = values.Average();
        return values.Sum(v => (v - mean) * (v - mean));
    }
}
