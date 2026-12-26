using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>A wall keeps the line that was drawn and each standing section publishes its piece of it.</summary>
public sealed class WallPublishedLineTests
{
    private const int CellCount = 7;

    // Neither axis divides by the seven cells, and Z runs backwards.
    private static readonly WallStretch Drawn = new(new Mm2(1_000, 20_000), new Mm2(11_000, 14_999));

    // CA-H050c-1
    [Fact]
    public void Finished_AnObliqueWall_PublishesPiecesThatRunFromOneEndToTheOther()
    {
        var (orders, order) = Raised(Drawn, Enumerable.Range(0, CellCount));

        var pieces = Published(orders, order).Select(wall => wall.Line).ToArray();

        Assert.Equal(Enumerable.Range(0, CellCount).Select(at => (WallStretch?)Piece(at)), pieces);
        Assert.Equal(Drawn.From, pieces[0]!.Value.From);
        Assert.Equal(Drawn.To, pieces[^1]!.Value.To);
        Assert.All(pieces.Zip(pieces.Skip(1)), pair => Assert.Equal(pair.First!.Value.To, pair.Second!.Value.From));
    }

    // The ends of a mod may be as far apart as an int allows.
    [Fact]
    public void Finished_AVeryLongLine_IsSharedOutWithoutOverflow()
    {
        var line = new WallStretch(new Mm2(int.MinValue, int.MaxValue), new Mm2(int.MaxValue, int.MinValue));
        var (orders, order) = Raised(line, Enumerable.Range(0, CellCount));

        var pieces = Published(orders, order).Select(wall => wall.Line!.Value).ToArray();

        Assert.Equal(line.From, pieces[0].From);
        Assert.Equal(line.To, pieces[^1].To);
        Assert.All(pieces, piece => Assert.True(piece.From.X < piece.To.X && piece.From.Z > piece.To.Z));
    }

    // CA-H050c-2
    [Fact]
    public void Finished_ACellWithoutASection_LeavesItsGap()
    {
        var withSection = new[] { 0, 1, 3, 4, 5, 6 };
        var (orders, order) = Raised(Drawn, withSection);

        var pieces = Published(orders, order).Select(wall => wall.Line);

        Assert.Equal(withSection.Select(at => (WallStretch?)Piece(at)), pieces);
    }

