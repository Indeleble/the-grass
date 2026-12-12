using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.World.Terrain;

// The version of one group of layers of a chunk (ADR-0008 D7).
internal readonly record struct ChunkVersionRow(TerrainLayerGroup Group, TerrainChunk Chunk, long Version);

/// <summary>
/// Notes what the commands change and, as phase 1 closes, publishes it and gives every touched chunk the number
/// of the step as its version (ADR-0008 D7). The cost grows with what changed, never with the map.
/// </summary>
public sealed class TerrainChangeRecorder : IStepProcess
{
    private static readonly Comparison<CellIndex> ByCell = (left, right) => left.Value.CompareTo(right.Value);
    private static readonly Comparison<FaceIndex> ByFace = (left, right) => left.Value.CompareTo(right.Value);
    private static readonly Comparison<TerrainChunk> ByChunk = (left, right) => left.Value.CompareTo(right.Value);

    private readonly GridShape _shape;

    // One flat array of versions per group of layers.
    private readonly long[][] _versions;

    // What changed since the last publication, with repeats and in the order of arrival.
    private readonly List<CellIndex> _cells = [];
    private readonly List<FaceIndex> _faces = [];
    private readonly List<(TerrainChunk Chunk, TerrainLayerGroup Group)> _marks = [];

    internal TerrainChangeRecorder(GridShape shape)
    {
        _shape = shape;
        _versions = new long[Enum.GetValues<TerrainLayerGroup>().Length][];
        for (var group = 0; group < _versions.Length; group++)
        {
            _versions[group] = new long[shape.ChunkCount];
        }
    }

    // Last in phase 1: no command applies after the set is published.
    public ProcessDescriptor Descriptor { get; } =
        new("terrain.changes", StepPhase.Commands, Cadence.EveryStep, [], [], Anchor.Last);

    public TerrainChangeSet Changes { get; } = new();

    public void Run(in StepContext context)
    {
        Changes.Step = context.Step;
        Changes.Cells.Clear();
        Changes.Cells.AddRange(_cells);
        SortWithoutRepeats(Changes.Cells, ByCell);

        Changes.Faces.Clear();
        Changes.Faces.AddRange(_faces);
        SortWithoutRepeats(Changes.Faces, ByFace);

        Changes.Chunks.Clear();
        foreach (var (chunk, group) in _marks)
        {
            _versions[(int)group][chunk.Value] = context.Step;
            Changes.Chunks.Add(chunk);
        }

        SortWithoutRepeats(Changes.Chunks, ByChunk);

        _cells.Clear();
        _faces.Clear();
        _marks.Clear();
    }

    internal long VersionOf(TerrainChunk chunk, TerrainLayerGroup group)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, _shape.ChunkCount, nameof(chunk));

        return _versions[(int)group][chunk.Value];
    }

    /// <summary>The chunks that have changed at some step, ordered by group and chunk, for a save.</summary>
    internal ChunkVersionRow[] VersionsToSave() =>
    [
        .. _versions.SelectMany((chunks, group) => chunks
            .Select((version, chunk) =>
                new ChunkVersionRow((TerrainLayerGroup)group, new TerrainChunk(chunk), version))
            .Where(row => row.Version > 0)),
    ];

    // Only for a load, which notes no change.
    internal void Restore(in ChunkVersionRow row) => _versions[(int)row.Group][row.Chunk.Value] = row.Version;

    internal int GroupCount => _versions.Length;

    /// <summary>Notes a dig or a fill, which moves both the surface and the column of the cell.</summary>
    internal void ColumnChanged(CellIndex cell)
    {
        ReliefChanged(cell);
        _marks.Add((_shape.ChunkOf(cell), TerrainLayerGroup.Column));
    }

    /// <summary>Notes a change of the effective elevation of the cell.</summary>
    internal void ReliefChanged(CellIndex cell)
    {
        _cells.Add(cell);
        _marks.Add((_shape.ChunkOf(cell), TerrainLayerGroup.Relief));
    }

    /// <summary>Notes a channel put, changed or removed; the chunk of a face is that of the cell that owns it.
    /// </summary>
    internal void FaceChanged(FaceIndex face, CellIndex owner)
    {
        _faces.Add(face);
        _marks.Add((_shape.ChunkOf(owner), TerrainLayerGroup.Faces));
    }

    internal void OccupancyChanged(CellIndex cell) =>
        _marks.Add((_shape.ChunkOf(cell), TerrainLayerGroup.Occupancy));

    private static void SortWithoutRepeats<T>(List<T> items, Comparison<T> order)
        where T : struct, IEquatable<T>
    {
        items.Sort(order);
        var kept = 0;
        for (var at = 0; at < items.Count; at++)
        {
            if (kept == 0 || !items[at].Equals(items[kept - 1]))
            {
                items[kept++] = items[at];
            }
        }

        items.RemoveRange(kept, items.Count - kept);
    }
}
