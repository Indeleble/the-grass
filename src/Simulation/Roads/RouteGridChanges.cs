using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Simulation.Roads;

/// <summary>What one update of the route grid changed (ADR-0014 D3). Reused from step to step.</summary>
public sealed class RouteGridChanges(int sectorCount)
{
    private const int SectorsPerWord = 64;

    private readonly List<RouteStep> _closed = [];
    private readonly List<RouteStep> _opened = [];
    private readonly List<NodeId> _nodes = [];
    private readonly ulong[] _sectors = new ulong[(sectorCount + SectorsPerWord - 1) / SectorsPerWord];

    public ReadOnlySpan<RouteStep> Closed => CollectionsMarshal.AsSpan(_closed);

    public ReadOnlySpan<RouteStep> Opened => CollectionsMarshal.AsSpan(_opened);

    public ReadOnlySpan<NodeId> Nodes => CollectionsMarshal.AsSpan(_nodes);

    /// <summary>One bit for each sector with a changed node, sectors row by row.</summary>
    public ReadOnlySpan<ulong> Sectors => _sectors;

    internal void Clear()
    {
        _closed.Clear();
        _opened.Clear();
        _nodes.Clear();
        Array.Clear(_sectors);
    }

    internal void AddStep(RouteStep step, bool isOpen) => (isOpen ? _opened : _closed).Add(step);

    internal void AddNode(NodeId node, int sector)
    {
        _nodes.Add(node);
        _sectors[sector / SectorsPerWord] |= 1UL << (sector % SectorsPerWord);
    }
}
