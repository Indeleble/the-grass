using System;
using Godot;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The storage buffers of the water state on the main rendering device: water and bed per cell, flow bits and
/// remainder per face, all 32-bit words. Storage buffers are neither filtered nor normalised, so the bits that go
/// up are the bits that come down (CA-HID029-3).
/// </summary>
internal sealed class GpuWaterBuffers : IDisposable
{
    private readonly RenderingDevice _device;
    private readonly Rid _water;
    private readonly Rid _flowBits;
    private readonly Rid _remainders;
    private readonly Rid _bed;

    /// <exception cref="InvalidOperationException">The device could not create a buffer.</exception>
    public GpuWaterBuffers(RenderingDevice device, GridShape shape, int[] bedUnits)
    {
        _device = device;
        _water = Create(shape.CellCount, null);
        _flowBits = Create(shape.FaceCount, null);
        _remainders = Create(shape.FaceCount, null);
        _bed = Create(shape.CellCount, Bytes(bedUnits));
        if (!(_water.IsValid && _flowBits.IsValid && _remainders.IsValid && _bed.IsValid))
        {
            Dispose();
            throw new InvalidOperationException("The rendering device could not create the buffers of the water.");
        }
    }

    /// <summary>The water of every cell, which the sources of a step change in place.</summary>
    public Rid Water => _water;

    /// <summary>One update per buffer.</summary>
    public void Upload(int[] water, uint[] flowBits, int[] remainders)
    {
        Update(_water, water);
        Update(_flowBits, flowBits);
        Update(_remainders, remainders);
    }

    /// <summary>One blocking read per buffer, into arrays of the length of the map.</summary>
    public void Download(int[] water, uint[] flowBits, int[] remainders)
    {
        Read(_water, water);
        Read(_flowBits, flowBits);
        Read(_remainders, remainders);
    }

    public void Dispose()
    {
        // Freeing an invalid RID is skipped: a failed creation still disposes what it made.
        foreach (var buffer in (ReadOnlySpan<Rid>)[_water, _flowBits, _remainders, _bed])
        {
            if (buffer.IsValid)
            {
                _device.FreeRid(buffer);
            }
        }
    }

    private Rid Create(int words, byte[]? data) =>
        _device.StorageBufferCreate((uint)(words * sizeof(int)), data ?? []);

    private void Update(Rid buffer, Array words)
    {
        var bytes = Bytes(words);
        var error = _device.BufferUpdate(buffer, 0, (uint)bytes.Length, bytes);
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
