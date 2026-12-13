using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>What a node of a plan is, once resolved against the network.</summary>
public enum RoadStopKind : byte
{
    /// <summary>A node the plan adds where nothing was.</summary>
    NewNode = 0,

    /// <summary>A node of the network the plan joins.</summary>
    ExistingNode = 1,

    /// <summary>A node the plan adds on an existing section, which it shares: a T or an X.</summary>
    OnSection = 2,
}

/// <summary>A node of a plan section, in the order of its stroke.</summary>
/// <param name="EntityId">The node id for an existing node, the section id for one on a section, else zero.</param>
/// <param name="HeightTenthMm">The height the node takes, if the plan or the network fixes it.</param>
/// <param name="IsJoinedNearby">The stroke was moved onto an existing node near it (roads rule 1).</param>
public readonly record struct RoadStop(
    RoadStopKind Kind, Mm2 Position, long EntityId, int? HeightTenthMm, bool IsJoinedNearby);

/// <summary>A section of the plan resolved: its nodes and its axis, which goes through all of them.</summary>
/// <param name="StopVertices">The index in <paramref name="Axis"/> of each stop.</param>
public sealed record RoadSectionTopology(
    ImmutableArray<RoadStop> Stops, ImmutableArray<Mm2> Axis, ImmutableArray<int> StopVertices);

/// <summary>
/// Where the nodes of a plan go: its ends, its crossings with the network and the nodes it joins on its way
/// (roads rule 1). Pure: it reads the network and the rules and changes nothing.
/// </summary>
public static class RoadPlanTopology
{
    /// <summary>One resolved section per section of the plan, in the same order.</summary>
    public static ImmutableArray<RoadSectionTopology> Resolve(
        RoadPlan plan, IRoadNetworkReader roads, IRoadRulesReader rules) => throw new NotImplementedException();
}
