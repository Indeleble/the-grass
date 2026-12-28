using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The canonical export of the network and the way back from it (ADR-0012 D1). Axes, the chunk index, the sections
/// of each road and the pieces are derived and are not saved.
/// </summary>
public sealed partial class RoadNetwork : ISavableState
{
    private const string TypeTable = "road_types";

    // Bound by Create, which is the only one that knows the table of road types.
    private Action<ICanonicalWriter>? _writeState;

    public string SystemId => "roads.network";

    // Version 2 adds the pillars of each section.
    private const int FirstVersionWithPiers = 2;

    public int StateVersion => FirstVersionWithPiers;

    /// <summary>
    /// A network that hashes and saves itself, naming its road types by <paramref name="types"/>, and keeps the
    /// pieces its roads are drawn with by <paramref name="rules"/>.
    /// </summary>
    public static RoadNetwork Create<TContent>(
        int chunksX, int chunksZ, int chunkSideMm, IContentTable<TContent> types, IRoadRulesReader rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var network = new RoadNetwork(chunksX, chunksZ, chunkSideMm);
        network._writeState = writer => network.WriteState(writer, types);
        network._pieces = new(network, rules);

        return network;
    }

    public void WriteState(ICanonicalWriter writer)
    {
        var write = _writeState
            ?? throw new InvalidOperationException("A network without its road types cannot name them: use Create.");
        write(writer);
    }

    /// <summary>The canonical export: tables in a fixed order, rows by id, no derived index.</summary>
    public void WriteState<TContent>(ICanonicalWriter writer, IContentTable<TContent> types)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteOwnedRows(writer, _roads);
        TableExport.WriteOwnedRows(writer, _nodes);
        foreach (var node in _nodeData.Rows)
        {
            writer.Write(node.Position.X);
            writer.Write(node.Position.Z);
            writer.Write(node.HeightTenthMm);
        }

        TableExport.WriteOwnedRows(writer, _sections);
        var typeIds = new int[_sections.Count];
        for (var row = 0; row < typeIds.Length; row++)
        {
            typeIds[row] = _sectionData[row].TypeId;
        }

