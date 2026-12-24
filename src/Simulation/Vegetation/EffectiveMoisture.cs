using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Vegetation;

/// <summary>The moisture a plant feels, which follows that of the ground with a memory (vegetation F1).</summary>
public static class EffectiveMoisture
{
    /// <returns>The part of the way to the moisture of the ground covered in that time.</returns>
    /// <remarks>Apart from <see cref="Next"/> so that it is computed once a day and not once a cell.</remarks>
    public static double CatchUp(double elapsedDays, double memoryDays) => 1 - DetMath.Exp(-elapsedDays / memoryDays);

    public static double Next(double effectivePct, double rootPct, double catchUp) =>
        effectivePct + ((rootPct - effectivePct) * catchUp);
}
