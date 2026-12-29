using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the load integers in the state of the work orders stand for: a save writes them as text ids
/// (ADR-0012 D1).</summary>
/// <param name="SubstrateIds">In the order of the substrate bytes of the terrain.</param>
/// <param name="WallMaterialResourceIds">In the order of the wall materials of the parameters.</param>
public sealed record WorkOrderSaveContent(
    IContentTable<ResourceDefinition> Resources,
    IReadOnlyList<string> SubstrateIds,
    IReadOnlyList<string> WallMaterialResourceIds);

// The section of the orders, with their segments and their walls inside.
public sealed partial class WorkOrders : ISavableState
{
    // Version 2 writes the length of each wall section; before, it was that of the facing of its wall. Version 3
    // writes the line drawn for each wall. Version 4 writes the excavation shapes of each order.
    private const int CurrentVersion = 4;
    private const int FirstVersionWithShapes = 4;
    internal const int FirstVersionWithWallLengths = 2;
    internal const int FirstVersionWithWallLines = 3;

    private readonly WorkOrderSaveContent? _content;

    public WorkOrders(WorkOrderSaveContent content)
        : this() => _content = content;

    public int StateVersion => CurrentVersion;

    // The hash has the encoding of the save: a load with other load integers has to hash the same (ADR-0012 D1).
    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, _content, CopyRows());
    }

    public void ExportState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, SaveContent(), CopyRows());
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(SaveContent(), CopyRows());

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(context);
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var content = WorkOrderContentReader.Read(reader, context, SaveContent());
        var orders = ReadOrders(reader, savedStateVersion);
        var segments = Segments.ReadRows(reader, content);
        var walls = Walls.ReadRows(reader, content, savedStateVersion);
        WorkOrderContentReader.Require(
            segments.Owners.Concat(walls.Owners).All(owner => Array.BinarySearch(orders.Table.Ids, owner) >= 0),
            "a segment or a wall is of no work order");
        RequireWallSegments(segments, walls);

        // Last, so that a load that fails changes nothing.
        Restore(orders);
        Segments.Restore(segments);
        Walls.Restore(walls);
    }

    // Whatever takes a section down or reads its state goes by its segment, and raises it in the cell of that one.
    private static void RequireWallSegments(Segments.SavedRows segments, Walls.SavedRows walls)
    {
        var built = new HashSet<SegmentId>();
        for (var wall = 0; wall < walls.Owners.Length; wall++)
        {
            foreach (var section in walls.Sections[wall])
            {
                var row = Array.BinarySearch(segments.Table.Ids, section.Segment);
                WorkOrderContentReader.Require(
                    row >= 0
                        && segments.Tasks[row] == SegmentTask.Wall
                        && segments.Owners[row] == walls.Owners[wall],
                    $"segment {section.Segment.Value} of a wall section is not a wall segment of its order");
                WorkOrderContentReader.Require(
                    segments.Cells[row] is [var target] && target.Cell == section.Cell && built.Add(section.Segment),
                    $"segment {section.Segment.Value} is not the one of the cell of its wall section alone");
            }
        }
    }

    // The owner indexes follow the restored rows; there is nothing else derived.
    public void RebuildDerived(ILoadContext context)
    {
    }

    private WorkOrderSaveContent SaveContent() => Required(_content);

    internal static WorkOrderSaveContent Required(WorkOrderSaveContent? content) => content
        ?? throw new InvalidOperationException(
            "These work orders were built without the content that a save or a hash needs.");

    private SavedRows CopyRows()
    {
        _table.EnsureNoMarkedRows();
        var steps = new ImmutableArray<OpenStep>[_table.Count];
        for (var row = 0; row < steps.Length; row++)
        {
            steps[row] = OpenStepsAt(row);
        }

        var orders = new OrderRows(
            new OwnedRows<WorkOrderId>(_table.NextId, _table.Ids.ToArray()),
            _states.Rows.ToArray(),
            _blockedFrom.Rows.ToArray(),
            _roadGroups.Rows.ToArray(),
            _batches.Rows.ToArray(),
            _footprints.Rows.ToArray(),
            _nodeCells.Rows.ToArray(),
            steps,
            _shapes.Rows.ToArray());
        return new SavedRows(orders, Segments.CopyRows(), Walls.CopyRows());
    }

    private static void Write(ICanonicalWriter writer, WorkOrderSaveContent? content, SavedRows rows)
    {
        var ids = WorkOrderContentWriter.Write(writer, content, rows.Segments, rows.Walls);
        WriteOrders(writer, rows.Orders);
        Segments.WriteRows(writer, rows.Segments, ids);
        Walls.WriteRows(writer, rows.Walls, ids);
    }

    private static void WriteOrders(ICanonicalWriter writer, OrderRows rows)
    {
        WorkOrderContentWriter.WriteTable(writer, rows.Table);
        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            writer.Write((byte)rows.States[row]);
            writer.Write((byte)rows.BlockedFrom[row]);
            writer.Write(rows.RoadGroups[row]);
            writer.Write(rows.Batches[row]);
            writer.WriteCount(rows.Footprints[row].Length);
            writer.WriteBlock<int>(rows.Footprints[row].AsSpan());
            WriteNodes(writer, rows.Nodes[row].IsDefault ? [] : rows.Nodes[row]);
            OpenSteps.Save(writer, rows.OpenSteps[row]);
            ExcavationShape.WriteAll(writer, rows.Shapes[row]);
        }
    }

    private static void WriteNodes(ICanonicalWriter writer, ImmutableArray<NodeCell> nodes)
    {
        writer.WriteCount(nodes.Length);
        foreach (var (node, cell) in nodes)
        {
            writer.Write(node);
            writer.Write(cell);
        }
    }

    private static OrderRows ReadOrders(ICanonicalReader reader, int version)
    {
        var table = TableImport.ReadOwnedRows<WorkOrderId>(reader);
        var count = table.Ids.Length;
        var rows = new OrderRows(
            table, new WorkOrderState[count], new WorkOrderState[count], new long[count], new long[count],
            new ImmutableArray<int>[count], new ImmutableArray<NodeCell>[count], new ImmutableArray<OpenStep>[count],
            new ImmutableArray<ExcavationShape>[count]);
        for (var row = 0; row < count; row++)
        {
            rows.States[row] = (WorkOrderState)reader.ReadByte();
            rows.BlockedFrom[row] = (WorkOrderState)reader.ReadByte();
            RequireStates(rows.States[row], rows.BlockedFrom[row]);
            rows.RoadGroups[row] = reader.ReadInt64();
            rows.Batches[row] = reader.ReadInt64();
            rows.Footprints[row] = ReadFootprint(reader);
            rows.Nodes[row] = ReadNodes(reader);
            rows.OpenSteps[row] = OpenSteps.Load(reader);
            rows.Shapes[row] = version < FirstVersionWithShapes ? [] : ReadShapes(reader);
        }

        return rows;
    }

    private static ImmutableArray<ExcavationShape> ReadShapes(ICanonicalReader reader)
    {
        var shapes = ExcavationShape.ReadAll(reader);
        WorkOrderContentReader.Require(
            shapes.All(shape => shape.IsWellFormed), "an excavation shape is one that no command can send");
        return shapes;
    }

    private static void RequireStates(WorkOrderState state, WorkOrderState blockedFrom)
    {
        var fits = state == WorkOrderState.Blocked
            ? blockedFrom is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started
            : Enum.IsDefined(state) && blockedFrom == default;
        WorkOrderContentReader.Require(fits, $"an order cannot be {state} from {blockedFrom}");
    }

    private static ImmutableArray<int> ReadFootprint(ICanonicalReader reader)
    {
        var cells = new int[reader.ReadCount()];
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i] = reader.ReadInt32();

            // The footprint is searched by halves.
            WorkOrderContentReader.Require(
                cells[i] >= 0 && (i == 0 || cells[i] >= cells[i - 1]), "a footprint is out of order");
        }

        return [.. cells];
    }

    private static ImmutableArray<NodeCell> ReadNodes(ICanonicalReader reader)
    {
        var nodes = new NodeCell[reader.ReadCount()];
        for (var i = 0; i < nodes.Length; i++)
        {
            nodes[i] = new NodeCell(reader.ReadInt64(), reader.ReadInt32());
            WorkOrderContentReader.Require(
                i == 0 || NodeCell.Order.Compare(nodes[i - 1], nodes[i]) < 0, "the node cells are out of order");
        }

        return nodes.Length == 0 ? default : [.. nodes];
    }

    private void Restore(OrderRows rows)
    {
        TableImport.Restore(_table, rows.Table);
        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            _states[row] = rows.States[row];
            _blockedFrom[row] = rows.BlockedFrom[row];
            _roadGroups[row] = rows.RoadGroups[row];
            _batches[row] = rows.Batches[row];
            _footprints[row] = rows.Footprints[row];
            _nodeCells[row] = rows.Nodes[row];
            _openSteps[row] = rows.OpenSteps[row];
            _shapes[row] = rows.Shapes[row];
            _movedCells[row] = default;
        }

        DugRevision++;
    }

    private sealed record OrderRows(
        OwnedRows<WorkOrderId> Table,
        WorkOrderState[] States,
        WorkOrderState[] BlockedFrom,
        long[] RoadGroups,
        long[] Batches,
        ImmutableArray<int>[] Footprints,
        ImmutableArray<NodeCell>[] Nodes,
        ImmutableArray<OpenStep>[] OpenSteps,
        ImmutableArray<ExcavationShape>[] Shapes);

    private sealed record SavedRows(OrderRows Orders, Segments.SavedRows Segments, Walls.SavedRows Walls);

    private sealed class Snapshot(WorkOrderSaveContent content, SavedRows rows) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, content, rows);
    }
}

