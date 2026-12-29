using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Slots of records that keep their flows when the block of a chunk moves.</summary>
public readonly record struct SlotRange(int From, int To, int Count);

/// <summary>What changed in the records of a chunk.</summary>
/// <param name="Moved">The cells with record changed: the block is another one, zero but for <paramref name="Kept"/>.
/// </param>
public sealed record RecordBlock(
    int Chunk, int Base, int Records, int Capacity, bool Moved, IReadOnlyList<SlotRange> Kept);

/// <summary>What the GPU has to change after a step's edits.</summary>
/// <param name="Headers">The chunks whose header changed, ascending.</param>
/// <param name="StillSlots">Face slots (record × 2 + side) whose flow and remainder go to zero.</param>
/// <param name="SlotsUsed">The records the buffers must hold.</param>
public sealed record ChannelUpload(
    IReadOnlyList<int> Headers, IReadOnlyList<RecordBlock> Blocks, IReadOnlyList<int> StillSlots, int SlotsUsed);

/// <summary>The channel table as the GPU holds it (ADR-0020 D3, TFx).</summary>
public sealed class GpuChannelRecords
{
    public const int HeaderWords = 12;
    public const int RecordWords = 4;

    public GpuChannelRecords(GridShape shape, IReadOnlyList<Elevation> bed)
    {
    }

#pragma warning disable CA1822 // Signatures only: the red of the story.
    public static IReadOnlyList<(FaceIndex Face, ChannelFace Channel)> Decode(
        GridShape shape, uint[] headers, uint[] records) => [];

    public void ThrowIfUnsupported(IReadOnlyList<ChannelEdit> edits)
    {
    }

    public ChannelUpload Apply(
        IReadOnlyList<BedElevationEdit> elevationEdits, IReadOnlyList<ChannelEdit> channelEdits) =>
        new([], [], [], 0);

    public void Clear()
    {
    }

    public uint[] HeaderOf(int chunk) => new uint[HeaderWords];

    public uint[] RecordsOf(int chunk) => new uint[RecordWords];

    public IEnumerable<(FaceIndex Face, int Slot)> Faces() => [];
#pragma warning restore CA1822
}
