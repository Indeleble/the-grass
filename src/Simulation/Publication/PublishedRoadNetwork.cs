using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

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
    bool IsCut);

/// <summary>
/// The road network of one step, shared by reference (ADR-0010, note of 2026-12-02). Nodes and sections are in
/// ascending id order, final sections included.
/// </summary>
public sealed class PublishedRoadNetwork : SharedSnapshot
{
    public IReadOnlyList<PublishedRoadNode> Nodes => throw new NotImplementedException();

    public IReadOnlyList<PublishedRoadSection> Sections => throw new NotImplementedException();

    public PublishedRoadNode Node(long id) => throw new NotImplementedException();

    public PublishedRoadSection Section(long id) => throw new NotImplementedException();

    /// <summary>The sampled axis of a section, from its start node to its end node.</summary>
    public ReadOnlyMemory<Mm2> Axis(long id) => throw new NotImplementedException();

    /// <summary>
    /// The sections not in a final state whose axis may pass through the box, in ascending id order: what the
    /// network of the state answered in that step.
    /// </summary>
    public IReadOnlyList<long> SectionsNear(Mm2 min, Mm2 max) => throw new NotImplementedException();
}