    // CA-H050c-2
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(CellCount - 1)]
    public void Finished_ADemolishedSection_TakesItsPieceAndDoesNotMoveTheOthers(int demolished)
    {
        var (orders, order) = Raised(Drawn, Enumerable.Range(0, CellCount));
        var id = orders.Walls.Of(order)[0];
        Assert.True(orders.Walls.TryGet(id, out var wall));

        orders.Walls.Remove(id, wall.Sections[demolished].Segment);

        Assert.Equal(
            Enumerable.Range(0, CellCount).Where(at => at != demolished).Select(at => (WallStretch?)Piece(at)),
            Published(orders, order).Select(one => one.Line));
    }

    // CA-H050c-3
    [Fact]
    public void Finished_AWallWithoutALine_PublishesNone()
    {
        var (orders, order) = Raised(line: null, Enumerable.Range(0, CellCount));

        Assert.All(Published(orders, order), wall => Assert.Null(wall.Line));
    }

    // CA-H050c-3
    [Fact]
    public void WallPlan_CarriesTheLineOfTheOrder()
    {
        var line = Line(Drawn);

        var planned = WallPlan.Of(Terrain(), TerraformingSamples.Parameters, [], [line]);

        Assert.Equal(Drawn, Assert.Single(planned).Line);
    }

    // CA-H050c-3
    [Fact]
    public void Codec_WritesAndReadsBackTheLine_AlsoInABatch()
    {
        var other = new WallStretch(new Mm2(-5, 0), new Mm2(-5, 1));
        var command = new ConfirmWorkOrderCommand(
            [],
            [Line(Drawn), new WallLine([new CellIndex(100)], StepDirection.North, 0)],
            [new WorkOrderPart([], [new WallLine([new CellIndex(101)], StepDirection.East, 0) { Line = other }])]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([Drawn, null], read.Walls.Select(wall => wall.Line));
        Assert.Equal(other, Assert.Single(Assert.Single(read.Batch).Walls).Line);
    }

    // CA-H050c-3
    [Fact]
    public void Codec_ReadsVersionSevenAsWallsWithoutALine()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(7);
        writer.WriteCount(0);
        writer.WriteCount(1);
        writer.Write((byte)StepDirection.North);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((byte)1);
        writer.Write(2_309);
        writer.WriteCount(1);
        writer.Write(7);
        writer.WriteCount(0);
        writer.Write(true);
        writer.Write(5L);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        var wall = Assert.Single(read.Walls);
        Assert.Null(wall.Line);
        Assert.Equal(2_309, wall.LengthMm);
        Assert.Equal([new CellIndex(7)], wall.Cells);
        Assert.Equal(5UL, read.Fingerprint.Value);
    }

    // CA-H050c-3
    [Fact]
    public void CheckShape_ALineWhoseEndsAreTheSamePoint_IsRejected()
    {
        var point = new Mm2(4, 4);
        var line = Line(new WallStretch(point, point));

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [line])));
        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand(
            [new TargetCell(new CellIndex(0), new Elevation(1))], default, [new WorkOrderPart([], [line])])));
        Assert.Null(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [Line(Drawn)])));
    }

    // CA-H050c-3: no published piece is left without a direction.
    [Theory]
    [InlineData(CellCount - 1, 0)]
    [InlineData(0, 1 - CellCount)]
    [InlineData(CellCount - 1, CellCount - 1)]
    public void CheckShape_ALineShorterThanAMillimetrePerCell_IsRejected(int dx, int dz)
    {
        var line = Line(Short(dx, dz));

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [line])));
    }

    // CA-H050c-3
    [Theory]
    [InlineData(CellCount, 0)]
    [InlineData(0, -CellCount)]
    [InlineData(-1, CellCount)]
    public void CheckShape_ALineOfAMillimetrePerCell_IsAcceptedAndNoPieceIsEmpty(int dx, int dz)
    {
        var line = Short(dx, dz);

        Assert.Null(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [Line(line)])));
        var (orders, order) = Raised(line, Enumerable.Range(0, CellCount));
        Assert.All(Published(orders, order), wall => Assert.NotEqual(wall.Line!.Value.From, wall.Line.Value.To));
    }

    private static WallStretch Short(int dx, int dz) => new(new Mm2(4, 4), new Mm2(4 + dx, 4 + dz));

    private static WallStretch Piece(int at) => new(PointAt(at), PointAt(at + 1));

    private static Mm2 PointAt(int at) => new(
        Drawn.From.X + (int)((long)(Drawn.To.X - Drawn.From.X) * at / CellCount),
        Drawn.From.Z + (int)((long)(Drawn.To.Z - Drawn.From.Z) * at / CellCount));

    private static ImmutableArray<CellIndex> Cells =>
        [.. Enumerable.Range(0, CellCount).Select(at => new CellIndex(100 + at))];

    private static WallLine Line(WallStretch stretch) =>
        new(Cells, StepDirection.North, 0, HeightUnits: 100) { Line = stretch };

    // A wall of seven cells, finished, with a section in the cells at the given positions.
    private static (WorkOrders Orders, WorkOrderId Order) Raised(WallStretch? line, IEnumerable<int> positions)
    {
        var sections = positions.Select(at => new PlannedSection(Cells[at], new Elevation(100), new Elevation(900))
        {
            LengthMm = 2_000,
        }).ToImmutableArray();
        var planned = new PlannedWall(StepDirection.North, 0, Cells, sections) { Line = line };
        var orders = new WorkOrders();
        var order = orders.Create(
            sections.Select(section => new SegmentDefinition(
                SegmentTask.Wall, new Duration(1_000), [new TargetCell(section.Cell, section.Crown)])).ToArray(),
            walls: [planned]);
        foreach (var segment in orders.Segments.Of(order).ToArray())
        {
            Assert.True(orders.TryMove(segment, SegmentState.InProgress));
            Assert.True(orders.TryMove(segment, SegmentState.Finished));
        }

        return (orders, order);
    }

    private static StandingWall[] Published(WorkOrders orders, WorkOrderId order) =>
        [.. StandingWalls.Finished(orders).Where(wall => wall.Order == order)];

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static TerrainGrid Terrain()
    {
        const int side = 16;
        var surface = Enumerable.Repeat(1_000, side * side).ToArray();
        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(side, side, chunkSideCells: 16),
            SubstrateIds = ["silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[side * side],
            BottomSubstrate = new byte[side * side],
            BottomTop = surface.Select(top => top - 500).ToArray(),
            Occupancy = new byte[side * side],
        });
    }
}
