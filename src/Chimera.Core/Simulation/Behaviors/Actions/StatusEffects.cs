using Chimera.Core.Simulation.Entities;
using Chimera.Core.Tuning;

namespace Chimera.Core.Simulation.Behaviors.Actions;

/// <summary>Durations of the statuses added by "Igniting" and "Chilling" hits.</summary>
[TuneGroup("riders")]
public sealed class RiderTuning
{
    [Tune("Igniting duration", TuneCategory.Combat, Min = 0.05, Max = 60, NormalMax = 10, Unit = "s", Help = "How long a hit with the Igniting genome burns the target. Hitting again refreshes it.")]
    public float IgniteS { get; init; } = 3;

    [Tune("Chilling duration", TuneCategory.Combat, Min = 0.05, Max = 60, NormalMax = 10, Unit = "s", Help = "How long a hit with the Chilling genome slows the target. Hitting again refreshes it.")]
    public float ChillS { get; init; } = 2;
}

/// <summary>Helpers for applying timed statuses consistently (strongest wins, duration refreshes).</summary>
public static class StatusEffects
{
    /// <summary>On-hit riders (ignite, chill), shared by actions and hazards.</summary>
    public static void Riders(World world, Entity target, Entity sourceRoot, float igniteDps, float chillPct)
    {
        if (igniteDps <= 0 && chillPct <= 0) return;
        var tuning = world.Content.Tuning.Get<RiderTuning>();
        if (igniteDps > 0) Burn(target, sourceRoot, igniteDps, tuning.IgniteS);
        if (chillPct > 0) Slow(target, chillPct, tuning.ChillS);
    }

    public static void Burn(Entity target, Entity sourceRoot, float dps, float duration)
    {
        var s = target.Status;
        if (dps >= s.BurnDps) { s.BurnDps = dps; s.BurnSource = sourceRoot; }
        s.BurnTime = MathF.Max(s.BurnTime, duration);
    }

    public static void Slow(Entity target, float pct, float duration)
    {
        var s = target.Status;
        s.SlowPct = MathF.Max(s.SlowPct, MathF.Min(pct, 90));
        s.SlowTime = MathF.Max(s.SlowTime, duration);
    }

    public static void Stun(Entity target, float seconds) =>
        target.Status.StunTime = MathF.Max(target.Status.StunTime, MathF.Min(seconds, 3f));

    public static void Haste(Entity target, float pct, float duration)
    {
        target.Status.HastePct = MathF.Max(target.Status.HastePct, pct);
        target.Status.HasteTime = MathF.Max(target.Status.HasteTime, duration);
    }
}
