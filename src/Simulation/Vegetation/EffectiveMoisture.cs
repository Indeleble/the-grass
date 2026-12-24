namespace TheGrass.Simulation.Vegetation;

/// <summary>The moisture a plant feels, which follows that of the ground with a memory (vegetation F1).</summary>
public static class EffectiveMoisture
{
    public static double CatchUp(double elapsedDays, double memoryDays) => 0;

    public static double Next(double effectivePct, double rootPct, double catchUp) => 0;
}
