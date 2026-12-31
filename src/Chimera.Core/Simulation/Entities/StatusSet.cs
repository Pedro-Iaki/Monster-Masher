using System.Numerics;

namespace Chimera.Core.Simulation.Entities;

/// <summary>Timed statuses on an entity. Simple fields keep the hot loop allocation free.</summary>
public sealed class StatusSet
{
    public float BurnDps, BurnTime, BurnTick;
    public Entity? BurnSource;
    public float SlowPct, SlowTime;
    public float HastePct, HasteTime;
    public float StunTime;
    public float DodgeBuffPct, DodgeBuffTime;
    public float Shield, ShieldTime;

    // Dash state (dash, charge)
    public float DashSpeed, DashTime;
    public bool DashUntilWall;
    public float DashTouchDamage;
    public readonly HashSet<int> DashHitIds = [];
    public Vector2 DashDirection;

    public bool Dashing => DashTime > 0;

    public void Tick(float dt)
    {
        BurnTime = MathF.Max(0, BurnTime - dt);
        if (BurnTime <= 0) { BurnDps = 0; BurnSource = null; }
        SlowTime = MathF.Max(0, SlowTime - dt);
        if (SlowTime <= 0) SlowPct = 0;
        HasteTime = MathF.Max(0, HasteTime - dt);
        if (HasteTime <= 0) HastePct = 0;
        StunTime = MathF.Max(0, StunTime - dt);
        DodgeBuffTime = MathF.Max(0, DodgeBuffTime - dt);
        if (DodgeBuffTime <= 0) DodgeBuffPct = 0;
        ShieldTime = MathF.Max(0, ShieldTime - dt);
        if (ShieldTime <= 0) Shield = 0;
        if (DashTime > 0)
        {
            DashTime = MathF.Max(0, DashTime - dt);
            if (DashTime <= 0) EndDash();
        }
    }

    public void EndDash()
    {
        DashTime = 0;
        DashUntilWall = false;
        DashTouchDamage = 0;
        DashHitIds.Clear();
    }
}
