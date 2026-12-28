using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>An order to dig keeps the shape drawn: axis, width and bottom (terraforming, "shape of what is dug").
/// </summary>
public sealed class ExcavationShapeTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Bottom = Ground - Elevation.UnitsPerMetre;

    // Written by the code of version 3: one order with a cut of cell 7 and no walls.
    private const string VersionThree =
        "000000000000000002000000000000000100000001000000000000000000000000000000000000000000000000000100000007000000"
        + "000000000000000002000000000000000100000001000000000000000100000000000000000000E80300000000000001000000"
        + "07000000881300000000000000010000000000000000000000";

    private static readonly string[] Substrates = ["substrate.clay", "substrate.rock"];
    private static readonly string[] WallMaterials = ["stone", "wood"];

    // A line, an arc and a line again.
    private static readonly ExcavationShape Curved = new(
        [new Mm2(-500, 1_000), new Mm2(4_000, 1_000), new Mm2(9_000, 6_000), new Mm2(9_000, 12_000)],
        4_000,
        new Elevation(Bottom))
    {
        Pieces = [new Primitive(0), new Primitive(-1_250), new Primitive(0)],
    };

    private static readonly ExcavationShape Straight =
        new([new Mm2(40_000, 40_000), new Mm2(48_000, 40_000)], 2_000, new Elevation(-7));

    [Fact]
    public void Codec_WritesAndReadsBackTheShapes_AlsoInABatch()
    {
        var command = new ConfirmWorkOrderCommand(
            [Target(3, 3)], default, [new WorkOrderPart([Target(20, 20)]) { Shapes = [Straight] }])
        {
            Shapes = [Curved, Straight],
        };
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        AssertSame([Curved, Straight], read.Shapes);
        AssertSame([Straight], Assert.Single(read.Batch).Shapes);
    }

    [Fact]
    public void Codec_ReadsVersionEightAsAnOrderWithoutShapes()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(8);
        writer.WriteCount(1);
        writer.Write(7);
        writer.Write(Bottom);
        writer.WriteCount(0);
        writer.WriteCount(0);
        writer.Write(true);
        writer.Write(5L);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Empty(read.Shapes);
        Assert.Equal([new CellIndex(7)], read.Area.Select(target => target.Cell));
        Assert.Equal(5UL, read.Fingerprint.Value);
    }

    [Fact]
    public void Register_DeclaresTheVersionWithShapes() =>
        Assert.Equal(9, ConfirmWorkOrderCommand.Declaration.Version);

    public static TheoryData<int, int, int, bool> Shapes => new()
    {
        { 2, 0, 1, true },
        { 3, 0, 1, true },
        { 3, 2, 1, true },
        { 1, 0, 1, false },
        { 0, 0, 1, false },
        { 2, 0, 0, false },
        { 2, 0, -1, false },
        { 3, 1, 1, false },
        { 3, 3, 1, false },
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void CheckShape_AShapeNeedsTwoPointsAWidthAndAPiecePerSegment(
        int points, int pieces, int widthMm, bool isAccepted)
    {
        var shape = new ExcavationShape(
            [.. Enumerable.Range(0, points).Select(at => new Mm2(at * 1_000, 0))], widthMm, new Elevation(Bottom))
        {
            Pieces = [.. Enumerable.Repeat(new Primitive(10), pieces)],
        };
        var alone = new ConfirmWorkOrderCommand([Target(3, 3)]) { Shapes = [shape] };
        var inABatch = new ConfirmWorkOrderCommand(
            [Target(3, 3)], default, [new WorkOrderPart([Target(20, 20)]) { Shapes = [shape] }]);

        Assert.Equal(isAccepted, ConfirmWorkOrderCommand.CheckShape(alone) is null);
        Assert.Equal(isAccepted, ConfirmWorkOrderCommand.CheckShape(inABatch) is null);
    }

    // An arc bends at most half its chord: here the chord is one metre. A segment of no length is a line.
    [Theory]
    [InlineData(1_000, 500, true)]
    [InlineData(1_000, -500, true)]
    [InlineData(1_000, 501, false)]
    [InlineData(1_000, -501, false)]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    public void CheckShape_AnArcOfAShapeFitsItsChord(int chordMm, int sagittaMm, bool isAccepted)
    {
        var shape = new ExcavationShape([new Mm2(0, 0), new Mm2(chordMm, 0)], 2_000, new Elevation(Bottom))
        {
            Pieces = [new Primitive(sagittaMm)],
        };

        var command = new ConfirmWorkOrderCommand([Target(3, 3)]) { Shapes = [shape] };

        Assert.Equal(isAccepted, ConfirmWorkOrderCommand.CheckShape(command) is null);
    }

    [Fact]
    public void Confirm_TheOrderKeepsItsShapes_AndEachPartOfABatchItsOwn()
    {
        var game = new Game();

        var first = game.Confirm(new ConfirmWorkOrderCommand(
            [Target(3, 3)], default, [new WorkOrderPart([Target(20, 20)]) { Shapes = [Straight] }])
        {
            Shapes = [Curved],
        });

        AssertSame([Curved], game.Orders.ShapesOf(first));
        AssertSame([Straight], game.Orders.ShapesOf(new WorkOrderId(first.Value + 1)));
    }

    [Fact]
    public void Confirm_WithAShape_DigsTheCellsItWouldDigWithoutOne()
    {
        var with = new Game();
        var without = new Game();

        var shaped = with.Confirm(new ConfirmWorkOrderCommand([Target(3, 3)]) { Shapes = [Curved] });
        var bare = without.Confirm(new ConfirmWorkOrderCommand([Target(3, 3)]));

        Assert.Empty(without.Orders.ShapesOf(bare));
        Assert.Equal(CellsOf(without.Orders, bare), CellsOf(with.Orders, shaped));
        Assert.Equal(without.Orders.WorkOf(bare), with.Orders.WorkOf(shaped));
    }

    [Fact]
    public void Saving_TheShapesComeBack_AndTheHashTellsThemApart()
    {
        var orders = Shaped(Curved, Straight);
        var again = Shaped(Curved, Straight);
        var otherBottom = Shaped(Curved with { Bottom = new Elevation(Bottom - 1) }, Straight);
        var otherArc = Shaped(
            Curved with { Pieces = [new Primitive(0), new Primitive(1_250), new Primitive(0)] }, Straight);

        var loaded = Reload(orders);

        AssertSame([Curved, Straight], loaded.ShapesOf(new WorkOrderId(1)));
        Assert.Equal(Hash(orders), Hash(loaded));
        Assert.Equal(Hash(orders), Hash(again));
        Assert.NotEqual(Hash(orders), Hash(otherBottom));
        Assert.NotEqual(Hash(orders), Hash(otherArc));
    }

    [Fact]
    public void Saving_TheBackgroundCopyHoldsTheShapes()
    {
        var orders = Shaped(Curved);
        var writer = new CanonicalWriter();

        orders.CaptureForSave(new SnapshotArena()).ExportState(writer);
        var loaded = New();
        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, NewContext());

        AssertSame([Curved], loaded.ShapesOf(new WorkOrderId(1)));
    }

    [Fact]
    public void Saving_ASectionOfVersionThree_HasOrdersWithoutAShape()
    {
        var orders = New();

        orders.ImportState(new CanonicalReader(Convert.FromHexString(VersionThree)), 3, NewContext());

        var id = new WorkOrderId(1);
        Assert.Empty(orders.ShapesOf(id));
        Assert.Equal([7], CellsOf(orders, id));
        Assert.Equal(4, orders.StateVersion);
    }

    [Theory]
    [InlineData(1, 2_000)]
    [InlineData(2, 0)]
    public void Saving_AShapeThatNoCommandCanSend_IsRejected(int points, int widthMm)
    {
        var shape = new ExcavationShape(
            [.. Enumerable.Range(0, points).Select(at => new Mm2(at, 0))], widthMm, new Elevation(Bottom));
        var writer = new CanonicalWriter();
        Shaped(shape).ExportState(writer);
        var target = New();

        Assert.Throws<InvalidDataException>(() => target.ImportState(
            new CanonicalReader(writer.WrittenBytes.ToArray()), target.StateVersion, NewContext()));
        Assert.Equal(0, target.Count);
    }

    private static WorkOrders Shaped(params ExcavationShape[] shapes)
    {
        var orders = New();
        orders.Create(
            [new SegmentDefinition(SegmentTask.Cut, new Duration(1_000), [Target(7, 0)])], shapes: [.. shapes]);
        return orders;
    }

    // Records compare an immutable array by its backing array.
    private static void AssertSame(IReadOnlyList<ExcavationShape> expected, IReadOnlyList<ExcavationShape> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        foreach (var (one, other) in expected.Zip(actual))
        {
            Assert.Equal(one.Axis, other.Axis);
            Assert.Equal(one.WidthMm, other.WidthMm);
            Assert.Equal(one.Bottom, other.Bottom);
            Assert.Equal(one.Pieces, other.Pieces);
        }
    }

    private static int[] CellsOf(WorkOrders orders, WorkOrderId id) =>
    [
        .. orders.Segments.Of(id).ToArray()
            .SelectMany(segment => orders.Segments.CellsOf(segment).ToArray())
            .Select(target => target.Cell.Value),
    ];

    private static TargetCell Target(int x, int z) => new(new CellIndex((z * Side) + x), new Elevation(Bottom));

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static WorkOrders New() =>
        new(new WorkOrderSaveContent(ResourceFixtures.Catalogue(), Substrates, WallMaterials));

    private static Context NewContext() => new();

    private static WorkOrders Reload(WorkOrders orders)
    {
        var writer = new CanonicalWriter();
        orders.ExportState(writer);
        var loaded = New();
        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, NewContext());
        return loaded;
    }

    private static ulong Hash(WorkOrders orders) => new StateHasher([orders]).Compute().Total;

    private sealed class Context : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            var resources = ResourceFixtures.Catalogue();
            return
            [
                .. savedTextIds.Select(id => table == "resources"
                    ? resources.IdOf(id)
                    : Array.IndexOf(Substrates, id)),
            ];
        }
    }

    // A flat valley of silt, the queue and the handler.
    private sealed class Game
    {
        private readonly CommandQueue _queue;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            var terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = new GridShape(Side, Side, chunkSideCells: 16),
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - (2 * Elevation.UnitsPerMetre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var stockpile = stockpiles.Add(
                [new CellIndex((Side * Side) - 1)], new StorageSites(resources).Create());
            stockpiles.MarkPrepared(stockpile);
            var surplus = SurplusDoubles.Surplus(terrain, Orders, stockpiles, ["silt"], Substrates, Side);
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(
                new WorkOrderValidation(terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus), Orders));
        }

        private static IReadOnlyList<Substrate> Substrates { get; } =
        [
            new()
            {
                Type = SubstrateType.Soil,
                InfiltrationMmPerDay = new Ratio(1, 1),
                RetentionMmPerM = new Ratio(1, 1),
                PercolationMmPerDay = new Ratio(1, 1),
                LateralMmPerDay = new Ratio(1, 1),
                FieldCapacityPct = new Ratio(1, 1),
                MaxBatterAngleDeg = 25,
            },
        ];

        public WorkOrders Orders { get; } = new();

        public WorkOrderId Confirm(ConfirmWorkOrderCommand command)
        {
            var ticket = _queue.PlayerInbox.Submit(command);
            _queue.ApplyPending(3);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied);
            return new WorkOrderId(outcome.ResultValue);
        }
    }
}
