using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>The readers of a test: a network, a terrain and what its earthworks would take.</summary>
internal sealed class RoadTestWorld(
    IRoadNetworkReader roads, ITerrainReader terrain, IRoadEarthworksReader? earthworks = null) : IWorldReaders
{
    public IRoadNetworkReader Roads => roads;

    public ITerrainReader Terrain => terrain;

    public IRoadEarthworksReader Earthworks { get; } = earthworks ?? new TestEarthworks();
}

/// <summary>Stands for terraforming: it keeps what it is asked and answers segments of the given work.</summary>
internal sealed class TestEarthworks(params long[] workMs) : IRoadEarthworksReader
{
    public List<(TargetCell[] Strip, ImmutableArray<JunctionPlatform> Platforms)> Asked { get; } = [];

    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> nodes = default)
    {
        Asked.Add((surface.ToArray(), platforms));
        return new(
            ReasonCode.None, [], [.. workMs.Select(ms => new SegmentDefinition(SegmentTask.Cut, new Duration(ms)))], []);
    }
}

/// <summary>A network of straight sections, whose axis is the line between their nodes.</summary>
internal sealed class RoadTestNetwork : IRoadNetworkReader
{
    private readonly RoadNetwork _network = new(4, 4, 64_000);
    private readonly RoadId _road;
    private readonly Dictionary<Mm2, RoadNodeId> _nodes = [];

    public RoadTestNetwork() => _road = _network.AddRoad();

    public void AddSection(Mm2 start, int startHeight, Mm2 end, int endHeight, int widthMm, RoadProfileMode profile)
    {
        var stroke = new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]);
        var from = NodeAt(start, startHeight);
        var to = NodeAt(end, endHeight);
        var id = _network.AddSection(new(_road, from, to, 0, widthMm, RoadPlanMode.Straight, profile, stroke));

        // A plan may only cut a road whose works are over (D78).
        _network.Transition(id, RoadSectionState.UnderConstruction);
        _network.Transition(id, RoadSectionState.Built);
    }

    // Sections that end at the same point share its node.
    private RoadNodeId NodeAt(Mm2 position, int height) => _nodes.TryGetValue(position, out var id)
        ? id
        : _nodes[position] = _network.AddNode(position, height);

    public RoadNode Node(RoadNodeId id) => _network.Node(id);

    public RoadSection Section(RoadSectionId id) => _network.Section(id);

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id)
    {
        var points = _network.Section(id).Stroke.Points;

        return new[] { points[0].Position, points[^1].Position };
    }

    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => _network.SectionIds;
}
