using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terrain;

// The state of the grid to write, over its live memory or over a copy of it.
internal readonly ref struct TerrainStateView
{
    public required ReadOnlySpan<int> Surface { get; init; }

    public required IReadOnlyList<string> SubstrateIds { get; init; }

    public required ReadOnlySpan<FillStratumRow> Fills { get; init; }

    public required ReadOnlySpan<ObstacleRiseRow> Rises { get; init; }

    public required ReadOnlySpan<FaceChannelRow> Channels { get; init; }
}

// The one writer of the canonical form of the grid (ADR-0008 D3, D11).
internal static class TerrainStateWriter
{
    // What enters the hash: neither the base of the columns nor anything derived does.
    public static void Hashed(ICanonicalWriter writer, in TerrainStateView state)
    {
        Ints(writer, state.Surface);
        SparseLayers(writer, state);
    }

    // In one go where the memory already is the canonical form: there are millions of cells.
    private static void Ints(ICanonicalWriter writer, ReadOnlySpan<int> values)
    {
        if (BitConverter.IsLittleEndian)
        {
            writer.Write(MemoryMarshal.AsBytes(values));

            return;
        }

        foreach (var value in values)
        {
            writer.Write(value);
        }
    }

    private static void SparseLayers(ICanonicalWriter writer, in TerrainStateView state)
    {
        ContentIdList.Write(writer, state.SubstrateIds);
        Fills(writer, state);
        Rises(writer, state.Rises);
        Channels(writer, state.Channels);
    }

    // A substrate is written as its position in the list, never as its load integer.
    private static void Fills(ICanonicalWriter writer, in TerrainStateView state)
    {
        var ids = state.SubstrateIds;
        var ordered = ids.Order(StringComparer.Ordinal).ToList();
        var ordinals = ids.Select(id => (byte)ordered.IndexOf(id)).ToArray();

        writer.WriteCount(state.Fills.Length);
        foreach (var row in state.Fills)
        {
            writer.Write(row.Cell.Value);
            writer.Write(ordinals[row.Substrate]);
            writer.Write(row.Thickness);
            writer.Write(row.HasSoil);
        }
    }

    private static void Rises(ICanonicalWriter writer, ReadOnlySpan<ObstacleRiseRow> rows)
    {
        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write(row.Cell.Value);
            writer.Write(row.Rise);
        }
    }

    private static void Channels(ICanonicalWriter writer, ReadOnlySpan<FaceChannelRow> rows)
    {
        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write(row.Face.Value);
            writer.Write((int)row.WidthCm);
            writer.Write(row.BedUnits);
            writer.Write((int)row.LengthMm);
            writer.Write((int)row.OpeningPermille);
            writer.Write(row.IsConduit);
        }
    }
}
