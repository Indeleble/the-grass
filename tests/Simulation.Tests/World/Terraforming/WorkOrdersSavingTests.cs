using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using State = TheGrass.Simulation.World.Terraforming.SegmentState;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public sealed class WorkOrdersSavingTests
{
    // Pins the encoding of the hash (CA-T022a-7). Changed on purpose by story 040, which hashes content by text id,
    // by story 050b, which writes the length of each wall section, by story 050c, which writes the line of
    // each wall, and by story 001 of the terrain smoothing, which writes the excavation shapes of each order.
    private const ulong PinnedHash = 1_922_192_495_711_291_614;

    private static readonly string[] Substrates = ["substrate.clay", "substrate.rock"];
    private static readonly string[] WallMaterials = ["stone", "wood"];

    [Theory]
    [InlineData(WorkOrderState.Started, WorkOrderState.ConfirmedNotStarted)]
    [InlineData(WorkOrderState.ConfirmedNotStarted, WorkOrderState.Started)]
    public void A_blocked_order_goes_back_to_what_it_was_and_not_to_the_other(
        WorkOrderState before, WorkOrderState other)
    {
        var orders = New();
        var id = orders.Create([Define(SegmentTask.Cut, 1)]);
        if (before == WorkOrderState.Started)
        {
            Move(orders, id, WorkOrderState.Started);
        }

        Move(orders, id, WorkOrderState.Blocked);

        var loaded = Reload(orders);

        Assert.Equal(Hash(orders), Hash(loaded));
        Assert.False(loaded.TryMove(id, other));
        Assert.True(loaded.TryMove(id, before));
    }

    [Fact]
    public void Orders_in_every_state_come_back_in_it()
    {
        var orders = New();
        var expected = new Dictionary<WorkOrderId, WorkOrderState>();
        foreach (var state in Enum.GetValues<WorkOrderState>())
        {
            expected.Add(OrderIn(orders, state), state);
        }

        var loaded = Reload(orders);

        Assert.Equal(Hash(orders), Hash(loaded));
        foreach (var (id, state) in expected)
        {
            Assert.True(loaded.TryGetState(id, out var found));
            Assert.Equal(state, found);
        }
    }

    [Fact]
    public void A_road_order_keeps_its_group_its_nodes_and_its_footprint()
    {
        var orders = New();
        var group = new RoadGroupId(7);
        var id = orders.Create([Define(SegmentTask.Cut, 4)], [new CellIndex(9), new CellIndex(4)], group: group);
        ImmutableArray<RoadNodeCells> nodes = [new RoadNodeCells(31, [new CellIndex(9)])];
        orders.JoinNodes(id, nodes);
        var otherRoad = new RoadSite(new RoadGroupId(8), nodes);

        var loaded = Reload(orders);

        Assert.Equal(group, loaded.RoadGroupOf(id));
        Assert.True(loaded.GoesWith(id, new CellIndex(9), otherRoad));
        Assert.False(loaded.GoesWith(id, new CellIndex(4), otherRoad));
        Assert.True(loaded.TryGetUnfinishedAt(new CellIndex(4), out var at));
        Assert.Equal(id, at);
        Assert.False(loaded.TryGetUnfinishedAt(new CellIndex(5), out _));
    }

    [Fact]
    public void A_batch_is_served_in_the_same_sequence()
    {
        var orders = New();
        var first = orders.Create([Define(SegmentTask.Cut, 1)]);
        var second = orders.Create([Define(SegmentTask.Wall, 2)], walls: [Planned(0, 2)]);
        orders.JoinBatch([first, second]);

        var loaded = Reload(orders);

        Assert.Equal(new BatchId(first.Value), loaded.BatchOf(second));
        Assert.Equal(ServiceOrderOf(orders), ServiceOrderOf(loaded));
        Assert.Equal([2L, 1L], ServiceOrderOf(loaded));
    }

    [Fact]
    public void Segments_keep_their_state_reservation_committed_earth_work_and_cells()
    {
        var orders = New();
        var (order, ids) = OrderWithASegmentInEachState(orders);

        var loaded = Reload(orders);

        Assert.Equal(ids, loaded.Segments.Of(order).ToArray());
        foreach (var id in ids)
        {
            Assert.True(orders.Segments.TryGet(id, out var saved));
            Assert.True(loaded.Segments.TryGet(id, out var found));
            Assert.Equal(saved, found);
            Assert.Equal(orders.Segments.CellsOf(id).ToArray(), loaded.Segments.CellsOf(id).ToArray());
            Assert.Equal(orders.Segments.CommittedOf(id), loaded.Segments.CommittedOf(id));
            var reservation = orders.Segments.ReservationOf(id);
            var reloaded = loaded.Segments.ReservationOf(id);
            Assert.Equal(reservation?.Layers, reloaded?.Layers);
            Assert.Equal(reservation?.Sources, reloaded?.Sources);
        }

        Assert.Equal(Hash(orders), Hash(loaded));
    }

    [Fact]
    public void Walls_and_open_steps_come_back_as_they_were()
    {
        var orders = New();
        var (half, finished, closing) = WallsAndAnOpenStep(orders);

        var loaded = Reload(orders);

        foreach (var order in new[] { half, finished })
        {
            var id = Assert.Single(loaded.Walls.Of(order).ToArray());
            Assert.True(orders.Walls.TryGet(id, out var saved));
            Assert.True(loaded.Walls.TryGet(id, out var found));
            Assert.Equal(saved.Order, found.Order);
            Assert.Equal(saved.Facing, found.Facing);
            Assert.Equal(saved.Material, found.Material);
            Assert.Equal(saved.Cells, found.Cells);
            Assert.Equal(saved.Sections, found.Sections);
            Assert.Equal(saved.FlatCrown, found.FlatCrown);
        }

        var step = Assert.Single(loaded.OpenStepsOf(closing));
        Assert.Equal(OpenStepCause.UnderWater, step.Cause);
        Assert.Equal(new ClosingEdgeId(new CellIndex(12), SegmentKind.Fill), step.Edge);
        Assert.Equal([new CellIndex(12), new CellIndex(13)], step.Cells);
    }

    [Fact]
    public void New_orders_segments_and_walls_get_the_ids_they_would_have_got()
    {
        var orders = New();
        var (order, _) = OrderWithASegmentInEachState(orders);
        var loaded = Reload(orders);

        var expected = orders.Create([Define(SegmentTask.Wall, 40)], walls: [Planned(1, 40)]);
        var found = loaded.Create([Define(SegmentTask.Wall, 40)], walls: [Planned(1, 40)]);

        Assert.NotEqual(order, found);
        Assert.Equal(expected, found);
        Assert.Equal(orders.Segments.Of(expected).ToArray(), loaded.Segments.Of(found).ToArray());
        Assert.Equal(orders.Walls.Of(expected).ToArray(), loaded.Walls.Of(found).ToArray());
    }

    [Fact]
    public void Content_is_saved_by_text_id_so_other_load_integers_mean_the_same()
    {
        var orders = New();
        var (order, _) = OrderWithASegmentInEachState(orders);

        // "clay_brick" sorts before every other resource, and the substrates come the other way round.
        var resources = ResourceFixtures.Catalogue("clay_brick");
        string[] substrates = [Substrates[1], Substrates[0]];
        var loaded = new WorkOrders(new WorkOrderSaveContent(resources, substrates, ["clay_brick", "stone", "wood"]));
        Import(loaded, Export(orders), new Context(resources, substrates));

        var segments = loaded.Segments.Of(order).ToArray();
        Assert.Equal(orders.Segments.Of(order).ToArray(), segments);
        var fill = loaded.Segments.ReservationOf(segments[1]);
        Assert.NotNull(fill);
        Assert.Equal((byte)0, Assert.Single(fill.Value.Layers).Substrate);
        Assert.Equal(resources.IdOf("earth"), Assert.Single(fill.Value.Sources).Variant.ResourceId);
        Assert.True(loaded.Walls.TryGet(Assert.Single(loaded.Walls.Of(order).ToArray()), out var wall));
        Assert.Equal((byte)2, wall.Material);
    }

    [Fact]
    public void The_copy_for_a_background_save_writes_the_bytes_of_the_export()
    {
        var orders = New();
        var (_, ids) = OrderWithASegmentInEachState(orders);
        WallsAndAnOpenStep(orders);
        var expected = Export(orders);

        var snapshot = orders.CaptureForSave(new SnapshotArena());
        orders.TryMove(ids[0], State.InProgress);
        orders.Create([Define(SegmentTask.Cut, 90)]);

        var writer = new CanonicalWriter();
        snapshot.ExportState(writer);
        Assert.NotEmpty(expected);
        Assert.Equal(expected, writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void A_truncated_section_is_rejected_wherever_it_is_cut_and_changes_nothing()
    {
        var orders = New();
        OrderWithASegmentInEachState(orders);
        WallsAndAnOpenStep(orders);
        var saved = Export(orders);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, []));
        for (var length = 1; length < saved.Length; length++)
        {
            Assert.Throws<InvalidDataException>(() => Import(target, saved[..length]));
        }

        Assert.Equal(empty, Hash(target));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void A_section_of_a_version_it_does_not_know_is_rejected(int version)
    {
        var orders = New();
        var saved = Export(orders);

        Assert.Throws<InvalidDataException>(
            () => orders.ImportState(new CanonicalReader(saved), version, NewContext()));
    }

    [Fact]
    public void The_hash_of_a_state_already_covered_has_not_changed()
    {
        var orders = New();
        OrderWithASegmentInEachState(orders);
        WallsAndAnOpenStep(orders);

        Assert.Equal(PinnedHash, Hash(orders));
    }

    [Fact]
    public void A_section_keeps_its_length_through_a_save()
    {
        var orders = New();
        var order = orders.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22, lengthMm: 2_309)]);

        var loaded = Reload(orders);

        Assert.Equal(2_309, Assert.Single(WallOf(loaded, order).Sections).LengthMm);
        Assert.Equal(Hash(orders), Hash(loaded));
    }

    [Fact]
    public void The_length_of_a_section_is_part_of_the_hash()
    {
        var one = New();
        one.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22, lengthMm: 2_309)]);
        var other = New();
        other.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22, lengthMm: 2_310)]);

        Assert.NotEqual(Hash(one), Hash(other));
    }

    // The bytes of version 1, written before the sections had a length: two wooden sections facing north-east.
    [Fact]
    public void A_save_of_version_one_measures_its_sections_by_their_facing()
    {
        const string VersionOne = "0100000004000000776F6F64000000000200000000000000010000000100000000000000000000000000000000000000000000000000000000000000000000000000030000000000000002000000010000000000000002000000000000000100000000000000020000FE0300000000000001000000160000009E13000000000000000100000000000000020000FF0300000000000001000000170000009F130000000000000002000000000000000100000001000000000000000100000000000000020000000002000000160000001700000002000000160000006400000084030000010000000000000017000000640000008403000002000000000000000000000000";
        var orders = New();

        orders.ImportState(new CanonicalReader(Convert.FromHexString(VersionOne)), 1, NewContext());

        Assert.Equal(
            [StepGeometry.LengthMm(StepDirection.NorthEast), StepGeometry.LengthMm(StepDirection.NorthEast)],
            WallOf(orders, new WorkOrderId(1)).Sections.Select(section => section.LengthMm));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void A_section_without_a_length_is_rejected_and_changes_nothing(int lengthMm)
    {
        var orders = New();
        orders.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22, lengthMm)]);
        var saved = Export(orders);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    // CA-H050c-4
    [Fact]
    public void A_wall_keeps_its_line_through_a_save_and_it_is_part_of_the_hash()
    {
        var line = new WallStretch(new Mm2(1_000, -2_000), new Mm2(3_000, 4_000));
        var orders = New();
        var order = orders.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22) with { Line = line }]);
        var other = New();
        other.Create(
            [Define(SegmentTask.Wall, 22)],
            walls: [Planned(0, 22) with { Line = line with { To = new Mm2(3_000, 4_001) } }]);

        var loaded = Reload(orders);

        Assert.Equal(line, WallOf(loaded, order).Line);
        Assert.Equal(Hash(orders), Hash(loaded));
        Assert.NotEqual(Hash(orders), Hash(other));
    }

    // CA-H050c-4: the bytes of version 2, written before the walls kept their line.
    [Fact]
    public void A_save_of_version_two_has_walls_without_a_line()
    {
        const string VersionTwo = "010000000500000073746F6E650000000002000000000000000100000001000000000000000000000000000000000000000000000000000000000000000000000000000300000000000000020000000100000000000000020000000000000001000000000000000200000604000000000000010000001E000000A6130000000000000001000000000000000200000704000000000000010000001F000000A71300000000000000020000000000000001000000010000000000000001000000000000000300000000020000001E0000001F000000020000001E00000064000000BC0200000100000000000000D00700001F000000C8000000200300000200000000000000050900000000000000";
        var orders = New();

        orders.ImportState(new CanonicalReader(Convert.FromHexString(VersionTwo)), 2, NewContext());

        var wall = WallOf(orders, new WorkOrderId(1));
        Assert.Null(wall.Line);
        Assert.Equal([2_000, 2_309], wall.Sections.Select(section => section.LengthMm));
    }

    // A wall of two cells asks for two millimetres along one of the axes.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(0, -1)]
    public void A_line_shorter_than_a_millimetre_per_cell_is_rejected_and_changes_nothing(int dx, int dz)
    {
        var line = new WallStretch(new Mm2(5, 5), new Mm2(5 + dx, 5 + dz));
        var orders = New();
        var wall = Planned(0, 22) with { Cells = [new CellIndex(22), new CellIndex(23)], Line = line };
        orders.Create([Define(SegmentTask.Wall, 22)], walls: [wall]);
        var saved = Export(orders);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    // The piece of the line of a section comes from the place of its cell among those of its wall.
    [Theory]
    [InlineData(22, 24)]
    [InlineData(23, 22)]
    public void A_wall_whose_sections_do_not_follow_its_cells_is_rejected(int first, int second)
    {
        var orders = New();
        PlannedSection Section(int cell) =>
            new(new CellIndex(cell), new Elevation(100), new Elevation(900)) { LengthMm = 2_000 };
        var wall = new PlannedWall(
            StepDirection.North, 0, [new CellIndex(22), new CellIndex(23)], [Section(first), Section(second)]);
        orders.Create([Define(SegmentTask.Wall, first), Define(SegmentTask.Wall, second)], walls: [wall]);
        var saved = Export(orders);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    // CA-H045b-2: the wall is built by segment 1 of its order, beside a cut, 2; segment 3 is the wall of another.
    [Theory]
    [InlineData(99)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_wall_section_whose_segment_is_not_a_wall_of_its_order_is_rejected_and_changes_nothing(long segment)
    {
        var saved = SaveWithTheSectionOfTheFirstWallOf(segment);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    // The save above is damaged by nothing but the segment.
    [Fact]
    public void A_wall_section_with_its_own_segment_is_loaded()
    {
        var loaded = New();

        Import(loaded, SaveWithTheSectionOfTheFirstWallOf(1));

        Assert.Equal(new SegmentId(1), Assert.Single(WallOf(loaded, new WorkOrderId(1)).Sections).Segment);
    }

    // Two walls in one cell, each with its own segment there: only the repetition is wrong.
    [Fact]
    public void A_segment_of_two_wall_sections_is_rejected_and_changes_nothing()
    {
        var orders = New();
        orders.Create(
            [Define(SegmentTask.Wall, 22), Define(SegmentTask.Wall, 22)], walls: [Planned(0, 22), Planned(1, 22)]);
        var section = WallOf(orders, new WorkOrderId(1), at: 0).Sections[0];
        var saved = Export(orders);
        var last = saved.AsSpan().LastIndexOf(BytesBeforeTheSegment(section));
        Assert.True(last >= 0);
        BinaryPrimitives.WriteInt64LittleEndian(saved.AsSpan(last + BytesBeforeTheSegment(section).Length), 1);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    // The wall is in cell 22; segment 2 is of its order and of a wall, but in cell 24 and of no section.
    [Fact]
    public void A_wall_section_whose_segment_is_of_another_cell_is_rejected_and_changes_nothing()
    {
        var orders = New();
        orders.Create([Define(SegmentTask.Wall, 22), Define(SegmentTask.Wall, 24)], walls: [Planned(0, 22)]);
        var section = Assert.Single(WallOf(orders, new WorkOrderId(1)).Sections);
        var saved = Export(orders);
        var at = saved.AsSpan().IndexOf(BytesBeforeTheSegment(section));
        Assert.True(at >= 0);
        BinaryPrimitives.WriteInt64LittleEndian(saved.AsSpan(at + BytesBeforeTheSegment(section).Length), 2);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));
        Assert.Equal(empty, Hash(target));
    }

    private static byte[] SaveWithTheSectionOfTheFirstWallOf(long segment)
    {
        var orders = New();
        orders.Create([Define(SegmentTask.Wall, 22), Define(SegmentTask.Cut, 23)], walls: [Planned(0, 22)]);
        orders.Create([Define(SegmentTask.Wall, 24)], walls: [Planned(0, 24)]);
        var section = Assert.Single(WallOf(orders, new WorkOrderId(1)).Sections);
        var saved = Export(orders);
        var beforeTheSegment = BytesBeforeTheSegment(section);
        var at = saved.AsSpan().IndexOf(beforeTheSegment);
        Assert.True(at >= 0);

        BinaryPrimitives.WriteInt64LittleEndian(saved.AsSpan(at + beforeTheSegment.Length), segment);
        return saved;
    }

    private static byte[] BytesBeforeTheSegment(WallSection section)
    {
        var writer = new CanonicalWriter();
        writer.Write(section.Cell.Value);
        writer.Write(section.Base.Units);
        writer.Write(section.Crown.Units);
        return writer.WrittenBytes.ToArray();
    }

    private static Wall WallOf(WorkOrders orders, WorkOrderId order)
    {
        Assert.Single(orders.Walls.Of(order).ToArray());
        return WallOf(orders, order, at: 0);
    }

    private static Wall WallOf(WorkOrders orders, WorkOrderId order, int at)
    {
        Assert.True(orders.Walls.TryGet(orders.Walls.Of(order)[at], out var wall));
        return wall;
    }

    private static WorkOrders New() =>
        new(new WorkOrderSaveContent(ResourceFixtures.Catalogue(), Substrates, WallMaterials));

    private static Context NewContext() => new(ResourceFixtures.Catalogue(), Substrates);

    private static byte[] Export(WorkOrders orders)
    {
        var writer = new CanonicalWriter();
        orders.ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static void Import(WorkOrders orders, byte[] saved, ILoadContext? context = null)
    {
        context ??= NewContext();
        orders.ImportState(new CanonicalReader(saved), orders.StateVersion, context);
        orders.RebuildDerived(context);
    }

    private static WorkOrders Reload(WorkOrders orders)
    {
        var loaded = New();
        Import(loaded, Export(orders));
        return loaded;
    }

    private static ulong Hash(WorkOrders orders) => new StateHasher([orders]).Compute().Total;

    private static SegmentDefinition Define(SegmentTask task, int cell) => new(
        task, new Duration(1_000 + cell), [new TargetCell(new CellIndex(cell), new Elevation(5_000 + cell))]);

    private static PlannedWall Planned(byte material, int cell, int lengthMm = 2_000) => new(
        StepDirection.North,
        material,
        [new CellIndex(cell)],
        [new PlannedSection(new CellIndex(cell), new Elevation(100), new Elevation(900)) { LengthMm = lengthMm }])
    {
        FlatCrown = material == 1 ? new Elevation(900) : null,
    };

    private static void Move(WorkOrders orders, WorkOrderId id, WorkOrderState to) =>
        Assert.True(orders.TryMove(id, to));

    private static void Move(WorkOrders orders, SegmentId id, params State[] path)
    {
        foreach (var to in path)
        {
            Assert.True(orders.TryMove(id, to));
        }
    }

    private static WorkOrderId OrderIn(WorkOrders orders, WorkOrderState state)
    {
        var id = orders.Create([Define(SegmentTask.Cut, 1)]);
        WorkOrderState[] path = state switch
        {
            WorkOrderState.ConfirmedNotStarted => [],
            WorkOrderState.Started => [WorkOrderState.Started],
            WorkOrderState.Blocked => [WorkOrderState.Blocked],
            WorkOrderState.Closing => [WorkOrderState.Started, WorkOrderState.Closing],
            WorkOrderState.Cancelled => [WorkOrderState.Cancelled],
            _ => [WorkOrderState.Started],
        };
        foreach (var to in path)
        {
            Move(orders, id, to);
        }

        if (state == WorkOrderState.Finished)
        {
            Move(orders, orders.Segments.Of(id)[0], State.InProgress, State.Finished);
            Move(orders, id, WorkOrderState.Finished);
        }

        return id;
    }

    private static (WorkOrderId Order, SegmentId[] Segments) OrderWithASegmentInEachState(WorkOrders orders)
    {
        var order = orders.Create(
            [
                Define(SegmentTask.Cut, 20),
                Define(SegmentTask.Fill, 21),
                Define(SegmentTask.Wall, 22),
                Define(SegmentTask.Cut, 23),
                Define(SegmentTask.Cut, 24),
                Define(SegmentTask.Cut, 25),
                Define(SegmentTask.Cut, 26),
            ],
            walls: [Planned(1, 22)]);
        var ids = orders.Segments.Of(order).ToArray();
        Move(orders, ids[1], State.WaitingForEarth);
        Move(orders, ids[2], State.WaitingForMaterial);
        Move(orders, ids[3], State.InProgress);
        Move(orders, ids[4], State.Underwater);
        Move(orders, ids[5], State.InProgress, State.Finished);
        Move(orders, ids[6], State.Cancelled);

        var earth = new LotVariant(ResourceFixtures.Catalogue().IdOf("earth"), [1, 0], [0, 1]);
        orders.Segments.Reserve(ids[1], new EarthReservation(
            [new FillLayer(new CellIndex(21), 1, true, 300)],
            [new EarthSource(new SiteId(5), earth, 4_000, ids[5])]));
        orders.Segments.Keep(ids[5], [new EarthSource(new SiteId(6), earth, 2_500)]);
        return (order, ids);
    }

    private static (WorkOrderId Half, WorkOrderId Finished, WorkOrderId Closing) WallsAndAnOpenStep(
        WorkOrders orders)
    {
        var two = new PlannedWall(
            StepDirection.West,
            0,
            [new CellIndex(30), new CellIndex(31)],
            [
                new PlannedSection(new CellIndex(30), new Elevation(100), new Elevation(700)) { LengthMm = 2_000 },
                new PlannedSection(new CellIndex(31), new Elevation(200), new Elevation(800)) { LengthMm = 2_309 },
            ]);
        var half = orders.Create([Define(SegmentTask.Wall, 30), Define(SegmentTask.Wall, 31)], walls: [two]);
        Move(orders, orders.Segments.Of(half)[0], State.InProgress, State.Finished);

        var finished = orders.Create([Define(SegmentTask.Wall, 32)], walls: [Planned(1, 32)]);
        Move(orders, finished, WorkOrderState.Started);
        Move(orders, orders.Segments.Of(finished)[0], State.InProgress, State.Finished);
        Move(orders, finished, WorkOrderState.Finished);

        var closing = OrderIn(orders, WorkOrderState.Closing);
        Assert.True(orders.AddOpenStep(closing, new OpenStep(
            new ClosingEdgeId(new CellIndex(12), SegmentKind.Fill),
            OpenStepCause.UnderWater,
            [new CellIndex(12), new CellIndex(13)])));
        return (half, finished, closing);
    }

    private static long[] ServiceOrderOf(WorkOrders orders)
    {
        var ids = new List<SegmentId>();
        orders.AppendInServiceOrder(ids);
        return [.. ids.Select(id => id.Value)];
    }

    private sealed class Context(IContentTable<ResourceDefinition> resources, IReadOnlyList<string> substrates)
        : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) => table switch
        {
            "resources" => [.. savedTextIds.Select(resources.IdOf)],
            "substrates" => [.. savedTextIds.Select(id => substrates.ToList().IndexOf(id))],
            _ => throw new ArgumentOutOfRangeException(nameof(table), table, "No such content table."),
        };
    }
}