/// <summary>Puts the list of text ids of each content table in front of the rows, which then name content by its
/// place in the list.</summary>
internal sealed class WorkOrderContentWriter
{
    private readonly WorkOrderSaveContent? _content;
    private readonly List<string> _resources;
    private readonly List<string> _substrates;

    private WorkOrderContentWriter(WorkOrderSaveContent? content, List<string> resources, List<string> substrates)
    {
        _content = content;
        _resources = resources;
        _substrates = substrates;
    }

    /// <param name="content">May be null while no row names content; a row that does needs it.</param>
    public static WorkOrderContentWriter Write(
        ICanonicalWriter writer, WorkOrderSaveContent? content, Segments.SavedRows segments, Walls.SavedRows walls)
    {
        var sources = segments.Reservations.Where(one => !one.IsNone).SelectMany(one => one.Sources)
            .Concat(segments.Committed.SelectMany(one => one));
        var resources = Sorted(sources.Select(source => Resources(content).TextIdOf(source.Variant.ResourceId))
            .Concat(walls.Materials.Select(material => WorkOrders.Required(content).WallMaterialResourceIds[material])));
        var substrates = Sorted(segments.Reservations.Where(one => !one.IsNone).SelectMany(one => one.Layers)
            .Select(layer => WorkOrders.Required(content).SubstrateIds[layer.Substrate]));
        ContentIdList.Write(writer, resources);
        ContentIdList.Write(writer, substrates);
        return new WorkOrderContentWriter(content, resources, substrates);
    }

