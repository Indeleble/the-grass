using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Publication;

/// <summary>One value per state of a confirmed road section, so that the view can filter what it draws.</summary>
public enum PublishedRoadSectionState : byte
{
    ConfirmedNotStarted,
    UnderConstruction,
    Blocked,
    Built,
    Cut,
    BeingReplaced,
    Dismantling,
    Cancelled,
    Split,
    Dismantled,
    Replaced,
}

public enum PublishedRoadPlanMode : byte
{
    Straight,
    Freehand,
    Curve,
}

public enum PublishedRoadProfileMode : byte
{
    FollowTerrain,
    FixedGrade,
}

public readonly record struct PublishedRoadNode(long Id, Mm2 Position, int HeightTenthMm);

/// <summary>A section as published.</summary>
/// <param name="TypeId">The content id of the road type.</param>
/// <param name="HasStarted">Work on the section has begun.</param>
/// <param name="IsCut">The water holds it cut while it is being replaced or dismantled.</param>
public readonly record struct PublishedRoadSection(
    long Id,
    long Road,
    long Start,
    long End,
    int TypeId,
    int WidthMm,
    PublishedRoadPlanMode PlanMode,
    PublishedRoadProfileMode ProfileMode,
    PublishedRoadSectionState State,
    bool HasStarted,
    bool IsCut)
{
    /// <summary>The id of the section whose works will replace this one; null unless it is being replaced.</summary>
    public long? ReplacedBy { get; init; }

    /// <summary>The id of its terraforming order, ended or not; null if it has none.</summary>
    public long? WorkOrder { get; init; }
}

/// <summary>
/// The road network of one step, shared by reference (ADR-0010, note of 2026-12-02). Nodes and sections are in
/// ascending id order, final sections included.
/// </summary>
public sealed class PublishedRoadNetwork : SharedSnapshot
{
    private readonly PublishedRoadNode[] _nodes;
    private readonly PublishedRoadSection[] _sections;
    // Both in the order of the arrays above, so that an id is found by binary search.
    private readonly long[] _nodeIds;
    private readonly long[] _sectionIds;
    private readonly Mm2[][] _axes;
    private readonly IReadOnlySet<Mm2>[] _stops;
    private readonly long[][] _sectionsByChunk;
    private readonly FootbridgePier[][] _piers;
    private readonly int _chunksX;
    private readonly int _chunksZ;
    private readonly int _chunkSideMm;

    internal PublishedRoadNetwork(
        PublishedRoadNode[] nodes,
        PublishedRoadSection[] sections,
        Mm2[][] axes,
        IReadOnlySet<Mm2>[] stops,
        (int X, int Z, int SideMm, long[][] Sections) chunks,
        FootbridgePier[][]? piers = null)
    {
        // A network of no footbridge may give none.
        _piers = piers ?? [.. sections.Select(_ => Array.Empty<FootbridgePier>())];
        (_nodes, _sections, _axes, _stops) = (nodes, sections, axes, stops);
        (_chunksX, _chunksZ, _chunkSideMm, _sectionsByChunk) = chunks;
        _nodeIds = [.. nodes.Select(node => node.Id)];
        _sectionIds = [.. sections.Select(section => section.Id)];
        Nodes = Array.AsReadOnly(nodes);
        Sections = Array.AsReadOnly(sections);
    }

    public IReadOnlyList<PublishedRoadNode> Nodes { get; }

    public IReadOnlyList<PublishedRoadSection> Sections { get; }

    /// <exception cref="InvalidOperationException">No such node.</exception>
    public PublishedRoadNode Node(long id) => _nodes[RowOf(_nodeIds, id, "node")];

    /// <exception cref="InvalidOperationException">No such section.</exception>
    public PublishedRoadSection Section(long id) => _sections[RowOf(_sectionIds, id, "section")];

    /// <summary>The sampled axis of a section, from its start node to its end node.</summary>
    /// <exception cref="InvalidOperationException">No such section.</exception>
    public ReadOnlyMemory<Mm2> Axis(long id) => _axes[RowOf(_sectionIds, id, "section")];

    /// <summary>
    /// The points of the stroke of a section that a branch of it does not run past (AxisBranch.StopsOf), so that
    /// the view reads a branch as the evaluator does (story 044).
    /// </summary>
    /// <exception cref="InvalidOperationException">No such section.</exception>
    public IReadOnlySet<Mm2> Stops(long id) => _stops[RowOf(_sectionIds, id, "section")];

    /// <summary>The pillars of a footbridge section, in the order of the network; none for any other one.</summary>
    /// <exception cref="InvalidOperationException">No such section.</exception>
    public ReadOnlyMemory<FootbridgePier> PiersOf(long id) => _piers[RowOf(_sectionIds, id, "section")];

    /// <summary>
    /// The sections not in a final state whose axis may pass through the box, in ascending id order: what the
    /// network of the state answered in that step.
    /// </summary>
    public IReadOnlyList<long> SectionsNear(Mm2 min, Mm2 max)
    {
        var found = new SortedSet<long>();
        var (west, east) = RoadNetwork.ChunkRange(min.X, max.X, _chunksX, _chunkSideMm);
        var (north, south) = RoadNetwork.ChunkRange(min.Z, max.Z, _chunksZ, _chunkSideMm);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                found.UnionWith(_sectionsByChunk[(z * _chunksX) + x]);
            }
        }

        return [.. found];
    }

    private static int RowOf(long[] ids, long id, string what)
    {
        var row = Array.BinarySearch(ids, id);

        return row >= 0 ? row : throw new InvalidOperationException($"There is no published road {what} {id}.");
    }
}
