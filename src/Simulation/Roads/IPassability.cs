using System;

namespace TheGrass.Simulation.Roads;

/// <summary>A node of the walked surface (ADR-0014 D4): the index of the cell; deck nodes follow the cells.</summary>
public readonly record struct NodeId(int Value);

/// <summary>A connected zone, named after its least site index (ADR-0014 D5).</summary>
public readonly record struct ZoneId(int Value)
{
    public static ZoneId None => new(-1);
}

/// <summary>A step between neighbours, which is taken in both directions; From is the lower node.</summary>
public readonly record struct RouteStep(NodeId From, NodeId To);

/// <summary>Where a settler can walk and what it costs (ADR-0014). Read only for everyone but roads.</summary>
public interface IPassability
{
    /// <summary>False for nodes that are not neighbours.</summary>
    bool CanStep(NodeId origin, NodeId destination);

    /// <summary>Of the reference settler, in the direction of travel.</summary>
    /// <exception cref="InvalidOperationException">The step cannot be taken.</exception>
    long StepCostMs(NodeId origin, NodeId destination);

    /// <summary><see cref="ZoneId.None"/> if the node cannot be walked on.</summary>
    ZoneId ZoneOf(NodeId node);

    bool IsMainland(ZoneId zone);

    /// <summary>Each step once, ordered by From and then by To.</summary>
    ReadOnlySpan<RouteStep> StepsClosedThisStep { get; }

    /// <summary>Each step once, ordered by From and then by To.</summary>
    ReadOnlySpan<RouteStep> StepsOpenedThisStep { get; }

    /// <summary>Every node with a change of passability or of cost alone, in node order.</summary>
    ReadOnlySpan<NodeId> NodesChangedThisStep { get; }

    /// <summary>One bit for each sector with a changed node, sectors row by row.</summary>
    ReadOnlySpan<ulong> SectorsChangedThisStep { get; }

    /// <summary>Last step in which the grid changed. State.</summary>
    long RouteGridStep { get; }

    /// <summary>Step after the last day close that changed costs. State.</summary>
    long DailyChangeStep { get; }
}