    private static IContentTable<ResourceDefinition> Resources(WorkOrderSaveContent? content) =>
        WorkOrders.Required(content).Resources;

    public static void WriteTable<TId>(ICanonicalWriter writer, OwnedRows<TId> table)
        where TId : unmanaged, IEntityId<TId>
    {
        writer.Write(table.NextId);
        writer.WriteCount(table.Ids.Length);
        foreach (var id in table.Ids)
        {
            writer.Write(id.Value);
        }
    }

    public void WriteSubstrate(ICanonicalWriter writer, byte substrate) =>
        writer.Write(PositionIn(_substrates, WorkOrders.Required(_content).SubstrateIds[substrate]));

    public void WriteWallMaterial(ICanonicalWriter writer, byte material) =>
        writer.Write(PositionIn(_resources, WorkOrders.Required(_content).WallMaterialResourceIds[material]));

    // Attributes and their values go as text: their indexes are places in the definition of the resource.
    public void WriteVariant(ICanonicalWriter writer, LotVariant variant)
    {
        var resources = Resources(_content);
        var definition = resources.Get(variant.ResourceId);
        writer.Write(PositionIn(_resources, resources.TextIdOf(variant.ResourceId)));
        var discrete = definition.Attributes.OfType<DiscreteAttributeDefinition>().ToArray();
        writer.WriteCount(variant.Discrete.Length);
        for (var i = 0; i < variant.Discrete.Length; i++)
        {
            writer.Write(discrete[i].Id);
            writer.Write(discrete[i].Values[variant.Discrete[i]]);
        }

        writer.WriteCount(variant.Continuous.Length);
        foreach (var attribute in variant.Continuous)
        {
            writer.Write(definition.Attributes[attribute].Id);
        }
    }

