namespace Chimera.Core.Simulation.Entities;

public sealed class Health(float max)
{
    public float Max { get; set; } = max;
    public float Current { get; set; } = max;
    public float Fraction => Max <= 0 ? 0 : Math.Clamp(Current / Max, 0, 1);
}
