using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Water;

public sealed class LateralMoisture
{
    private readonly int _dryMoistureQ16;

    public LateralMoisture(SoilLayers layers, SoilWater soil, int dryMoistureQ16)
    {
        _dryMoistureQ16 = dryMoistureQ16;
    }

    public void Run(int naturalDaysQ16, WaterState sheet, ClosedFaces closed, IPartitionRunner runner)
    {
        _ = _dryMoistureQ16;
    }
}
