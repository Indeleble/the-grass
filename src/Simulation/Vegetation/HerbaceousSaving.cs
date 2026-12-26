using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Vegetation;

// The three layers whole, one after the other, in the canonical order of the cells (ADR-0002 D11, ADR-0008 D1). The
// save has the bytes of the hash.
public sealed partial class HerbaceousLayer : ISavableState
{
    public string SystemId => "vegetation.herbaceous";

    public int StateVersion => 1;

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        Write(writer, _cover, _dry, _effectiveMoisture);
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);

        return new Snapshot(
            arena.Copy<ushort>(_cover), arena.Copy<ushort>(_dry), arena.Copy<ushort>(_effectiveMoisture));
    }

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, StateVersion);
        var cells = reader.ReadCount();
        if (cells != Shape.CellCount)
        {
            throw new InvalidDataException(
                $"System '{SystemId}' cannot load {cells} cells on a map of {Shape.CellCount}.");
        }

        var cover = ReadLayer(reader, FullCover, "cover");
        var dry = ReadLayer(reader, ushort.MaxValue, "dry biomass");
        var moisture = ReadLayer(reader, FullMoisture, "moisture");

        // Last, so that a load that fails changes nothing.
        cover.CopyTo(_cover, 0);
        dry.CopyTo(_dry, 0);
        moisture.CopyTo(_effectiveMoisture, 0);
    }

    // The layers are all there is.
    public void RebuildDerived(ILoadContext context)
    {
    }

    private static void Write(
        ICanonicalWriter writer, ReadOnlySpan<ushort> cover, ReadOnlySpan<ushort> dry, ReadOnlySpan<ushort> moisture)
    {
        writer.WriteCount(cover.Length);
        writer.WriteBlock(cover);
        writer.WriteBlock(dry);
        writer.WriteBlock(moisture);
    }

    // As WriteBlock wrote it, which refuses any machine whose memory is not little-endian.
    private ushort[] ReadLayer(ICanonicalReader reader, int most, string what)
    {
        var layer = new ushort[Shape.CellCount];
        reader.ReadBytes(MemoryMarshal.AsBytes(layer.AsSpan()));
        var worst = layer.Max();

        return worst <= most
            ? layer
            : throw new InvalidDataException($"System '{SystemId}' cannot load a {what} of {worst} units.");
    }

    private sealed class Snapshot(
        ReadOnlyMemory<ushort> cover, ReadOnlyMemory<ushort> dry, ReadOnlyMemory<ushort> moisture) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, cover.Span, dry.Span, moisture.Span);
    }
}
