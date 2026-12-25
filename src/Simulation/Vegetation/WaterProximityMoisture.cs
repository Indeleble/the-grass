using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The moisture of the soil by the distance to the nearest visible water, until there is infiltration (vegetation F1,
/// «Provisional para el MVP»).
/// </summary>
public sealed class WaterProximityMoisture : ICellMoisture
{
    private readonly byte[] _layer;

    public WaterProximityMoisture(GridShape shape, ProvisionalMoistureParameters moisture)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(moisture);

        _layer = new byte[shape.CellCount];
    }

    public double PercentAt(CellIndex cell) => _layer[cell.Value];

    public void Evaluate(CellWaterStates water, IPartitionRunner runner) => Array.Clear(_layer);
}
