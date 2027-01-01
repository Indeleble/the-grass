using System;
using Godot;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The storage buffers of the water state on the main rendering device, all 32-bit words: two copies of the water
/// per cell and of the flow bits and the remainder per face, which swap at the end of each substep as the twin's
/// two states do; the bed per cell, the units each face moves and the activation of each chunk. Storage buffers
/// are neither filtered nor normalised, so the bits that go up are the bits that come down (CA-HID029-3).
/// </summary>
internal sealed class GpuWaterBuffers : IDisposable
{
    // The ACTIVE bit of the chunk state of water_step.glsl.
    private const uint ChunkActive = 1;

    private readonly RenderingDevice _device;
    private readonly int _chunkCount;
    private readonly int _faceCount;
    private readonly Rid[] _water;
    private readonly Rid[] _flowBits;
    private readonly Rid[] _remainders;
    private readonly Rid _bed;
    private readonly Rid _moves;
    private readonly Rid _chunkState;
    private readonly Rid _chunkMarks;

    /// <exception cref="InvalidOperationException">The device could not create a buffer.</exception>
    public GpuWaterBuffers(RenderingDevice device, GridShape shape, int[] bedUnits)
    {
        _device = device;
        _chunkCount = shape.ChunkCount;
        _faceCount = shape.FaceCount;
        _water = [Create(shape.CellCount, null), Create(shape.CellCount, null)];
        _flowBits = [Create(shape.FaceCount, null), Create(shape.FaceCount, null)];
        _remainders = [Create(shape.FaceCount, null), Create(shape.FaceCount, null)];
        _bed = Create(shape.CellCount, Bytes(bedUnits));
        _moves = Create(shape.FaceCount, null);
        _chunkState = Create(shape.ChunkCount, null);
        _chunkMarks = Create(shape.ChunkCount, null);
        if (!Array.TrueForAll(All(), buffer => buffer.IsValid))
        {
            Dispose();
            throw new InvalidOperationException("The rendering device could not create the buffers of the water.");
        }
    }

    /// <summary>The copy that holds the state between substeps: 0 or 1.</summary>
    public int Current { get; private set; }

    /// <summary>The water of every cell in the current copy, which the sources of a step change in place.</summary>
    public Rid Water => _water[Current];

    /// <summary>The bindings of set 0 of water_step.glsl that read copy <paramref name="now"/> and write the other.
    /// </summary>
    public Rid[] StateBindings(int now) =>
    [
        _water[now], _water[1 - now], _flowBits[now], _flowBits[1 - now], _remainders[now], _remainders[1 - now],
        _bed, _moves, _chunkState, _chunkMarks,
    ];

    /// <summary>The end of a substep: what was written is now the state.</summary>
    public void Swap() => Current = 1 - Current;

    /// <summary>
    /// Both copies, one update per buffer, and every chunk active until the first refresh (rule 4 of the
    /// activation): nothing is inherited from the state before.
    /// </summary>
    public void Upload(int[] water, uint[] flowBits, int[] remainders)
    {
        Current = 0;
        foreach (var copy in (ReadOnlySpan<int>)[0, 1])
        {
            Update(_water[copy], water, 0);
            Update(_flowBits[copy], flowBits, 0);
            Update(_remainders[copy], remainders, 0);
        }

        var active = new uint[_chunkCount];
        Array.Fill(active, ChunkActive);
        Update(_chunkState, active, 0);
    }

    /// <summary>One blocking read per buffer of the current copy, into arrays of the length of the map.</summary>
    public void Download(int[] water, uint[] flowBits, int[] remainders)
    {
        Read(_water[Current], water);
        Read(_flowBits[Current], flowBits);
        Read(_remainders[Current], remainders);
    }

    /// <summary>The bed of one cell, in water units of depth.</summary>
    public void UpdateBed(int cell, int units) => Update(_bed, new[] { units }, cell);

    /// <summary>One blocking read of the bed, into an array of the length of the map.</summary>
    public void DownloadBed(int[] units) => Read(_bed, units);

    /// <summary>Blocking: the chunks the last refresh left active, ascending.</summary>
    public int[] ActiveChunks()
    {
        var state = new uint[_chunkCount];
        Read(_chunkState, state);

        return Array.FindAll(Indices(_chunkCount), chunk => (state[chunk] & ChunkActive) != 0);
    }

    /// <summary>Puts the inputs of the carry probe where pass 7 of water_step.glsl reads them.</summary>
    public void UploadCarryProbe(float[] movements, int[] remainders, int[] caps)
    {
        Update(_flowBits[Current], movements, 0);
        Update(_remainders[Current], remainders, 0);
        Update(_moves, caps, 0);
    }

    /// <summary>Blocking: what pass 7 wrote, the units in the moves and the remainders in the other copy.</summary>
    public (int[] Units, int[] Remainders) ReadCarryProbe(int count)
    {
        var moves = new int[_faceCount];
        var remainders = new int[_faceCount];
        Read(_moves, moves);
        Read(_remainders[1 - Current], remainders);

        return (moves[..count], remainders[..count]);
    }

    public void Dispose()
    {
        // Freeing an invalid RID is skipped: a failed creation still disposes what it made.
        foreach (var buffer in All())
        {
            if (buffer.IsValid)
            {
                _device.FreeRid(buffer);
            }
        }
    }

    private Rid[] All() =>
    [
        _water[0], _water[1], _flowBits[0], _flowBits[1], _remainders[0], _remainders[1], _bed, _moves,
        _chunkState, _chunkMarks,
    ];

    private static int[] Indices(int count)
    {
        var indices = new int[count];
        for (var i = 0; i < count; i++)
        {
            indices[i] = i;
        }

        return indices;
    }

    // Zeroed without data: a solver that has loaded nothing is dry, as the twin, and not what the device held.
    private Rid Create(int words, byte[]? data) =>
        _device.StorageBufferCreate((uint)(words * sizeof(int)), data ?? new byte[words * sizeof(int)]);

    private void Update(Rid buffer, Array words, int firstWord)
    {
        var bytes = Bytes(words);
        var error = _device.BufferUpdate(buffer, (uint)(firstWord * sizeof(int)), (uint)bytes.Length, bytes);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The water buffer could not be updated: {error}.");
        }
    }

    private void Read(Rid buffer, Array words)
    {
        var bytes = _device.BufferGetData(buffer);
        if (bytes.Length != Buffer.ByteLength(words))
        {
            throw new InvalidOperationException(
                $"The water buffer gave {bytes.Length} bytes; {Buffer.ByteLength(words)} were expected.");
        }

        Buffer.BlockCopy(bytes, 0, words, 0, bytes.Length);
    }

    // Raw bytes, never numbers: the flows cross as their bits (ADR-0004).
    private static byte[] Bytes(Array words)
    {
        var bytes = new byte[Buffer.ByteLength(words)];
        Buffer.BlockCopy(words, 0, bytes, 0, bytes.Length);

        return bytes;
    }
}
