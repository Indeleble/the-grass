using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Preview;

/// <summary>The road network of a capture, read as the network of the state is: through the published object the
/// capture refers to.</summary>
public sealed class CaptureRoadReader : IRoadNetworkReader
{
    private readonly PublishedRoadNetwork _roads;

    public CaptureRoadReader(WorldCapture capture)
        : this(RoadsOf(capture))
    {
    }

    /// <summary>The network of a publication itself, as the ghost of the tools reads it near the cursor in the frame
    /// (ADR-0016 D6), with no capture of the chunks.</summary>
    public CaptureRoadReader(PublishedRoadNetwork roads)
    {
        ArgumentNullException.ThrowIfNull(roads);
        _roads = roads;
    }

    public RoadNode Node(RoadNodeId id)
    {
        var node = _roads.Node(id.Value);

        return new RoadNode(id, node.Position, node.HeightTenthMm);
    }

    /// <summary>The section as published. The publication does not carry the stroke the section was drawn with, so
    /// it is the polyline of the sampled axis, which has the same shape to the resolution of the sampling.</summary>
    public RoadSection Section(RoadSectionId id)
    {
        var section = _roads.Section(id.Value);

        return new RoadSection(
            id,
            new RoadId(section.Road),
            new RoadNodeId(section.Start),
            new RoadNodeId(section.End),
            section.TypeId,
            section.WidthMm,
            (RoadPlanMode)section.PlanMode,
            (RoadProfileMode)section.ProfileMode,
            PolylineOf(_roads.Axis(id.Value).Span, section),
            new RoadSectionCondition(StateOf(section.State), section.HasStarted, section.IsCut));
    }

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => _roads.Axis(id.Value);

    public ReadOnlySpan<FootbridgePier> PiersOf(RoadSectionId id) => _roads.PiersOf(id.Value).Span;

    // A section with no length (its nodes coincide and its axis never got two distinct points) has no geometry to
    // query and no stroke to read, so the query leaves it out instead of handing consumers a section they cannot read.
    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) =>
        [.. _roads.SectionsNear(min, max).Where(id => !HasNoLength(id)).Select(id => new RoadSectionId(id))];

    private static PublishedRoadNetwork RoadsOf(WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        return capture.Roads;
    }

    private bool HasNoLength(long id)
    {
        var section = _roads.Section(id);

        return _roads.Node(section.Start).Position == _roads.Node(section.End).Position
            && !HasTwoDistinctPoints(_roads.Axis(id).Span);
    }

    private static bool HasTwoDistinctPoints(ReadOnlySpan<Mm2> axis)
    {
        foreach (var position in axis)
        {
            if (position != axis[0])
            {
                return true;
            }
        }

        return false;
    }

    // A stroke has two points at least: a published axis with fewer distinct ones (a section that never got its
    // samples) is read as the straight line between the nodes the section joins.
    private Stroke PolylineOf(ReadOnlySpan<Mm2> axis, PublishedRoadSection section)
    {
        var points = new List<StrokePoint>(axis.Length);
        foreach (var position in axis)
        {
            if (points.Count == 0 || points[^1].Position != position)
            {
                points.Add(new StrokePoint(position));
            }
        }

        if (points.Count < 2)
        {
            points = [new(_roads.Node(section.Start).Position), new(_roads.Node(section.End).Position)];
        }

        return new Stroke(points.ToArray(), new Primitive[points.Count - 1]);
    }

    private static RoadSectionState StateOf(PublishedRoadSectionState state) => state switch
    {
        PublishedRoadSectionState.ConfirmedNotStarted => RoadSectionState.ConfirmedNotStarted,
        PublishedRoadSectionState.UnderConstruction => RoadSectionState.UnderConstruction,
        PublishedRoadSectionState.Blocked => RoadSectionState.Blocked,
        PublishedRoadSectionState.Built => RoadSectionState.Built,
        PublishedRoadSectionState.Cut => RoadSectionState.Cut,
        PublishedRoadSectionState.BeingReplaced => RoadSectionState.BeingReplaced,
        PublishedRoadSectionState.Dismantling => RoadSectionState.Dismantling,
        PublishedRoadSectionState.Cancelled => RoadSectionState.Cancelled,
        PublishedRoadSectionState.Split => RoadSectionState.Split,
        PublishedRoadSectionState.Dismantled => RoadSectionState.Dismantled,
        PublishedRoadSectionState.Replaced => RoadSectionState.Replaced,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The published state has no state."),
    };
}
