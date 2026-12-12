using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The water of the map: the amount of every cell in units of 0.1 L and the flow through its east and south
/// faces (ADR-0001 D4 and D16). A new state is dry and still.
/// </summary>
public sealed class WaterState
{
    private const double MaxStorableFlow = 3.4028234663852886E+38;

    private readonly int[] _water;

    // Single precision is for storage only: the one exemption from the ban on float (ADR-0004, note of
    // 2026-12-02). This type is listed by name in the architecture test.
    private readonly float[] _flows;

    public WaterState(GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Shape = shape;
        _water = new int[shape.CellCount];
        _flows = new float[shape.FaceCount];
    }

    public GridShape Shape { get; }

    public int WaterAt(CellIndex cell)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, _water.Length, nameof(cell));

        return _water[cell.Value];
    }

    public void SetWater(CellIndex cell, int units)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, _water.Length, nameof(cell));
        ArgumentOutOfRangeException.ThrowIfNegative(units);

        _water[cell.Value] = units;
    }

    public double FlowAt(FaceIndex face)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(face.Value, _flows.Length, nameof(face));

        return _flows[face.Value];
    }

    public void SetFlow(FaceIndex face, double flow)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(face.Value, _flows.Length, nameof(face));

        // Written so that NaN fails it too.
        if (!(Math.Abs(flow) <= MaxStorableFlow))
        {
            throw new ArgumentOutOfRangeException(nameof(flow), flow, "The flow does not fit in single precision.");
        }

        _flows[face.Value] = (float)flow;
    }
}
