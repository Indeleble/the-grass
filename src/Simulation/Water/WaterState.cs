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
    private const uint MinusZeroBits = 0x8000_0000;

    private readonly int[] _water;

    // Single precision is for storage only: the one exemption from the ban on float (ADR-0004, note of
    // 2026-12-02). This type is listed by name in the architecture test.
    private readonly float[] _flows;

    // What each face still owes in fractions of a unit (see SurfaceFlux). A load that dropped it would not
    // continue as the game it saved (ADR-0001 D16).
    private readonly int[] _remainders;

    // The second flow of the faces with channel, sparse and in face order (ADR-0020 D9): empty without channels.
    // Parallel arrays, as the float32 storage may only be in this type.
    private int[] _channelFaces = [];
    private float[] _channelFlows;
    private int[] _channelRemainders = [];

    public WaterState(GridShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Shape = shape;
        _water = new int[shape.CellCount];
        _flows = new float[shape.FaceCount];
        _remainders = new int[shape.FaceCount];

        // Not an empty array of the library: a generic call over float is outside the exemption.
        _channelFlows = new float[ChannelCount];
    }

    internal int RemainderAt(FaceIndex face) => _remainders[face.Value];

    // Unchecked: the solver writes it every substep, and FaceCarry always leaves it below a whole unit.
    internal void SetRemainder(FaceIndex face, int remainder) => _remainders[face.Value] = remainder;

    /// <summary>A remainder from outside the solver, such as a save, refused if it is a whole unit or more.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A remainder of 2³⁰ or more in absolute value.</exception>
    internal void LoadRemainder(FaceIndex face, int remainder)
    {
        ThrowIfNotARemainder(remainder);
        SetRemainder(face, remainder);
    }

    // A cell with the water of another state and its two faces still.
    internal void StillCell(int cell, WaterState water)
    {
        _water[cell] = water._water[cell];
        // Array.Clear, so that no single precision value shows up here (ADR-0004).
        Array.Clear(_flows, cell * 2, 2);
        Array.Clear(_remainders, cell * 2, 2);
    }

    /// <summary>The water alone: the faces and the soil stay as they are.</summary>
    internal void CopyWaterFrom(WaterState source) => Array.Copy(source._water, _water, _water.Length);

    /// <summary>The surface: the soil is copied by whoever computes it.</summary>
    internal void CopyFrom(WaterState source)
    {
        Array.Copy(source._water, _water, _water.Length);
        Array.Copy(source._flows, _flows, _flows.Length);
        Array.Copy(source._remainders, _remainders, _remainders.Length);
        CopyChannelsFrom(source);
    }

    internal void CopyChannelsFrom(WaterState source)
    {
        ChannelCount = source.ChannelCount;
        _channelFaces = source._channelFaces.AsSpan(0, ChannelCount).ToArray();
        _channelFlows = new float[ChannelCount];
        Array.Copy(source._channelFlows, _channelFlows, ChannelCount);
        _channelRemainders = source._channelRemainders.AsSpan(0, ChannelCount).ToArray();
    }

    /// <summary>How many faces have a channel.</summary>
    public int ChannelCount { get; private set; }

    /// <param name="position">From 0 to <see cref="ChannelCount"/>, in ascending order of face.</param>
    internal FaceIndex ChannelFaceAt(int position)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)position, (uint)ChannelCount, nameof(position));

        return new FaceIndex(_channelFaces[position]);
    }

    /// <summary>Gives the face a channel at rest; nothing changes if it already has one.</summary>
    internal void AddChannel(FaceIndex face)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(face.Value, _flows.Length, nameof(face));
        var found = FindChannel(face);
        if (found >= 0)
        {
            return;
        }

        var at = ~found;
        GrowChannels();
        var after = ChannelCount - at;
        Array.Copy(_channelFaces, at, _channelFaces, at + 1, after);
        Array.Copy(_channelFlows, at, _channelFlows, at + 1, after);
        Array.Copy(_channelRemainders, at, _channelRemainders, at + 1, after);
        _channelFaces[at] = face.Value;
        Array.Clear(_channelFlows, at, 1);
        _channelRemainders[at] = 0;
        ChannelCount++;
    }

    /// <summary>The row of the face has gone, and its flow with it.</summary>
    internal void RemoveChannel(FaceIndex face)
    {
        var at = FindChannel(face);
        if (at < 0)
        {
            return;
        }

        var after = ChannelCount - at - 1;
        Array.Copy(_channelFaces, at + 1, _channelFaces, at, after);
        Array.Copy(_channelFlows, at + 1, _channelFlows, at, after);
        Array.Copy(_channelRemainders, at + 1, _channelRemainders, at, after);
        ChannelCount--;
    }

    /// <summary>0 for a face without channel.</summary>
    internal double ChannelFlowAt(FaceIndex face)
    {
        var at = FindChannel(face);

        return at < 0 ? 0d : _channelFlows[at];
    }

    /// <exception cref="InvalidOperationException">The face has no channel.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A flow that does not fit in single precision.</exception>
    internal void SetChannelFlow(FaceIndex face, double flow)
    {
        var at = ExistingChannel(face);
        ThrowIfNotStorable(flow);

        _channelFlows[at] = (float)flow;

        // A still channel has one form in the hash and the save: never -0.
        if ((double)_channelFlows[at] == 0)
        {
            Array.Clear(_channelFlows, at, 1);
        }
    }

    internal int ChannelRemainderAt(FaceIndex face)
    {
        var at = FindChannel(face);

        return at < 0 ? 0 : _channelRemainders[at];
    }

    /// <exception cref="InvalidOperationException">The face has no channel.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A remainder of 2³⁰ or more in absolute value.</exception>
    internal void SetChannelRemainder(FaceIndex face, int remainder)
    {
        var at = ExistingChannel(face);
        ThrowIfNotARemainder(remainder);
        _channelRemainders[at] = remainder;
    }

    private int FindChannel(FaceIndex face) => Array.BinarySearch(_channelFaces, 0, ChannelCount, face.Value);

    private int ExistingChannel(FaceIndex face)
    {
        var at = FindChannel(face);

        return at >= 0 ? at : throw new InvalidOperationException($"Face {face.Value} has no channel.");
    }

    // Doubling, so that the whole table of a load goes in without copying it for every face.
    private void GrowChannels()
    {
        if (ChannelCount < _channelFaces.Length)
        {
            return;
        }

        var capacity = Math.Max(1, _channelFaces.Length * 2);
        Array.Resize(ref _channelFaces, capacity);

        // By hand, through Array: Array.Resize or a local of float would be outside the exemption.
        Array flows = _channelFlows;
        _channelFlows = new float[capacity];
        Array.Copy(flows, _channelFlows, ChannelCount);
        Array.Resize(ref _channelRemainders, capacity);
    }

    public GridShape Shape { get; }

    /// <summary>The water of the soil under the sheet; null in a game without soil water.</summary>
    public SoilWater? Soil { get; init; }

    /// <summary>
    /// What each chunk has percolated since the sums were last taken, in units of 4,096 f; empty in a game without
    /// soil water (ADR-0013 D10).
    /// </summary>
    internal uint[] PercolationByChunk { get; init; } = [];

    /// <summary>
    /// Copies the whole state into buffers of the caller, one call per buffer: the water of every cell, the flow
    /// of every face by its single precision bits, so that it never goes through double, and its remainder.
    /// </summary>
    /// <exception cref="ArgumentException">A buffer that is not the length of the map.</exception>
    public void CopyTo(int[] water, uint[] flowBits, int[] remainders)
    {
        ThrowIfNotTheMap(water, flowBits, remainders);

        _water.CopyTo(water, 0);
        CopyBits(_flows, flowBits);
        _remainders.CopyTo(remainders, 0);
    }

    /// <summary>
    /// Loads the whole state from buffers laid out as <see cref="CopyTo"/> writes them. Nothing changes if any
    /// value is rejected.
    /// </summary>
    /// <exception cref="ArgumentException">A buffer that is not the length of the map.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Negative water, a flow that is not finite, or a remainder of a whole unit or more.
    /// </exception>
    public void LoadFrom(int[] water, uint[] flowBits, int[] remainders)
    {
        ThrowIfNotTheMap(water, flowBits, remainders);
        ThrowIfAnyNegative(water);
        ThrowIfAnyNotFinite(flowBits);
        foreach (var remainder in remainders)
        {
            ThrowIfNotARemainder(remainder);
        }

        water.CopyTo(_water, 0);
        CopyBits(flowBits, _flows);
        remainders.CopyTo(_remainders, 0);
    }

    /// <summary>The flows of the faces with channel, in face order, the flow by its bits.</summary>
    /// <exception cref="ArgumentException">A buffer whose length is not <see cref="ChannelCount"/>.</exception>
    public void CopyChannelsTo(int[] faces, uint[] flowBits, int[] remainders)
    {
        ThrowIfNotOneEach(faces, flowBits, remainders);
        if (faces.Length != ChannelCount)
        {
            throw new ArgumentException($"The buffers hold {faces.Length} channels; there are {ChannelCount}.");
        }

        _channelFaces.AsSpan(0, ChannelCount).CopyTo(faces);
        Buffer.BlockCopy(_channelFlows, 0, flowBits, 0, ChannelCount * sizeof(uint));
        _channelRemainders.AsSpan(0, ChannelCount).CopyTo(remainders);
    }

    /// <summary>Replaces the channel flows with those of the buffers. Nothing changes if any is rejected.</summary>
    /// <exception cref="ArgumentException">Buffers of different lengths, or faces that do not ascend.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A face beyond the map, a flow that is not finite, or a remainder of a whole unit or more.
    /// </exception>
    public void LoadChannelsFrom(int[] faces, uint[] flowBits, int[] remainders)
    {
        ThrowIfNotOneEach(faces, flowBits, remainders);
        ThrowIfNotAscendingFaces(faces);
        ThrowIfAnyNotFinite(flowBits);
        foreach (var remainder in remainders)
        {
            ThrowIfNotARemainder(remainder);
        }

        // A still channel has one form in the hash and the save: never -0.
        var still = Array.ConvertAll(flowBits, bits => bits == MinusZeroBits ? 0u : bits);
        ChannelCount = faces.Length;
        _channelFaces = [.. faces];
        _channelFlows = new float[ChannelCount];
        CopyBits(still, _channelFlows);
        _channelRemainders = [.. remainders];
    }

    private static void ThrowIfNotOneEach(int[] faces, uint[] flowBits, int[] remainders)
    {
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(flowBits);
        ArgumentNullException.ThrowIfNull(remainders);
        if (flowBits.Length != faces.Length || remainders.Length != faces.Length)
        {
            throw new ArgumentException(
                $"There are {faces.Length} faces, {flowBits.Length} flows and {remainders.Length} remainders.");
        }
    }

    private void ThrowIfNotAscendingFaces(int[] faces)
    {
        var before = -1;
        foreach (var face in faces)
        {
            if (face <= before)
            {
                throw new ArgumentException("The faces of the channels do not ascend.", nameof(faces));
            }

            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(face, _flows.Length, nameof(faces));
            before = face;
        }
    }

    // A copy of raw bytes between arrays of 32 bits: the flows cross as bits, never as numbers (ADR-0004).
    private static void CopyBits(Array source, Array destination) =>
        Buffer.BlockCopy(source, 0, destination, 0, Buffer.ByteLength(source));

    private void ThrowIfNotTheMap(int[] water, uint[] flowBits, int[] remainders)
    {
        ArgumentNullException.ThrowIfNull(water);
        ArgumentNullException.ThrowIfNull(flowBits);
        ArgumentNullException.ThrowIfNull(remainders);
        if (water.Length != _water.Length || flowBits.Length != _flows.Length || remainders.Length != _remainders.Length)
        {
            throw new ArgumentException(
                $"The buffers hold {water.Length} cells, {flowBits.Length} flows and {remainders.Length} remainders; "
                + $"the map has {_water.Length} cells and {_flows.Length} faces.");
        }
    }

    private static void ThrowIfAnyNegative(int[] water)
    {
        foreach (var units in water)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(units, nameof(water));
        }
    }

    // FaceCarry adds a remainder and a fraction, both below 2³⁰ in absolute value, so that the sum fits in an int.
    private static void ThrowIfNotARemainder(int remainder)
    {
        if (remainder <= -WaterKernelCoefficients.RemainderScale || remainder >= WaterKernelCoefficients.RemainderScale)
        {
            throw new ArgumentOutOfRangeException(nameof(remainder), remainder, "A remainder is a whole unit or more.");
        }
    }

    // All the exponent bits set is an infinity or a NaN: what SetFlow rejects.
    private static void ThrowIfAnyNotFinite(uint[] flowBits)
    {
        const uint exponentBits = 0x7F80_0000;
        foreach (var bits in flowBits)
        {
            if ((bits & exponentBits) == exponentBits)
            {
                throw new ArgumentOutOfRangeException(nameof(flowBits), bits, "A flow is not finite.");
            }
        }
    }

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

        ThrowIfNotStorable(flow);

        _flows[face.Value] = (float)flow;
    }

    // Written so that NaN fails it too.
    private static void ThrowIfNotStorable(double flow)
    {
        if (!(Math.Abs(flow) <= MaxStorableFlow))
        {
            throw new ArgumentOutOfRangeException(nameof(flow), flow, "The flow does not fit in single precision.");
        }
    }
}
