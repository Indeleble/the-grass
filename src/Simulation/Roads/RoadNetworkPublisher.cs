using System;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Roads;

/// <summary>Publishes the road network as an immutable object, rebuilt only when the network has changed.</summary>
public sealed class RoadNetworkPublisher : IStatePublisher
{
    private readonly RoadNetwork _network;
    private PublishedRoadNetwork? _current;
    private long _revision;

    public RoadNetworkPublisher(RoadNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        _network = network;
    }

    public string PublisherId => "roads.network";

    public static PublishedRoadSectionState StateOf(RoadSectionState state) => state switch
    {
        RoadSectionState.ConfirmedNotStarted => PublishedRoadSectionState.ConfirmedNotStarted,
        RoadSectionState.UnderConstruction => PublishedRoadSectionState.UnderConstruction,
        RoadSectionState.Blocked => PublishedRoadSectionState.Blocked,
        RoadSectionState.Built => PublishedRoadSectionState.Built,
        RoadSectionState.Cut => PublishedRoadSectionState.Cut,
        RoadSectionState.BeingReplaced => PublishedRoadSectionState.BeingReplaced,
        RoadSectionState.Dismantling => PublishedRoadSectionState.Dismantling,
        RoadSectionState.Cancelled => PublishedRoadSectionState.Cancelled,
        RoadSectionState.Split => PublishedRoadSectionState.Split,
        RoadSectionState.Dismantled => PublishedRoadSectionState.Dismantled,
        RoadSectionState.Replaced => PublishedRoadSectionState.Replaced,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The state has no published value."),
    };

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (_current is null || _revision != _network.Revision)
        {
            // Publications that still share the previous one keep it alive until the view gives them back.
            _current?.Retire();
            (_current, _revision) = (Build(), _network.Revision);
        }

        writer.Share(_current);
    }

    private PublishedRoadNetwork Build()
    {
        var ids = _network.SectionIds;

        return new(
            NodeRows(),
            [
                .. ids.Select(id => RowOf(_network.Section(id)) with
                {
                    ReplacedBy = _network.ReplacementOf(id)?.Value,
                    WorkOrder = _network.WorkOrderOf(id)?.Value,
                }),
            ],
            [.. ids.Select(id => _network.Axis(id).ToArray())],
            [.. ids.Select(id => AxisBranch.StopsOf(_network.Section(id).Stroke))],
            (_network.ChunksX, _network.ChunksZ, _network.ChunkSideMm, SectionsByChunk()),
            [.. ids.Select(id => _network.PiersOf(id).ToArray())]);
    }

    private PublishedRoadNode[] NodeRows()
    {
        var ids = _network.NodeIds;
        var rows = new PublishedRoadNode[ids.Length];
        for (var i = 0; i < rows.Length; i++)
        {
            var node = _network.Node(ids[i]);
            rows[i] = new(node.Id.Value, node.Position, node.HeightTenthMm);
        }

        return rows;
    }

    // The modes are published with the values they have in the state; a test holds both enums together.
    private static PublishedRoadSection RowOf(in RoadSection section) => new(
        section.Id.Value,
        section.Road.Value,
        section.Start.Value,
        section.End.Value,
        section.TypeId,
        section.WidthMm,
        (PublishedRoadPlanMode)section.PlanMode,
        (PublishedRoadProfileMode)section.ProfileMode,
        StateOf(section.Condition.State),
        section.Condition.HasStarted,
        section.Condition.IsCut);

    private long[][] SectionsByChunk()
    {
        var chunks = new long[_network.ChunksX * _network.ChunksZ][];
        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            chunks[chunk] = [.. _network.SectionsInChunk(chunk).Select(id => id.Value)];
        }

        return chunks;
    }
}
