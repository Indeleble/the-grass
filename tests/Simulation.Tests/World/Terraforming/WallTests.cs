using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The retaining walls of a work order (terraforming, rules 3 and 9; F3 and F5).
public class WallTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Metre = Elevation.UnitsPerMetre;
    private const byte Stone = 0;
    private const byte Wood = 1;
    private const long HourMs = 3_600_000;
    private const int FirstX = 10;
    private const int WallZ = 20;
    private const string Validation = "validation";

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // CA-72: the ground to the north of the line stands from 1 m to 2 m above it.
    [Fact]
    public void Confirm_AWallOfVaryingHeight_HasBaseAndCrownPerCell()
    {
        var game = new Game(Scarp(x => Metre + (Math.Clamp(x - FirstX, 0, 9) * Metre / 9)));
        var line = Line(10);

        var id = game.ConfirmedOrder([], Wall(line, Stone));

        var wall = game.OnlyWallOf(id);
        Assert.Equal(Stone, wall.Material);
        Assert.Equal(StepDirection.North, wall.Facing);
        Assert.Equal(line, wall.Cells);
        Assert.Equal(line, wall.Sections.Select(section => section.Cell));
        Assert.All(wall.Sections, section => Assert.Equal(Ground, section.Base.Units));
        Assert.Equal(
            line.Select((_, at) => Ground + Metre + (at * Metre / 9)),
            wall.Sections.Select(section => section.Crown.Units));
    }

    [Fact]
    public void Confirm_AWall_HasOneWallSegmentPerCellWithItsWork()
    {
        var game = new Game(Scarp(_ => Metre));

        var id = game.ConfirmedOrder([], Wall(Line(3), Stone));

        var sections = game.OnlyWallOf(id).Sections;
        Assert.Equal(game.Orders.Segments.Of(id).ToArray(), sections.Select(section => section.Segment));
        foreach (var section in sections)
        {
            Assert.True(game.Orders.Segments.TryGet(section.Segment, out var segment));
            Assert.Equal(SegmentTask.Wall, segment.Task);

            // 2 m of line by 1 m of height at 4 h/m².
            Assert.Equal(new Duration(8 * HourMs), segment.Work);
            Assert.Equal(
                [new TargetCell(section.Cell, section.Crown)],
                game.Orders.Segments.CellsOf(section.Segment).ToArray());
        }
    }

    [Fact]
    public void Confirm_AWallAcrossADiagonal_MeasuresTheDiagonalOfTheCell()
    {
        var game = new Game(Scarp(_ => Metre));

        var id = game.ConfirmedOrder([], new WallLine([Cell(20, WallZ)], StepDirection.NorthEast, Stone));

        // 2.828 m by 1 m at 4 h/m².
        Assert.Equal(new Duration(40_723_200), game.Orders.WorkOf(id));
    }

    // CA-72: the footprint of a wall is the cells of its line.
    [Fact]
    public void Confirm_AWall_TakesUpTheCellsOfItsLineOnly()
    {
        var game = new Game(Scarp(_ => Metre));

        var evaluation = game.Evaluate([], Wall(Line(10), Stone));
        var id = game.ConfirmedOrder([], Wall(Line(10), Stone));

        Assert.Equal(Line(10), evaluation.Footprint);
        foreach (var cell in Line(10))
        {
            Assert.True(game.Orders.TryGetUnfinishedAt(cell, out var found));
            Assert.Equal(id, found);
        }

        Assert.False(game.Orders.TryGetUnfinishedAt(Cell(FirstX + 10, WallZ), out _));
    }

    // CA-72: a neighbouring order that shares no cell can be built.
    [Theory]
    [InlineData(WallZ, false)]
    [InlineData(WallZ + 1, true)]
    public void Confirm_AFillBesideTheWall_IsBuildableIfItSharesNoCell(int z, bool accepted)
    {
        var game = new Game(Scarp(_ => Metre));
        game.ConfirmedOrder([], Wall(Line(10), Stone));

        var outcome = game.Confirm([new TargetCell(Cell(40, 40), new Elevation(Ground + Metre))]);
        var beside = game.Confirm([], Wall([Cell(FirstX, z)], Stone));

        Assert.True(outcome.Applied);
        Assert.Equal(accepted, beside.Applied);
    }

    // Rule 9 and F5.
    [Theory]
    [InlineData(Stone, 4 * Metre, 3 * Metre)]
    [InlineData(Stone, 3 * Metre, 3 * Metre)]
    [InlineData(Wood, 2 * Metre, 3 * Metre / 2)]
    public void Confirm_ADropAboveTheMaximum_MakesTheWallOfTheMaximumHeight(byte material, int drop, int height)
    {
        var game = new Game(Scarp(_ => drop));

        var id = game.ConfirmedOrder([], Wall(Line(1), material));

        Assert.Equal(Ground + height, Assert.Single(game.OnlyWallOf(id).Sections).Crown.Units);
    }

    [Fact]
    public void Confirm_WhereThereIsNoDrop_ThereIsNoWall()
    {
        var game = new Game(Scarp(x => x < FirstX + 2 ? Metre : x < FirstX + 4 ? 0 : -Metre));

        var id = game.ConfirmedOrder([], Wall(Line(6), Stone));

        Assert.Equal(Line(2), game.OnlyWallOf(id).Sections.Select(section => section.Cell));
        Assert.Equal(2, game.Orders.Segments.Of(id).Length);
    }

    [Fact]
    public void Confirm_AWallWithNoDropAtAll_IsFinishedAtOnce()
    {
        var game = new Game(Scarp(_ => 0));

        var id = game.ConfirmedOrder([], Wall(Line(3), Stone));

        Assert.True(game.Orders.TryGetState(id, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.Empty(game.Orders.Walls.Of(id).ToArray());
    }

    // CA-128: a wall has no high side, so the sense its face is sent with tells nothing apart.
    [Theory]
    [InlineData(StepDirection.North, StepDirection.South, 0, 0)]
    [InlineData(StepDirection.NorthEast, StepDirection.SouthWest, 0, 0)]
    [InlineData(StepDirection.North, StepDirection.South, -Metre, Metre)]
    public void Confirm_AWallFacedEitherWay_IsTheSameWall(
        StepDirection one, StepDirection other, int south, int north)
    {
        // Ground two metres over the wall to the north, or a cut to the south and a fill to the north of it.
        var height = north == 0 ? 2 * Metre : 0;
        ImmutableArray<TargetCell> area = north == 0 ? [] :
        [
            .. Line(3).Select(cell => new TargetCell(new CellIndex(cell.Value - Side), new Elevation(Ground + north))),
            .. Line(3).Select(cell => new TargetCell(new CellIndex(cell.Value + Side), new Elevation(Ground + south))),
        ];
        var first = new Game(Scarp(_ => height));
        var second = new Game(Scarp(_ => height));

        var a = first.ConfirmedOrder(area, new WallLine([.. Line(3)], one, Stone));
        var b = second.ConfirmedOrder(area, new WallLine([.. Line(3)], other, Stone));

        Assert.Equal(first.OnlyWallOf(a).Sections, second.OnlyWallOf(b).Sections);
        Assert.Equal(3, first.OnlyWallOf(a).Sections.Length);
        Assert.Equal(first.Orders.WorkOf(a), second.Orders.WorkOf(b));
        Assert.Equal(first.Hash(), second.Hash());
    }

    // D95: the wall reaches the higher of its two sides, whichever way it faces.
    [Fact]
    public void Confirm_AWallFacedTowardsTheLowerSide_ReachesTheHigherOne()
    {
        var game = new Game(Scarp(_ => Metre));

        var id = game.ConfirmedOrder([], new WallLine([.. Line(3)], StepDirection.South, Stone));

        Assert.All(
            game.OnlyWallOf(id).Sections,
            section => Assert.Equal(Ground + Metre, section.Crown.Units));
    }

    // The base is the level the order leaves where the wall stands.
    [Fact]
    public void Confirm_AWallAlongACut_StandsOnTheCutLevel()
    {
        var game = new Game(Scarp(_ => 0));
        var line = Line(3);
        ImmutableArray<TargetCell> area = [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))];

        var id = game.ConfirmedOrder(area, Wall(line, Stone));

        Assert.All(game.OnlyWallOf(id).Sections, section =>
        {
            Assert.Equal(Ground - Metre, section.Base.Units);
            Assert.Equal(Ground, section.Crown.Units);
        });
    }

    // CA-28
    [Fact]
    public void Confirm_AWallWithCutsAndFills_ServesTheWallFirst()
    {
        var game = new Game(Scarp(_ => 0));
        var line = Line(6);
        ImmutableArray<TargetCell> area =
        [
            .. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre))),
            new TargetCell(Cell(40, 40), new Elevation(Ground + Metre)),
        ];

        game.ConfirmedOrder(area, Wall(line, Stone));
        var served = new List<SegmentId>();
        game.Orders.AppendInServiceOrder(served);

        var tasks = served.Select(id =>
        {
            Assert.True(game.Orders.Segments.TryGet(id, out var segment));
            return segment.Task;
        }).ToList();
        Assert.Equal(Enumerable.Repeat(SegmentTask.Wall, 6), tasks.Take(6));
        Assert.DoesNotContain(SegmentTask.Wall, tasks.Skip(6));
        Assert.Contains(SegmentTask.Cut, tasks);
        Assert.Contains(SegmentTask.Fill, tasks);
    }

    [Fact]
    public void Confirm_TwoWalls_KeepsEachWithItsOwnSections()
    {
        var game = new Game(Scarp(_ => Metre));

        var id = game.ConfirmedOrder([], Wall(Line(2), Stone), Wall([Cell(30, WallZ)], Wood));

        var walls = game.Orders.Walls.Of(id).ToArray().Select(game.WallOf).ToList();
        Assert.Equal([Stone, Wood], walls.Select(wall => wall.Material));
        Assert.Equal([2, 1], walls.Select(wall => wall.Sections.Length));
        Assert.All(walls, wall => Assert.Equal(id, wall.Order));
    }

    [Fact]
    public void Hash_TellsTheMaterialOfAWall()
    {
        var stone = new Game(Scarp(_ => Metre));
        var wood = new Game(Scarp(_ => Metre));

        stone.ConfirmedOrder([], Wall(Line(1), Stone));
        wood.ConfirmedOrder([], Wall(Line(1), Wood));

        Assert.NotEqual(stone.Hash(), wood.Hash());
    }

    [Fact]
    public void Confirm_AnUnknownMaterial_IsRejected()
    {
        var game = new Game(Scarp(_ => Metre));

        var outcome = game.Confirm([], Wall(Line(1), 2));

        Assert.Equal(WorkOrderRejections.UnknownWallMaterial, outcome.Reason);
        Assert.Equal(0, game.Orders.Count);
    }

    [Theory]
    [InlineData(Side * Side)]
    [InlineData(5)] // On the north edge: there is no cell on one of its sides.
    [InlineData((Side * (Side - 1)) + 5)] // On the south edge.
    public void Confirm_AWallReachingOffTheMap_IsRejected(int cell)
    {
        var game = new Game(Scarp(_ => Metre));

        var outcome = game.Confirm([], Wall([new CellIndex(cell)], Stone));

        Assert.Equal(WorkOrderRejections.NotOnMap, outcome.Reason);
    }

    // CA-101: a free wall asks for its height, up to what its material holds.
    [Theory]
    [InlineData(Stone, 3 * Metre, true)]
    [InlineData(Stone, (3 * Metre) + (Metre / 100), false)]
    [InlineData(Wood, 3 * Metre / 2, true)]
    [InlineData(Wood, (3 * Metre / 2) + (Metre / 100), false)]
    public void Confirm_AFreeWall_IsBuildableUpToTheMaximumOfItsMaterial(byte material, int height, bool accepted)
    {
        var game = new Game(Scarp(_ => 0));

        var outcome = game.Confirm([], FreeWall(Line(3), material, height));

        Assert.Equal(accepted, outcome.Applied);
        Assert.Equal(accepted ? ReasonCode.None : WorkOrderRejections.WallTooHigh, outcome.Reason);
        Assert.Equal(accepted ? 1 : 0, game.Orders.Count);
    }

    // CA-101
    [Theory]
    [InlineData(0)]
    [InlineData(-Metre)]
    public void CheckShape_AFreeWallWithoutHeight_IsRejected(int height)
    {
        var command = new ConfirmWorkOrderCommand([], [FreeWall(Line(1), Stone, height)]);

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(command));
    }

    // D97: the height asked for stands, whatever the ground at the sides of the wall.
    [Theory]
    [InlineData(0)]
    [InlineData(Metre)]
    [InlineData(5 * Metre)]
    public void Confirm_AFreeWall_HasTheHeightAskedForWhateverTheDrop(int drop)
    {
        var game = new Game(Scarp(_ => drop));
        var line = Line(3);

        var id = game.ConfirmedOrder([], FreeWall(line, Stone, 2 * Metre));

        var sections = game.OnlyWallOf(id).Sections;
        Assert.Equal(line, sections.Select(section => section.Cell));
        Assert.All(sections, section => Assert.Equal(Ground + (2 * Metre), section.Crown.Units));
    }

    // "Follows the ground": each section measures the height over its own base.
    [Fact]
    public void Confirm_AFreeWallAlongACut_MeasuresItsHeightFromTheCutLevel()
    {
        var game = new Game(Scarp(_ => 0));
        var line = Line(3);
        ImmutableArray<TargetCell> area = [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))];

        var id = game.ConfirmedOrder(area, FreeWall(line, Stone, 2 * Metre));

        Assert.All(game.OnlyWallOf(id).Sections, section =>
        {
            Assert.Equal(Ground - Metre, section.Base.Units);
            Assert.Equal(Ground + Metre, section.Crown.Units);
        });
    }

    // CA-124: natural ground over the crown stays as it is, and only the face of the wall is paid for.
    [Fact]
    public void Evaluate_AFreeWallAtTheFootOfHigherGround_HasNoBatterNorCut()
    {
        var game = new Game(Scarp(_ => 2 * Metre));

        var evaluation = game.Evaluate([], FreeWall(Line(3), Stone, Metre));

        Assert.True(evaluation.IsBuildable);
        Assert.Equal(Line(3), evaluation.Footprint);
        Assert.All(evaluation.Segments, segment =>
        {
            Assert.Equal(SegmentTask.Wall, segment.Task);

            // 2 m of line by 1 m of height at 4 h/m².
            Assert.Equal(new Duration(8 * HourMs), segment.Work);
        });
        Assert.All(
            Assert.Single(evaluation.Walls).Sections,
            section => Assert.Equal(Ground + Metre, section.Crown.Units));
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheHeightOfAWall()
    {
        var command = new ConfirmWorkOrderCommand(
            [], [FreeWall(Line(2), Stone, 2 * Metre), Wall([Cell(1, 1)], Wood)]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([2 * Metre, null], read.Walls.Select(wall => wall.HeightUnits));
        Assert.Equal(command.Walls.SelectMany(wall => wall.Cells), read.Walls.SelectMany(wall => wall.Cells));
    }

    [Fact]
    public void Codec_ReadsVersionTwoAsWallsWithoutAHeight()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(2);
        writer.WriteCount(0);
        writer.WriteCount(1);
        writer.Write((byte)StepDirection.North);
        writer.Write(Wood);
        writer.WriteCount(1);
        writer.Write(7);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        var wall = Assert.Single(read.Walls);
        Assert.Null(wall.HeightUnits);
        Assert.Equal(Wood, wall.Material);
        Assert.Equal([new CellIndex(7)], wall.Cells);
    }

    [Fact]
    public void CheckShape_AMalformedWall_IsRejected()
    {
        WallLine[][] malformed =
        [
            [Wall([], Stone)],
            [new WallLine(default, StepDirection.North, Stone)],
            [Wall([Cell(1, 1), Cell(1, 1)], Stone)],
            [Wall([Cell(1, 1)], Stone), Wall([Cell(1, 1)], Wood)],
            [new WallLine([Cell(1, 1)], (StepDirection)8, Stone)],
        ];

        Assert.All(malformed, walls => Assert.NotNull(
            ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [.. walls]))));
        Assert.Null(ConfirmWorkOrderCommand.CheckShape(
            new ConfirmWorkOrderCommand([], [Wall(Line(2), Stone)])));
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheWalls()
    {
        var command = new ConfirmWorkOrderCommand(
            [new TargetCell(Cell(3, 4), new Elevation(Ground))],
            [Wall(Line(2), Wood), new WallLine([Cell(1, 1)], StepDirection.SouthEast, Stone)]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Area, read.Area);
        Assert.Equal(
            command.Walls.Select(wall => (wall.Facing, wall.Material)),
            read.Walls.Select(wall => (wall.Facing, wall.Material)));
        Assert.Equal(command.Walls.SelectMany(wall => wall.Cells), read.Walls.SelectMany(wall => wall.Cells));
    }

    [Fact]
    public void Codec_ReadsVersionOneAsAnOrderWithoutWalls()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(1);
        writer.WriteCount(1);
        writer.Write(7);
        writer.Write(Ground);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([new TargetCell(new CellIndex(7), new Elevation(Ground))], read.Area);
        Assert.True(read.Walls.IsEmpty);
    }

    // CA-117: bases from 100 m to 101 m and 1.5 m asked for.
    [Fact]
    public void Confirm_AFlatWall_CrownsEverySectionAtTheHighestBasePlusTheHeight()
    {
        var game = new Game(Slope);
        var highest = game.HighestBase([], FlatWall(Line(3), Stone, default));

        var id = game.ConfirmedOrder([], FlatWall(Line(3), Stone, new Elevation(highest.Units + (3 * Metre / 2))));

        var sections = game.OnlyWallOf(id).Sections;
        Assert.Equal(new Elevation(Ground + Metre), highest);
        Assert.All(sections, section => Assert.Equal(Ground + (5 * Metre / 2), section.Crown.Units));
        Assert.Equal(5 * Metre / 2, sections.Max(section => section.Crown.Units - section.Base.Units));
    }

    // CA-117
    [Fact]
    public void Confirm_AWallFollowingTheGround_MeasuresTheHeightOnEverySection()
    {
        var game = new Game(Slope);

        var id = game.ConfirmedOrder([], FreeWall(Line(3), Stone, 3 * Metre / 2));

        Assert.All(
            game.OnlyWallOf(id).Sections,
            section => Assert.Equal(3 * Metre / 2, section.Crown.Units - section.Base.Units));
        Assert.Null(game.OnlyWallOf(id).FlatCrown);
    }

    // The highest base is the one the order leaves, not the one of the ground.
    [Fact]
    public void HighestBase_OfAWallAlongAFill_IsTheFilledLevel()
    {
        var game = new Game(Slope);

        var highest = game.HighestBase(
            [new TargetCell(Cell(FirstX, WallZ), new Elevation(Ground + (2 * Metre)))],
            FlatWall(Line(3), Stone, default));

        Assert.Equal(new Elevation(Ground + (2 * Metre)), highest);
    }

    // CA-118: the lowest base is 100 m and the highest 101 m.
    [Theory]
    [InlineData(Ground + (3 * Metre), true)]
    [InlineData(Ground + (3 * Metre) + (Metre / 100), false)]
    public void Confirm_AFlatWall_IsBuildableUpToTheMaximumOnItsLowestSection(int crown, bool accepted)
    {
        var game = new Game(Slope);

        var outcome = game.Confirm([], FlatWall(Line(3), Stone, new Elevation(crown)));

        Assert.Equal(accepted ? ReasonCode.None : WorkOrderRejections.WallTooHigh, outcome.Reason);
        Assert.Equal(accepted ? 1 : 0, game.Orders.Count);
    }

    // CA-126, D101: no section where the ground already reaches the level, and still one wall.
    [Theory]
    [InlineData(Ground + Metre, 2)]
    [InlineData(Ground + (Metre / 2), 1)]
    public void Confirm_AWallToALevel_HasNoSectionWhereTheBaseReachesIt(int crown, int sections)
    {
        var game = new Game(Slope);

        var id = game.ConfirmedOrder([], FlatWall(Line(3), Stone, new Elevation(crown)));

        var wall = game.OnlyWallOf(id);
        Assert.Equal(Line(sections), wall.Sections.Select(section => section.Cell));
        Assert.Equal(Line(3), wall.Cells);
        Assert.Equal(new Elevation(crown), wall.FlatCrown);
    }

    // CA-126, D100: the plan marks the cells where the wall would pass the maximum.
    [Theory]
    [InlineData(Ground + (3 * Metre) + (Metre / 4), 1)]
    [InlineData(int.MaxValue, 3)]
    public void Evaluate_AWallToALevelAboveTheMaximum_TellsTheCellsThatPassIt(int crown, int tooHigh)
    {
        var game = new Game(Slope);

        var evaluation = game.Evaluate([], FlatWall(Line(3), Stone, new Elevation(crown)));

        Assert.Equal(WorkOrderRejections.WallTooHigh, evaluation.Reason);
        Assert.Equal(Line(tooHigh), evaluation.TooHigh);
        Assert.Equal(Line(3), evaluation.Footprint);
        Assert.Empty(evaluation.Segments);
    }

    [Fact]
    public void Hash_TellsAFlatWallFromOneThatFollowsTheGround()
    {
        var flat = new Game(Scarp(_ => 0));
        var following = new Game(Scarp(_ => 0));

        flat.ConfirmedOrder([], FlatWall(Line(2), Stone, new Elevation(Ground + Metre)));
        following.ConfirmedOrder([], FreeWall(Line(2), Stone, Metre));

        Assert.NotEqual(flat.Hash(), following.Hash());
    }

    [Fact]
    public void CheckShape_AWallWithAHeightAndALevel_IsRejected()
    {
        var wall = FreeWall(Line(1), Stone, Metre) with { FlatCrown = new Elevation(Ground + Metre) };

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand([], [wall])));
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheLevelOfAWall()
    {
        var command = new ConfirmWorkOrderCommand(
            [], [FlatWall(Line(2), Stone, new Elevation(Ground + Metre)), Wall([Cell(1, 1)], Wood)]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([new Elevation(Ground + Metre), null], read.Walls.Select(wall => wall.FlatCrown));
        Assert.Equal(command.Walls.SelectMany(wall => wall.Cells), read.Walls.SelectMany(wall => wall.Cells));
    }

    [Fact]
    public void Codec_ReadsVersionThreeAsWallsWithoutALevel()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(3);
        writer.WriteCount(0);
        writer.WriteCount(1);
        writer.Write((byte)StepDirection.North);
        writer.Write(Wood);
        writer.Write((byte)1);
        writer.Write(Metre);
        writer.WriteCount(1);
        writer.Write(7);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        var wall = Assert.Single(read.Walls);
        Assert.Null(wall.FlatCrown);
        Assert.Equal(Metre, wall.HeightUnits);
        Assert.Equal([new CellIndex(7)], wall.Cells);
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Line(int cells) =>
        [.. Enumerable.Range(FirstX, cells).Select(x => Cell(x, WallZ))];

    private static WallLine Wall(IEnumerable<CellIndex> cells, byte material) =>
        new([.. cells], StepDirection.North, material);

    private static WallLine FreeWall(IEnumerable<CellIndex> cells, byte material, int height) =>
        new([.. cells], StepDirection.North, material, height);

    private static WallLine FlatWall(IEnumerable<CellIndex> cells, byte material, Elevation crown) =>
        new([.. cells], StepDirection.North, material, FlatCrown: crown);

    // The ground rises half a metre with each cell of the line, from 100 m at its first one to 101 m.
    private static int Slope(int x, int z) => Ground + (Math.Clamp(x - FirstX, 0, 2) * Metre / 2);

    // Flat up to the line of the wall; north of it, the ground stands at the height given for each column.
    private static Func<int, int, int> Scarp(Func<int, int> height) =>
        (x, z) => z < WallZ ? Ground + height(x) : Ground;

    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;
        private readonly CommandQueue _queue;

        public Game(Func<int, int, int> level)
        {
            var terrain = TerrainOf(level);
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var id = stockpiles.Add([new CellIndex((Side * Side) - 1)], new StorageSites(resources).Create());
            stockpiles.MarkPrepared(id);
            _validation = new WorkOrderValidation(
                terrain,
                Substrates,
                TerraformingSamples.Parameters,
                Orders,
                SurplusDoubles.Surplus(terrain, Orders, stockpiles, ["silt"], Substrates, Side));
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([Validation], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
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
                MaxBatterAngleDeg = 45,
            },
        ];

        public WorkOrders Orders { get; } = new(new WorkOrderSaveContent(
            SurplusDoubles.Catalogue,
            ["silt"],
            [.. TerraformingSamples.Parameters.WallMaterials.Select(material => material.ResourceId)]));

        public WorkOrderEvaluation Evaluate(ImmutableArray<TargetCell> area, params WallLine[] walls) =>
            _validation.Evaluate(area.AsSpan(), [.. walls]);

        public Elevation HighestBase(ImmutableArray<TargetCell> area, WallLine wall) =>
            _validation.HighestBase(area.AsSpan(), wall);

        public CommandOutcome Confirm(ImmutableArray<TargetCell> area, params WallLine[] walls)
        {
            var ticket = _queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(area, [.. walls]));
            _queue.ApplyPending(1);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public WorkOrderId ConfirmedOrder(ImmutableArray<TargetCell> area, params WallLine[] walls)
        {
            var outcome = Confirm(area, walls);
            Assert.True(outcome.Applied);
            return new WorkOrderId(outcome.ResultValue);
        }

        public Wall WallOf(WallId id)
        {
            Assert.True(Orders.Walls.TryGet(id, out var wall));
            return wall;
        }

        public Wall OnlyWallOf(WorkOrderId order) => WallOf(Assert.Single(Orders.Walls.Of(order).ToArray()));

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        private static TerrainGrid TerrainOf(Func<int, int, int> level)
        {
            var surface = Enumerable.Range(0, Side * Side).Select(at => level(at % Side, at / Side)).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(top => top - (10 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
