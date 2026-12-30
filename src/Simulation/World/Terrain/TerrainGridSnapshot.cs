using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The copy of the grid a save writes while the simulation goes on (ADR-0012 D9). It copies the
/// whole surface because the hash of the save is taken from it.</summary>
internal sealed class TerrainGridSnapshot : ISaveSnapshot
{
    private readonly GridShape _shape;
    private readonly IReadOnlyList<string> _substrateIds;
    private readonly ReadOnlyMemory<int> _editedChunks;
    private readonly ReadOnlyMemory<int> _surface;
    private readonly ReadOnlyMemory<FillStratumRow> _fills;
    private readonly ReadOnlyMemory<ObstacleRiseRow> _rises;
    private readonly ReadOnlyMemory<FaceChannelRow> _channels;
    private readonly ReadOnlyMemory<ChunkVersionRow> _versions;

    public TerrainGridSnapshot(in TerrainStateView live, ISnapshotArena arena)
    {
        _shape = live.Shape;

        // The list never changes.
        _substrateIds = live.SubstrateIds;
        _editedChunks = arena.Copy(live.EditedChunks);
        _surface = arena.Copy(live.Surface);
        _fills = arena.Copy(live.Fills);
        _rises = arena.Copy(live.Rises);
        _channels = arena.Copy(live.Channels);
        _versions = arena.Copy(live.Versions);
    }

    public void WriteState(ICanonicalWriter writer) => TerrainStateWriter.Hashed(writer, View());

    public void ExportState(ICanonicalWriter writer) => TerrainStateWriter.Exported(writer, View());

    private TerrainStateView View() => new()
    {
        Shape = _shape,
        SubstrateIds = _substrateIds,
        EditedChunks = _editedChunks.Span,
        Surface = _surface.Span,
        Fills = _fills.Span,
        Rises = _rises.Span,
        Channels = _channels.Span,
        Versions = _versions.Span,
    };
}

// The state of the grid to write, over its live memory or over a copy of it.
internal readonly ref struct TerrainStateView
{
    public required GridShape Shape { get; init; }

    /// <summary>Ascending; only a save writes them.</summary>
    public ReadOnlySpan<int> EditedChunks { get; init; }

    public required ReadOnlySpan<int> Surface { get; init; }

    public required IReadOnlyList<string> SubstrateIds { get; init; }

    public required ReadOnlySpan<FillStratumRow> Fills { get; init; }

    public required ReadOnlySpan<ObstacleRiseRow> Rises { get; init; }

    public required ReadOnlySpan<FaceChannelRow> Channels { get; init; }

    /// <summary>Only a save writes them: the versions of the chunks, ordered by group and chunk.</summary>
    public ReadOnlySpan<ChunkVersionRow> Versions { get; init; }
}

// The marks of a channel in the canonical form, all in one byte: a row without an intake keeps the bytes, and so the
// hash, it had when that byte was only the conduit flag.
[Flags]
internal enum FaceChannelMarks : byte
{
    None = 0,
    Conduit = 1,
    Intake = 2,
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

    // What a save holds: of the surface, only the edited chunks, which it lists; the rest is regenerated.
    public static void Exported(ICanonicalWriter writer, in TerrainStateView state)
    {
        var side = state.Shape.ChunkSideCells;
        writer.WriteCount(state.EditedChunks.Length);
        foreach (var chunk in state.EditedChunks)
        {
            writer.Write(chunk);
            var firstCell = ChunkCells.FirstOf(state.Shape, new TerrainChunk(chunk));
            for (var row = 0; row < side; row++)
            {
                Ints(writer, state.Surface.Slice(firstCell + (row * state.Shape.WidthCells), side));
            }
        }

        SparseLayers(writer, state);
        Versions(writer, state.Versions);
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

    private static void Versions(ICanonicalWriter writer, ReadOnlySpan<ChunkVersionRow> rows)
    {
        writer.WriteCount(rows.Length);
        foreach (var row in rows)
        {
            writer.Write((byte)row.Group);
            writer.Write(row.Chunk.Value);
            writer.Write(row.Version);
        }
    }

    private static FaceChannelMarks MarksOf(in FaceChannelRow row) =>
        (row.IsConduit ? FaceChannelMarks.Conduit : FaceChannelMarks.None)
        | (row.IsIntake ? FaceChannelMarks.Intake : FaceChannelMarks.None);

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
            writer.Write((byte)MarksOf(row));
        }
    }
}
