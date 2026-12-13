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

    // What each face still owes in fractions of a unit (see SurfaceFlux). A load that dropped it would not
    // continue as the game it saved (ADR-0001 D16).
    private readonly int[] _remainders;

    public WaterState(GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Shape = shape;
        _water = new int[shape.CellCount];
        _flows = new float[shape.FaceCount];
        _remainders = new int[shape.FaceCount];
    }

    internal int RemainderAt(FaceIndex face) => _remainders[face.Value];

    internal void SetRemainder(FaceIndex face, int remainder) => _remainders[face.Value] = remainder;

    // A cell with the water of another state and its two faces still.
    internal void StillCell(int cell, WaterState water)
    {
        _water[cell] = water._water[cell];
        // Array.Clear, so that no single precision value shows up here (ADR-0004).
        Array.Clear(_flows, cell * 2, 2);
        Array.Clear(_remainders, cell * 2, 2);
    }

    internal void CopyFrom(WaterState source)
    {
        Array.Copy(source._water, _water, _water.Length);
        Array.Copy(source._flows, _flows, _flows.Length);
        Array.Copy(source._remainders, _remainders, _remainders.Length);
    }

    public GridShape Shape { get; }

    public void CopyTo(Span<int> water, Span<uint> flowBits, Span<int> remainders) =>
        throw new NotImplementedException();

    public void LoadFrom(ReadOnlySpan<int> water, ReadOnlySpan<uint> flowBits, ReadOnlySpan<int> remainders) =>
        throw new NotImplementedException();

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