        ContentRefColumn.Write(writer, typeIds, types);
        for (var row = 0; row < _sections.Count; row++)
        {
            Write(writer, _sectionData[row], _conditions[row]);
            writer.Write(_workOrders[row].Value);
            writer.Write(_replacements[row].Value);
            Write(writer, _piers[row].Span);
        }
    }

    private static void Write(ICanonicalWriter writer, ReadOnlySpan<FootbridgePier> piers)
    {
        writer.WriteCount(piers.Length);
        foreach (var pier in piers)
        {
            writer.Write(pier.DistanceTenthMm);
            writer.Write(pier.Point.X);
            writer.Write(pier.Point.Z);
            writer.Write(pier.Cell.Value);
        }
    }

    private static void Write(ICanonicalWriter writer, in RoadSectionDraft data, RoadSectionCondition condition)
    {
        writer.Write(data.Road.Value);
        writer.Write(data.Start.Value);
        writer.Write(data.End.Value);
        writer.Write(data.WidthMm);
        writer.Write((byte)data.PlanMode);
        writer.Write((byte)data.ProfileMode);
        writer.Write((byte)condition.State);
        writer.Write(condition.HasStarted);
        writer.Write(condition.IsCut);
        Write(writer, data.Stroke);
    }

    private static void Write(ICanonicalWriter writer, Stroke stroke)
    {
        writer.WriteCount(stroke.Points.Length);
        foreach (var point in stroke.Points)
        {
            writer.Write(point.Position.X);
            writer.Write(point.Position.Z);
            writer.Write((byte)point.Anchor.Kind);
            writer.Write(point.Anchor.EntityId);
            writer.Write(point.HeightTenthMm.HasValue);
            writer.Write(point.HeightTenthMm.GetValueOrDefault());
        }

        foreach (var primitive in stroke.Primitives)
        {
            writer.Write(primitive.SagittaMm);
        }
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var roads = TableImport.ReadOwnedRows<RoadId>(reader);
        var nodes = TableImport.ReadOwnedRows<RoadNodeId>(reader);
        var nodeData = ReadNodes(reader, nodes.Ids.Length);
        var sections = TableImport.ReadOwnedRows<RoadSectionId>(reader);
        var typeIds = ContentRefColumn.Read(reader, sections.Ids.Length, TypeTable, context);
        Require(!typeIds.Contains(ContentRefColumn.None), "a section names no road type of this game");
        var rows = new SavedSection[sections.Ids.Length];
        var piers = new FootbridgePier[sections.Ids.Length][];
        for (var row = 0; row < rows.Length; row++)
        {
            rows[row] = ReadSection(reader, typeIds[row]);
            RequireDrawable(rows[row].Draft, roads.Ids, nodes.Ids, nodeData);
            piers[row] = savedStateVersion < FirstVersionWithPiers ? [] : ReadPiers(reader);
        }

        // Last, so that a load that fails changes nothing.
        TableImport.Restore(_roads, roads);
        TableImport.Restore(_nodes, nodes);
        nodeData.CopyTo(_nodeData.Rows);
        TableImport.Restore(_sections, sections);
        for (var row = 0; row < rows.Length; row++)
        {
            (_sectionData[row], _conditions[row], _workOrders[row], _replacements[row]) = rows[row];
            _piers[row] = piers[row];
        }
    }

    private FootbridgePier[] ReadPiers(ICanonicalReader reader)
    {
        var piers = new FootbridgePier[reader.ReadCount()];
        for (var i = 0; i < piers.Length; i++)
        {
            var distance = reader.ReadInt64();
            var point = new Mm2(reader.ReadInt32(), reader.ReadInt32());
            var cell = reader.ReadInt32();
            Require(distance >= 0 && IsOnTheMap(point) && cell >= 0 && cell < CellCount, "a pillar is outside the map");
            piers[i] = new(distance, point, new CellIndex(cell));
        }

        return piers;
    }

    public void RebuildDerived(ILoadContext context)
    {
        _chunks = new(_chunksX, _chunksZ, _chunkSideMm);
        Revision++;
        for (var row = 0; row < _sections.Count; row++)
        {
            var axis = AxisOf(_sectionData[row]);
            _axes[row] = axis;
            _sectionRoads.SetOwner(row, _sectionData[row].Road);
            if (!RoadSectionTransitions.IsFinal(_conditions[row].State))
            {
                _chunks.Add(_sections.Ids[row].Value, axis);
            }
        }

        _pieces?.Restart();
    }

    private NodeData[] ReadNodes(ICanonicalReader reader, int count)
    {
        var nodes = new NodeData[count];
        for (var row = 0; row < count; row++)
        {
            nodes[row] = new(new Mm2(reader.ReadInt32(), reader.ReadInt32()), reader.ReadInt32());
            Require(IsOnTheMap(nodes[row].Position), "a node is outside the map");
        }

        return nodes;
    }

    private static SavedSection ReadSection(ICanonicalReader reader, int typeId)
    {
        var road = reader.ReadInt64();
        var start = reader.ReadInt64();
        var end = reader.ReadInt64();
        var width = reader.ReadInt32();
        var plan = (RoadPlanMode)reader.ReadByte();
        var profile = (RoadProfileMode)reader.ReadByte();
        var condition = new RoadSectionCondition(
            (RoadSectionState)reader.ReadByte(), reader.ReadBoolean(), reader.ReadBoolean());
        Require(road > 0 && start > 0 && end > 0 && width > 0, "a section has a wrong id or width");
        Require(
            Enum.IsDefined(plan) && Enum.IsDefined(profile) && Enum.IsDefined(condition.State),
            "a section has a mode or a state that does not exist");
        var draft = new RoadSectionDraft(
            new(road), new(start), new(end), typeId, width, plan, profile, ReadStroke(reader));
        var workOrder = reader.ReadInt64();
        var replacement = reader.ReadInt64();
        Require(workOrder >= 0 && replacement >= 0, "a section names a negative work order or replacement");

        // 0 stands for none in both columns, and is not an id.
        return new(
            draft,
            condition,
            workOrder == 0 ? default : new WorkOrderId(workOrder),
            replacement == 0 ? default : new RoadSectionId(replacement));
    }

    private static Stroke ReadStroke(ICanonicalReader reader)
    {
        var points = new StrokePoint[reader.ReadCount()];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = ReadPoint(reader);
        }

        var primitives = new Primitive[Math.Max(0, points.Length - 1)];
        for (var i = 0; i < primitives.Length; i++)
        {
            primitives[i] = new(reader.ReadInt32());
        }

        try
        {
            return new Stroke(points, primitives);
        }
        catch (ArgumentException error)
        {
            throw Corrupt(error.Message, error);
        }
    }

    private static StrokePoint ReadPoint(ICanonicalReader reader)
    {
        var position = new Mm2(reader.ReadInt32(), reader.ReadInt32());
        var kind = (AnchorKind)reader.ReadByte();
        var entityId = reader.ReadInt64();
        var hasHeight = reader.ReadBoolean();
        var height = reader.ReadInt32();
        Require(hasHeight || height == 0, "a point without a height has one");

        try
        {
            return new(position, new Anchor(kind, entityId), hasHeight ? height : null);
        }
        catch (ArgumentException error)
        {
            throw Corrupt(error.Message, error);
        }
    }

    // What AxisOf asks of a draft, asked before anything is restored: RebuildDerived must not find it false.
    private void RequireDrawable(in RoadSectionDraft draft, RoadId[] roads, RoadNodeId[] nodes, NodeData[] nodeData)
    {
        var start = Array.BinarySearch(nodes, draft.Start);
        var end = Array.BinarySearch(nodes, draft.End);
        Require(Array.BinarySearch(roads, draft.Road) >= 0 && start >= 0 && end >= 0, "a section names no road or node");
        var points = draft.Stroke.Points;
        Require(
            points[0].Position == nodeData[start].Position && points[^1].Position == nodeData[end].Position,
            "a stroke does not join its nodes");
        try
        {
            var axis = new List<Mm2>();
            for (var i = 0; i < draft.Stroke.Primitives.Length; i++)
            {
                AppendChords(axis, points[i].Position, points[i + 1].Position, draft.Stroke.Primitives[i].SagittaMm);
            }
        }
        catch (ArgumentException error)
        {
            throw Corrupt(error.Message, error);
        }
    }

    private bool IsOnTheMap(Mm2 point) =>
        point.X >= 0 && point.Z >= 0 && point.X <= _mapWidthMm && point.Z <= _mapDepthMm;

    private static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw Corrupt(problem);
        }
    }

    private static InvalidDataException Corrupt(string problem, Exception? inner = null) =>
        new($"The road network cannot be loaded: {problem}.", inner);

    private readonly record struct SavedSection(
        RoadSectionDraft Draft, RoadSectionCondition Condition, WorkOrderId WorkOrder, RoadSectionId Replacement);
}
