using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Roads;

/// <summary>What one update of the route grid changed (ADR-0014 D3). Reused from step to step.</summary>
public sealed class RouteGridChanges
{
    private readonly List<RouteStep> _closed = [];
    private readonly List<RouteStep> _opened = [];
    private readonly List<NodeId> _nodes = [];

    public ReadOnlySpan<RouteStep> Closed => CollectionsMarshal.AsSpan(_closed);

    public ReadOnlySpan<RouteStep> Opened => CollectionsMarshal.AsSpan(_opened);

    public ReadOnlySpan<NodeId> Nodes => CollectionsMarshal.AsSpan(_nodes);

    internal void Clear()
    {
        _closed.Clear();
        _opened.Clear();
        _nodes.Clear();
    }

    internal void AddStep(RouteStep step, bool isOpen) => (isOpen ? _opened : _closed).Add(step);

    internal void AddNode(NodeId node) => _nodes.Add(node);
}