    private static List<string> Sorted(IEnumerable<string> textIds) =>
        [.. textIds.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    private static int PositionIn(List<string> list, string textId) =>
        list.BinarySearch(textId, StringComparer.Ordinal);
}

/// <summary>The way back from <see cref="WorkOrderContentWriter"/>, into the load integers of this run.</summary>
internal sealed class WorkOrderContentReader
{
    // The names the content tables are registered under for a load.
    private const string ResourceTable = "resources";
    private const string SubstrateTable = "substrates";

    private readonly WorkOrderSaveContent _content;
    private readonly int[] _resources;
    private readonly int[] _substrates;

    private WorkOrderContentReader(WorkOrderSaveContent content, int[] resources, int[] substrates)
    {
        _content = content;
        _resources = resources;
        _substrates = substrates;
    }

    public static WorkOrderContentReader Read(
        ICanonicalReader reader, ILoadContext context, WorkOrderSaveContent content)
    {
        var resources = context.ResolveContentIds(ResourceTable, ContentIdList.Read(reader));
        var substrates = context.ResolveContentIds(SubstrateTable, ContentIdList.Read(reader));
        Require(resources.All(content.Resources.Contains), "it names a resource this game has not");
        Require(
            substrates.All(id => (uint)id < (uint)content.SubstrateIds.Count && id <= byte.MaxValue),
            "it names a substrate this game has not");
        return new WorkOrderContentReader(content, resources, substrates);
    }

    public static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new InvalidDataException($"The saved work orders cannot be loaded: {problem}.");
        }
    }

    public byte ReadSubstrate(ICanonicalReader reader) => (byte)At(_substrates, reader.ReadInt32());

    public byte ReadWallMaterial(ICanonicalReader reader)
    {
        var textId = _content.Resources.TextIdOf(At(_resources, reader.ReadInt32()));
        for (var at = 0; at < _content.WallMaterialResourceIds.Count; at++)
        {
            if (string.Equals(_content.WallMaterialResourceIds[at], textId, StringComparison.Ordinal))
            {
                return (byte)at;
            }
        }

        throw new InvalidDataException($"'{textId}' is not a material of walls in this game.");
    }

    public LotVariant ReadVariant(ICanonicalReader reader)
    {
        var resource = At(_resources, reader.ReadInt32());
        var attributes = _content.Resources.Get(resource).Attributes;
        var discrete = ReadDiscrete(reader, [.. attributes.OfType<DiscreteAttributeDefinition>()]);
        var continuous = new int[reader.ReadCount()];
        for (var i = 0; i < continuous.Length; i++)
        {
            continuous[i] = ContinuousIndex(attributes, reader.ReadString());
        }

        Array.Sort(continuous);
        Require(continuous.Distinct().Count() == continuous.Length, "a continuous attribute is repeated");
        return new LotVariant(resource, discrete, [.. continuous]);
    }

    private static ImmutableArray<int> ReadDiscrete(
        ICanonicalReader reader, DiscreteAttributeDefinition[] attributes)
    {
        var values = new int[attributes.Length];
        Array.Fill(values, -1);
        Require(reader.ReadCount() == attributes.Length, "a lot lacks a discrete attribute or has one too many");
        for (var i = 0; i < attributes.Length; i++)
        {
            var id = reader.ReadString();
            var at = Array.FindIndex(attributes, attribute => attribute.Id == id);
            Require(at >= 0 && values[at] < 0, $"'{id}' is repeated or no discrete attribute of the resource");
            values[at] = attributes[at].Values.IndexOf(reader.ReadString(), StringComparer.Ordinal);
            Require(values[at] >= 0, $"a lot has a value '{id}' cannot take");
        }

        return [.. values];
    }

    private static int ContinuousIndex(ImmutableArray<ResourceAttributeDefinition> attributes, string id)
    {
        for (var index = 0; index < attributes.Length; index++)
        {
            if (attributes[index] is ContinuousAttributeDefinition && attributes[index].Id == id)
            {
                return index;
            }
        }

        throw new InvalidDataException($"'{id}' is not a continuous attribute of the resource.");
    }

    private static int At(int[] loadIds, int position) => (uint)position < (uint)loadIds.Length
        ? loadIds[position]
        : throw new InvalidDataException($"Content reference {position} is outside a list of {loadIds.Length} ids.");
}
