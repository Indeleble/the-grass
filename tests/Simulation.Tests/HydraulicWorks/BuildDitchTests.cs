using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Tests.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.HydraulicWorks;

/// <summary>Story 005: the command that traces a ditch, dug at once.</summary>
public sealed class BuildDitchTests
{
    private const int Side = 32;
    private const int Ground = 100_000;
    private const int TypeWidthCm = 50;
    private const int TypeDepthUnits = 3_000;
    private const int RoadWidthMm = 2_000;
    private const int DirtRoad = 0;
    private const int Footbridge = 1;

    private const int Deep = 5_000;
    private const int Hollow = Ground - 10_000;

    private static readonly DitchProfile Standard = new(TypeWidthCm, TypeDepthUnits, false, false);
    private static readonly Ratio Slope = new(3, 1_000);
    private static readonly GridShape Shape = new(Side, Side, Side);

    [Fact]
    public void Codec_ReadsBackWhatItWrites()
    {
        var types = new CommandTypeRegistry();
        BuildDitches.Register(types);
        var codecs = new CommandCodecs(types);
        BuildDitchCodecs.AddTo(codecs);
        var stroke = new Stroke(
            [new(new(1_000, 2_000), new Anchor(AnchorKind.Node, 3), 40), new(new(9_000, 2_000))], [new Primitive(500)]);
        var command = BuildDitches.TraceOf(
            stroke, 1, new(20, 4_000, true, false), new Ratio(-3, 1_000), [new(2, new Elevation(90_000))],
            [new(4), new(9)]);
        var writer = new CanonicalWriter();

        var second = BuildDitches.TraceOf(Straight(), 0, Standard, Slope, [], [new(11)]);
        var sent = BuildDitches.CommandOf(command, second);

        codecs.Write(in sent, writer);
        var traces = ((BuildDitchCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()))).Traces;

        Assert.Equal(2, traces.Length);
        Assert.Equal(second.Faces, traces[1].Faces);
        var read = traces[0];

        Assert.Equal(stroke.Points.ToArray(), read.Points);
        Assert.Equal(stroke.Primitives.ToArray(), read.Primitives);
        Assert.Equal(command.TypeId, read.TypeId);
        Assert.Equal(command.Profile, read.Profile);
        Assert.Equal(command.Slope, read.Slope);
        Assert.Equal(command.Pins, read.Pins);
        Assert.Equal(command.Faces, read.Faces);
    }

    // What is not a stroke is a defect of its emitter, told as it sends it.
    [Fact]
    public void Emit_PointsThatAreNoStroke_Throws()
    {
        var game = new Game();
        var command = Game.Command(Straight()) with { Primitives = [] };

        var sink = game.Queue.SinkForMod("mod.first");

        Assert.Throws<ArgumentException>(() => sink.Emit(BuildDitches.CommandOf(command)));
    }

    // CA-01 and CA-02: the faces get their canal in the same step and no cell changes its elevation.
    [Fact]
    public void Build_AStraightDitch_RegistersItAndDigsItsFaces()
    {
        var game = new Game();
        var chain = Game.ChainOf(Straight());

        var outcome = game.Build(Straight());

        Assert.True(outcome.Applied);
        var id = Assert.Single(game.Ditches.Ids.ToArray());
        Assert.Equal(id.Value, outcome.ResultValue);
        Assert.Equal(chain.Faces, game.Ditches.FacesOf(id));
        Assert.Equal(Slope, game.Ditches.DitchOf(id).Slope);
        Assert.Equal(
            new DitchProfile(TypeWidthCm, TypeDepthUnits, false, false), game.Ditches.DitchOf(id).Profile);
        var beds = DitchBed.Resolve(
            chain, [.. chain.Faces.Select(_ => new Elevation(Ground))], game.Types.Get(0), Slope, []).BedUnits;
        for (var i = 0; i < chain.Faces.Count; i++)
        {
            var (face, lengthMm) = chain.Faces[i];
            Assert.True(game.Terrain.TryGetChannel(face, out var row));
            Assert.Equal(new FaceChannelRow(face, TypeWidthCm, beds[i], lengthMm, 1_000, false), row);
        }

        Assert.All(
            Enumerable.Range(0, Shape.CellCount),
            cell => Assert.Equal(new Elevation(Ground), game.Terrain.Surface(new CellIndex(cell))));
    }

    // The ground of a face is that of the lower of its two cells.
    [Fact]
    public void Build_BetweenAHighAndALowCell_TakesTheBedFromTheLowOne()
    {
        var game = new Game(heightAt: cell => cell == Cell(1, 2) ? Ground - 1_000 : Ground);
        var stroke = Line(new(1_000, 5_000), new(3_000, 5_000));

        Assert.True(game.Build(stroke).Applied);

        var face = Shape.EastFace(Cell(0, 2));
        Assert.True(game.Terrain.TryGetChannel(face, out var row));
        Assert.Equal(TypeDepthUnits, row.BedUnits);
    }

    // CA-33: the low cell is taken up, and both columns are locked.
    [Fact]
    public void Build_ADitch_TakesTheLowCellOfEachFaceAndLocksBothColumns()
    {
        var game = new Game(heightAt: cell => cell == Cell(1, 2) ? Ground - 1_000 : Ground);

        Assert.True(game.Build(Line(new(1_000, 5_000), new(3_000, 5_000))).Applied);

        Assert.True(game.Terrain.Occupancy(Cell(1, 2)).HasFlag(CellOccupancy.ChannelCell));
        Assert.False(game.Terrain.Occupancy(Cell(0, 2)).HasFlag(CellOccupancy.ChannelCell));
        foreach (var cell in new[] { Cell(0, 2), Cell(1, 2) })
        {
            var dig = TerrainEdit.Excavation(new[] { new CellThickness(cell, 1) });
            Assert.False(new TerrainEditor(game.Terrain).CanApply(dig, out var reason));
            Assert.Equal(TerrainEditReasons.CellBlocked, reason);
        }
    }

    // CA-42
    [Fact]
    public void Build_AStrokeOfLinesAndAnArc_GivesOneDitchWhoseFacesAddUpToItsLength()
    {
        var game = new Game();
        var stroke = new Stroke(
            [new(new(1_000, 5_000)), new(new(13_000, 5_000)), new(new(23_000, 15_000)), new(new(23_000, 31_000))],
            [default, new Primitive(-2_000), default]);
        var length = Game.ChainOf(stroke).LengthMm;

        Assert.True(game.Build(stroke).Applied);

        var id = Assert.Single(game.Ditches.Ids.ToArray());
        Assert.Equal(length, game.Ditches.FacesOf(id).Sum(face => face.LengthMm));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_WithAnotherListOfFaces_IsRejected(bool isLonger)
    {
        var game = new Game();
        var faces = Game.FacesOf(Straight());
        var other = isLonger ? faces.Add(new FaceIndex(0)) : faces.RemoveAt(0);

        game.AssertRejected(Game.Command(Straight()) with { Faces = other }, DitchReasons.FacesMismatch);
    }

    [Fact]
    public void Build_AnUnknownType_IsRejected()
    {
        var game = new Game();

        game.AssertRejected(Game.Command(Straight()) with { TypeId = 1 }, DitchReasons.UnknownType);
    }

    [Fact]
    public void Build_AnArcUnderTheMinimumRadius_IsRejectedAndOneAtItIsAccepted()
    {
        // Half a circle of 4 m of radius.
        var stroke = new Stroke([new(new(5_000, 11_000)), new(new(13_000, 11_000))], [new Primitive(4_000)]);
        var tight = new Game(minRadiusMm: 4_001);

        tight.AssertRejected(Game.Command(stroke), DitchReasons.CurveTooTight);
        Assert.True(new Game(minRadiusMm: 4_000).Build(stroke).Applied);
    }

    [Fact]
    public void Build_LeavingTheMap_IsRejected()
    {
        var game = new Game();

        var outside = Line(new(1_000, 5_000), new(65_000, 5_000));

        game.AssertRejected(
            BuildDitches.TraceOf(outside, 0, Standard, Slope, [], Game.FacesOf(Straight())), DitchReasons.OutsideMap);
    }

    // A malformed order must not break the queue: a vertex of this arc does not fit a position.
    [Fact]
    public void Build_AnArcBeyondEveryPosition_IsRejected()
    {
        var game = new Game();
        var stroke = new Stroke(
            [new(new(int.MaxValue, 0)), new(new(int.MaxValue, 2_000_000))], [new Primitive(900_000)]);

        game.AssertRejected(BuildDitches.TraceOf(stroke, 0, Standard, Slope, [], []), DitchReasons.OutsideMap);
    }

    [Fact]
    public void Build_OverAFaceThatHasACanal_IsRejected()
    {
        var game = new Game();
        var command = Game.Command(Straight());
        Assert.True(game.Send(command).Applied);

        game.AssertRejected(command, DitchReasons.FaceHasChannel);
    }

    [Fact]
    public void Build_AStrokeThatPassesAFaceTwice_IsRejected()
    {
        var game = new Game();
        var stroke = new Stroke(
            [
                new(new(1_000, 5_000)), new(new(7_000, 5_000)), new(new(7_000, 9_000)), new(new(3_000, 9_000)),
                new(new(3_000, 5_000)), new(new(9_000, 5_000)),
            ],
            new Primitive[5]);

        game.AssertRejected(BuildDitches.TraceOf(stroke, 0, Standard, Slope, [], []), DitchReasons.FaceHasChannel);
    }

    // CA-07
    [Theory]
    [InlineData(RoadSectionState.ConfirmedNotStarted)]
    [InlineData(RoadSectionState.Built)]
    public void Build_ThroughACellWithADirtRoad_IsRejected(RoadSectionState state)
    {
        var game = new Game();
        game.LayRoad(DirtRoad, state);

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceOccupied);
    }

    // What the order of a road dug beside its strip is still of the road once it has ended.
    [Fact]
    public void Build_OverTheBattersOfABuiltRoad_IsRejected()
    {
        var game = new Game();
        game.LayRoadWithABatter(Cell(2, 2));

        game.AssertRejected(
            Game.Command(Line(new(1_000, 5_000), new(5_000, 5_000))), DitchReasons.FaceOccupied);
    }

    // CA-07: the water passes under a footbridge.
    [Theory]
    [InlineData(RoadSectionState.ConfirmedNotStarted)]
    [InlineData(RoadSectionState.Built)]
    public void Build_UnderAFootbridge_IsAccepted(RoadSectionState state)
    {
        var game = new Game();
        game.LayRoad(Footbridge, state);

        Assert.True(game.Build(Straight()).Applied);
    }

    [Fact]
    public void Build_BesideADirtRoad_IsAccepted()
    {
        var game = new Game();
        game.LayRoad(DirtRoad, RoadSectionState.Built);

        Assert.True(game.Build(Line(new(1_000, 41_000), new(21_000, 41_000))).Applied);
    }

    // CA-05: the whole trace is refused.
    [Fact]
    public void Build_DeeperThanItsTypeAllows_IsRejected()
    {
        var game = new Game();

        game.AssertRejected(Game.Command(Straight()) with { Slope = new(1, 10) }, DitchReasons.TooDeep);
    }

    [Fact]
    public void Build_AStrokeThatStaysInItsCell_IsRejected()
    {
        var game = new Game();

        game.AssertRejected(
            BuildDitches.TraceOf(Line(new(5_100, 5_100), new(5_900, 5_900)), 0, Standard, Slope, [], []),
            DitchReasons.WithoutFaces);
    }

    [Fact]
    public void Build_WithANegativeSlope_IsRejected()
    {
        var game = new Game();

        game.AssertRejected(Game.Command(Straight()) with { Slope = new(-3, 1_000) }, DitchReasons.NegativeSlope);
    }

    [Fact]
    public void Build_WithAFixedBed_IsRejected()
    {
        var game = new Game();

        game.AssertRejected(
            Game.Command(Straight()) with { Pins = [new(1, new Elevation(90_000))] },
            DitchReasons.FixedBedsUnsupported);
    }

    // ADR-0020 D2: the height of a control point is a fixed bed too.
    [Fact]
    public void Build_WithAPointOfFixedHeight_IsRejected()
    {
        var game = new Game();
        var command = Game.Command(Straight());
        var points = command.Points.SetItem(1, command.Points[1] with { HeightTenthMm = 90_000 });

        game.AssertRejected(command with { Points = points }, DitchReasons.FixedBedsUnsupported);
    }

    // The order could never finish: a canal locks the columns it still has to change.
    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    public void Build_OverAnUnfinishedWorkOrder_IsRejected(int cellX)
    {
        var game = new Game();
        game.OrderWorksAt(Cell(cellX, 2));

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceUnderWorks);
    }

    [Fact]
    public void Build_UnderAFootbridgeWhoseWorksAreUnfinished_IsRejected()
    {
        var game = new Game();
        game.LayRoad(Footbridge, RoadSectionState.ConfirmedNotStarted);
        game.OrderWorksAt(Cell(4, 2));

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceUnderWorks);
    }

    [Fact]
    public void Build_OverACancelledWorkOrder_IsAccepted()
    {
        var game = new Game();
        var order = game.OrderWorksAt(Cell(4, 2));
        Assert.True(game.Orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.True(game.Build(Straight()).Applied);
    }

    // Rule 13: a wall is only crossed by a conduit, which there is none of yet.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Build_ThroughAWall_IsRejected(int thicknessCells)
    {
        var game = new Game();
        game.RaiseWall([.. Enumerable.Range(4, thicknessCells).Select(x => Cell(x, 2))]);

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceInWall);
    }

    [Fact]
    public void Build_BesideAWall_IsAccepted()
    {
        var game = new Game();
        game.RaiseWall([Cell(4, 3)]);

        Assert.True(game.Build(Straight()).Applied);
    }

    // CA-07
    [Fact]
    public void Build_ThroughACellWithABuilding_IsRejected()
    {
        var game = new Game(occupancyAt: cell => cell == Cell(4, 2) ? CellOccupancy.NoBuilding : CellOccupancy.None);

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceOccupied);
    }

    // Rule 3: the first cell of the trace, one halfway and the last.
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(10)]
    public void Build_ThroughACellWithAStockpile_IsRejected(int x)
    {
        var game = new Game();
        game.Stockpiled.Add(Cell(x, 2));

        game.AssertRejected(Game.Command(Straight()), DitchReasons.FaceInStockpile);
    }

    [Fact]
    public void Build_BesideAStockpile_IsAccepted()
    {
        var game = new Game();
        game.Stockpiled.UnionWith([Cell(4, 1), Cell(4, 3), Cell(11, 2)]);

        Assert.True(game.Build(Straight()).Applied);
    }

    // A face of under half a centimetre would have no length in the water.
    [Fact]
    public void Build_WithAFaceOfFourMillimetres_IsRejectedAndOneOfFiveIsAccepted()
    {
        var game = new Game();

        game.AssertRejected(Game.Command(Line(new(1_998, 5_000), new(2_002, 5_000))), DitchReasons.FaceTooShort);
        Assert.True(game.Build(Line(new(1_998, 5_000), new(2_003, 5_000))).Applied);
    }

    // The record of the GPU holds up to 511 cm of a face, and a stroke may wind within a cell.
    [Fact]
    public void Build_WindingInACellBeyondWhatAFaceHolds_IsRejected()
    {
        var game = new Game();
        var stroke = Polyline(new(200, 200), new(1_800, 200), new(200, 1_000), new(1_800, 1_000), new(3_000, 1_800));

        game.AssertRejected(Game.Command(stroke), DitchReasons.FaceTooLong);
    }

    [Fact]
    public void Build_WithAFaceOf5115Millimetres_IsRejectedAndOneOf5114IsAccepted()
    {
        var game = new Game();

        game.AssertRejected(Game.Command(WindingTo(2_101)), DitchReasons.FaceTooLong);
        Assert.True(game.Build(WindingTo(2_100)).Applied);
        var id = Assert.Single(game.Ditches.Ids.ToArray());
        Assert.Equal(5_114, Assert.Single(game.Ditches.FacesOf(id)).LengthMm);
    }

    [Fact]
    public void Build_ThatTheGridRefuses_IsRejectedAndRegistersNothing()
    {
        var game = new Game(refusesEdits: true);

        game.AssertRejected(Game.Command(Straight()), DitchReasons.RefusedByTheGround);
    }

    [Theory]
    [InlineData(5_000)]
    [InlineData(11_000)]
    public void Build_TwoInOneStep_GivesTheSameInAnyOrderOfArrival(int secondZ)
    {
        var second = Line(new(1_000, secondZ), new(13_000, secondZ));

        var first = HashAfterOneStep(("mod.first", Straight()), ("mod.second", second));
        var reversed = HashAfterOneStep(("mod.second", second), ("mod.first", Straight()));

        Assert.Equal(first.Hash, reversed.Hash);
        Assert.Equal(secondZ == 5_000 ? 1 : 2, first.Count);
        Assert.Equal(first.Count, reversed.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Codec_AnEarlierVersion_IsRefused(int version)
    {
        var types = new CommandTypeRegistry();
        BuildDitches.Register(types);
        var codecs = new CommandCodecs(types);
        BuildDitchCodecs.AddTo(codecs);
        var writer = new CanonicalWriter();
        writer.Write(BuildDitchCommand.Declaration.TextId);
        writer.Write(version);
        StrokeState.Write(writer, Straight());
        writer.Write(0);
        writer.Write(Slope.Numerator);
        writer.Write(Slope.Denominator);
        writer.WriteCount(0);
        writer.WriteCount(0);

        Assert.Equal(3, BuildDitchCommand.Declaration.Version);
        Assert.Throws<InvalidDataException>(() => codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    // Story 040: the ditch takes the section the player chose, not that of its type.
    [Fact]
    public void Build_WithAChosenWidthAndDepth_DigsThem()
    {
        var game = new Game();
        var profile = new DitchProfile(20, 3_500, false, false);

        Assert.True(game.Send(Game.Command(Straight(), profile) with { Slope = default }).Applied);

        Assert.Equal(profile, game.Ditches.DitchOf(Assert.Single(game.Ditches.Ids.ToArray())).Profile);
        Assert.All(Rows(game, Straight()), row => Assert.Equal((20, 3_500), (row.WidthCm, row.BedUnits)));
    }

    // CA-53
    [Theory]
    [InlineData(19, 5_000, DitchReasons.WidthOutOfRange)]
    [InlineData(101, 5_000, DitchReasons.WidthOutOfRange)]
    [InlineData(50, 1_900, DitchReasons.DepthOutOfRange)]
    [InlineData(50, 10_100, DitchReasons.DepthOutOfRange)]
    public void Build_WithASectionOutOfTheRangeOfItsType_IsRejected(int widthCm, int depthUnits, string reason)
    {
        var game = new Game();

        game.AssertRejected(Game.Command(Straight(), new(widthCm, depthUnits, false, false)), reason);
    }

    [Theory]
    [InlineData(20, 2_000)]
    [InlineData(100, 10_000)]
    public void Build_WithASectionAtTheEndOfTheRange_IsAccepted(int widthCm, int depthUnits)
    {
        var game = new Game();

        Assert.True(game.Send(Game.Command(Straight(), new(widthCm, depthUnits, false, false))).Applied);
    }

    // CA-53 and CA-56: on flat ground, a raised intake changes the first face alone and a lowered one sinks all.
    [Theory]
    [InlineData(500, Deep)]
    [InlineData(1_000, Deep)]
    [InlineData(8_000, 8_000)]
    [InlineData(15_000, 15_000)]
    public void Build_WithAnIntake_FixesTheBedOfTheFirstFace(int intake, int others)
    {
        var game = new Game();

        Assert.True(game.Send(WithIntake(Game.Command(Straight(), Flat()), intake)).Applied);

        var beds = Rows(game, Straight()).Select(row => row.BedUnits).ToArray();
        Assert.Equal(intake, beds[0]);
        Assert.All(beds.Skip(1), bed => Assert.Equal(others, bed));
        var id = Assert.Single(game.Ditches.Ids.ToArray());
        Assert.Equal(new PinnedBed(0, new Elevation(Ground - intake)), Assert.Single(game.Ditches.DitchOf(id).Pins));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(15_100)]
    public void Build_WithAnIntakeOutOfItsRange_IsRejected(int intake)
    {
        var game = new Game();

        game.AssertRejected(WithIntake(Game.Command(Straight(), Flat()), intake), DitchReasons.IntakeOutOfRange);
    }

    [Fact]
    public void Build_WithASecondFixedBed_IsRejected()
    {
        var game = new Game();
        var command = Game.Command(Straight()) with
        {
            Pins = [new(0, new Elevation(95_000)), new(1, new Elevation(95_000))],
        };

        game.AssertRejected(command, DitchReasons.FixedBedsUnsupported);
    }

    // Rule 3 and F1: in a mouth the depth is measured from the land, and the row says which cell is the hollow.
    [Theory]
    [InlineData(1_000, 21_000, 0, true)]
    [InlineData(1_000, 21_000, 10, false)]
    [InlineData(21_000, 1_000, 10, true)]
    [InlineData(21_000, 1_000, 0, false)]
    public void Build_WithAMouth_MarksItsFaceAndTakesUpTheLandCell(int fromX, int toX, int hollowX, bool atStart)
    {
        var game = new Game(heightAt: cell => cell == Cell(hollowX, 2) ? Hollow : Ground);
        var stroke = Line(new(fromX, 5_000), new(toX, 5_000));
        var profile = new DitchProfile(TypeWidthCm, Deep, atStart, !atStart);

        Assert.True(game.Send(Game.Command(stroke, profile) with { Slope = default }).Applied);

        var rows = Rows(game, stroke);
        var mouth = atStart ? 0 : rows.Length - 1;
        Assert.All(Enumerable.Range(0, rows.Length), at => Assert.Equal(at == mouth, rows[at].IsIntake));
        Assert.All(Enumerable.Range(0, rows.Length), at => Assert.Equal(at == mouth ? -Deep : Deep, rows[at].BedUnits));
        var land = Cell(hollowX == 0 ? 1 : 9, 2);
        Assert.True(game.Terrain.Occupancy(land).HasFlag(CellOccupancy.ChannelCell));
        Assert.False(game.Terrain.Occupancy(Cell(hollowX, 2)).HasFlag(CellOccupancy.ChannelCell));
    }

    // The intake of a mouth is measured from the land too.
    [Fact]
    public void Build_WithAnIntakeInAMouth_MeasuresItFromTheLand()
    {
        var game = new Game(heightAt: cell => cell == Cell(0, 2) ? Hollow : Ground);
        var command = Game.Command(Straight(), Flat() with { OpensAtStart = true });

        Assert.True(game.Send(WithIntake(command, 8_000)).Applied);

        Assert.Equal(-2_000, Rows(game, Straight())[0].BedUnits);
    }

    [Theory]
    [InlineData(Ground, true)]
    [InlineData(Ground, false)]
    [InlineData(Ground + 100, true)]
    [InlineData(Ground + 100, false)]
    public void Build_WithAMouthWithoutAHollow_IsRejected(int outer, bool atStart)
    {
        var outerCell = Cell(atStart ? 0 : 10, 2);
        var game = new Game(heightAt: cell => cell == outerCell ? outer : Ground);

        game.AssertRejected(
            Game.Command(Straight(), new(TypeWidthCm, Deep, atStart, !atStart)), DitchReasons.MouthWithoutHole);
    }

    // With one face and both mouths no cell is the land one.
    [Fact]
    public void Build_OfOneFaceWithBothMouths_IsRejected()
    {
        var game = new Game(heightAt: cell => cell == Cell(0, 2) ? Hollow : Ground);
        var stroke = Line(new(1_000, 5_000), new(3_000, 5_000));

        game.AssertRejected(
            Game.Command(stroke, new(TypeWidthCm, Deep, true, true)), DitchReasons.MouthWithoutHole);
        Assert.True(game.Send(Game.Command(stroke, new(TypeWidthCm, Deep, true, false))).Applied);
    }

    [Fact]
    public void SavedWithMouthsAndAnIntake_GivesBackTheDitchAndItsFaces()
    {
        var game = new Game(heightAt: cell => cell == Cell(0, 2) || cell == Cell(10, 2) ? Hollow : Ground);
        var profile = new DitchProfile(30, 4_000, true, true);
        Assert.True(game.Send(WithIntake(Game.Command(Straight(), profile) with { Slope = default }, 6_000)).Applied);
        var id = Assert.Single(game.Ditches.Ids.ToArray());

        var loaded = new Ditches(game.Types, game.Terrain);
        SavableStateRoundTrip.Load(
            loaded, SavableStateRoundTrip.Exported(game.Ditches), game.Ditches.StateVersion, new Catalogue(game.Types));

        var (saved, read) = (game.Ditches.DitchOf(id), loaded.DitchOf(id));
        Assert.Equal(profile, read.Profile);
        Assert.Equal(saved.Pins, read.Pins);
        Assert.Equal(game.Ditches.FacesOf(id), loaded.FacesOf(id));
    }

    // The number of a reason is kept in the order log: the new ones go after those there were.
    [Theory]
    [InlineData(DitchReasons.FaceInWall, 15)]
    [InlineData(DitchReasons.WidthOutOfRange, 16)]
    [InlineData(DitchReasons.DepthOutOfRange, 17)]
    [InlineData(DitchReasons.IntakeOutOfRange, 18)]
    [InlineData(DitchReasons.MouthWithoutHole, 19)]
    public void CodeOf_AReason_KeepsItsNumber(string reason, int number) =>
        Assert.Equal(new ReasonCode(number), DitchReasons.CodeOf(reason));

    // Story 052: the traces of a plan are one command.
    [Fact]
    public void Build_TwoTraces_BuildsBothAndGivesTheIdOfTheFirst()
    {
        var game = new Game();

        var outcome = game.Send(BuildDitches.CommandOf(Game.Command(Straight()), Game.Command(Further())));

        Assert.True(outcome.Applied);
        Assert.Equal(2, game.Ditches.Count);
        Assert.Equal(game.Ditches.Ids[0].Value, outcome.ResultValue);
        Assert.Equal(Game.ChainOf(Straight()).Faces, game.Ditches.FacesOf(game.Ditches.Ids[0]));
        Assert.Equal(Game.ChainOf(Further()).Faces, game.Ditches.FacesOf(game.Ditches.Ids[1]));
    }

    [Fact]
    public void Build_TwoTracesWithTheSecondOccupied_BuildsNoneAndNamesTheSecond()
    {
        var game = new Game(occupancyAt: cell => cell == Cell(4, 7) ? CellOccupancy.NoBuilding : CellOccupancy.None);
        var command = BuildDitches.CommandOf(Game.Command(Straight()), Game.Command(Further()));

        game.AssertRejected(command, DitchReasons.FaceOccupied, trace: 1);
    }

    [Fact]
    public void Build_TwoTracesThatShareAFace_IsRejected()
    {
        var game = new Game();
        var overlapping = Line(new(19_000, 5_000), new(25_000, 5_000));
        var command = BuildDitches.CommandOf(Game.Command(Straight()), Game.Command(overlapping));

        game.AssertRejected(command, DitchReasons.FaceHasChannel, trace: 1);
    }

    [Fact]
    public void Build_TwoTracesThatMeetAtAnEnd_IsAccepted()
    {
        var game = new Game();
        var turning = Line(new(21_000, 5_000), new(21_000, 15_000));

        Assert.True(game.Send(BuildDitches.CommandOf(Game.Command(Straight()), Game.Command(turning))).Applied);
    }

    [Fact]
    public void Emit_ASecondTraceThatIsNoStroke_Throws()
    {
        var command = BuildDitches.CommandOf(
            Game.Command(Straight()), Game.Command(Further()) with { Primitives = [] });

        AssertMalformed(command, "trace 1: ");
    }

    // The registry only sees the arrays of the command itself, and the queue would stop on one of these.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Emit_ATraceWithAnUnsetArray_ThrowsNamingTheTrace(int trace)
    {
        var whole = Game.Command(Straight());
        DitchTraceOrder[] unset =
        [
            whole with { Points = default }, whole with { Primitives = default }, whole with { Pins = default },
            whole with { Faces = default },
        ];

        Assert.All(unset, order => AssertMalformed(
            trace == 0 ? BuildDitches.CommandOf(order) : BuildDitches.CommandOf(Game.Command(Further()), order),
            $"trace {trace}: an array of it is unset"));
    }

    [Fact]
    public void Emit_ASecondTraceOfANegativeType_ThrowsNamingTheTrace() => AssertMalformed(
        BuildDitches.CommandOf(Game.Command(Straight()), Game.Command(Further()) with { TypeId = -1 }),
        "trace 1: its type is out of range");

    [Fact]
    public void Emit_AnOrderWithoutTraces_Throws()
    {
        var sink = new Game().Queue.SinkForMod("mod.first");

        Assert.Throws<ArgumentException>(() => sink.Emit(BuildDitches.CommandOf()));
        Assert.Throws<ArgumentException>(() => sink.Emit(default(BuildDitchCommand)));
    }

    // The first trace keeps the number of its reason; the others say which they are.
    [Theory]
    [InlineData(0, 7)]
    [InlineData(1, 1_007)]
    [InlineData(2, 2_007)]
    public void CodeOf_AReasonOfATrace_SaysWhichTrace(int trace, int number) =>
        Assert.Equal(new ReasonCode(number), DitchReasons.CodeOf(DitchReasons.FaceOccupied, trace));

    // The order log keeps the numbers: the last two, so that one put between the others is noticed.
    [Theory]
    [InlineData(DitchReasons.MouthWithoutHole, 19)]
    [InlineData(DitchReasons.FaceInStockpile, 20)]
    public void CodeOf_TheLastReasons_KeepTheirNumbers(string reason, int number) =>
        Assert.Equal(new ReasonCode(number), DitchReasons.CodeOf(reason));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void TryRead_TheCodeOfEveryReason_GivesBackTheReasonAndTheTrace(int trace)
    {
        string[] reasons =
        [
            .. typeof(DitchReasons).GetFields().Where(field => field.IsLiteral)
                .Select(field => (string)field.GetRawConstantValue()!),
        ];

        Assert.NotEmpty(reasons);
        Assert.All(reasons, reason =>
        {
            Assert.True(DitchReasons.TryRead(DitchReasons.CodeOf(reason, trace), out var read, out var readTrace));
            Assert.Equal((reason, trace), (read, readTrace));
        });
    }

    // None, the common reasons and the numbers between the last id of a trace and the first of the next.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(-999)]
    [InlineData(int.MinValue)]
    [InlineData(21)]
    [InlineData(1_000)]
    [InlineData(1_021)]
    [InlineData(int.MaxValue)]
    public void TryRead_ACodeOfNoReasonOfTheDitches_GivesNothing(int number)
    {
        Assert.False(DitchReasons.TryRead(new ReasonCode(number), out var reason, out var trace));
        Assert.Equal((null, 0), (reason, trace));
    }

    private static void AssertMalformed(BuildDitchCommand command, string flaw)
    {
        var sink = new Game().Queue.SinkForMod("mod.first");

        var error = Assert.Throws<ArgumentException>(() => sink.Emit(command));
        Assert.Contains(flaw, error.Message, StringComparison.Ordinal);
    }

    private static DitchProfile Flat() => new(TypeWidthCm, Deep, false, false);

    // With no slope, so that the bed only moves with the intake.
    private static DitchTraceOrder WithIntake(DitchTraceOrder command, int depthUnits) =>
        command with { Slope = default, Pins = [new(0, new Elevation(Ground - depthUnits))] };

    private static FaceChannelRow[] Rows(Game game, Stroke stroke) =>
    [
        .. Game.ChainOf(stroke).Faces.Select(face =>
        {
            Assert.True(game.Terrain.TryGetChannel(face.Face, out var row));
            return row;
        }),
    ];

    private static (byte[] Hash, int Count) HashAfterOneStep(params (string Mod, Stroke Stroke)[] sent)
    {
        var game = new Game();
        foreach (var (mod, stroke) in sent)
        {
            game.Queue.SinkForMod(mod).Emit(BuildDitches.CommandOf(Game.Command(stroke)));
        }

        game.Queue.ApplyPending(1);

        return (SavableStateRoundTrip.Hashed(game.Ditches), game.Ditches.Count);
    }

    private static Stroke Straight() => Line(new(1_000, 5_000), new(21_000, 5_000));

    private static Stroke Further() => Line(new(1_000, 15_000), new(21_000, 15_000));

    private static Stroke WindingTo(int endX) => Polyline(
        new(100, 100), new(1_557, 100), new(1_557, 200), new(100, 200), new(100, 300), new(endX, 300));

    private static Stroke Polyline(params Mm2[] points) =>
        new([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);

    private static Stroke Line(Mm2 start, Mm2 end) => new([new(start), new(end)], [default(Primitive)]);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private sealed class Game
    {
        private readonly RoadNetwork _network = new(4, 4, 64_000);
        private long _sent;

        public Game(
            Func<CellIndex, int>? heightAt = null, int minRadiusMm = 2_000, bool refusesEdits = false,
            Func<CellIndex, CellOccupancy>? occupancyAt = null)
        {
            var surface = Enumerable.Range(0, Shape.CellCount)
                .Select(cell => heightAt?.Invoke(new CellIndex(cell)) ?? Ground).ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["substrate.earth"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Shape.CellCount],
                BottomSubstrate = new byte[Shape.CellCount],
                BottomTop = Enumerable.Repeat(50_000, Shape.CellCount).ToArray(),
                Occupancy = Enumerable.Range(0, Shape.CellCount)
                    .Select(cell => (byte)(occupancyAt?.Invoke(new CellIndex(cell)) ?? CellOccupancy.None)).ToArray(),
            });
            Types = new(minRadiusMm);
            Ditches = new(Types, Terrain);
            var footprints = new RoadFootprints(
                _network, new RoadWorkOrders(null!, Orders, null!), Terrain, RoadRulesOfData.Rules);
            Faces = new(Terrain, footprints, _network, new Decks(_network), Orders, Stockpiled.Contains);
            var types = new CommandTypeRegistry();
            BuildDitches.Register(types);
            Queue = new CommandQueue(types, new EmitterTable([], ["mod.first", "mod.second"]));
            ITerrainEditor editor = refusesEdits ? new RefusingEditor() : new TerrainEditor(Terrain);
            Queue.RegisterHandler(new BuildDitchHandler(Ditches, Types, Terrain, editor, Faces));
        }

        public TerrainGrid Terrain { get; }

        public TypeTable Types { get; }

        public Ditches Ditches { get; }

        public DitchFaceUse Faces { get; }

        public CommandQueue Queue { get; }

        public WorkOrders Orders { get; } = new();

        public HashSet<CellIndex> Stockpiled { get; } = [];

        // On a bare grid of the same size, whatever the game already holds.
        public static ChannelChain ChainOf(Stroke stroke) =>
            ChannelResolve.ResolveChannel(stroke, Side, Side, new Bare());

        public static ImmutableArray<FaceIndex> FacesOf(Stroke stroke) =>
            [.. ChainOf(stroke).Faces.Select(face => face.Face)];

        public static DitchTraceOrder Command(Stroke stroke, DitchProfile profile) =>
            Command(stroke) with { Profile = profile };

        // What the tool sends for a stroke it has resolved, with the section of the type and no mouths.
        public static DitchTraceOrder Command(Stroke stroke) =>
            BuildDitches.TraceOf(stroke, 0, Standard, Slope, [], FacesOf(stroke));

        public CommandOutcome Build(Stroke stroke) => Send(Command(stroke));

        public CommandOutcome Send(DitchTraceOrder trace) => Send(BuildDitches.CommandOf(trace));

        public CommandOutcome Send(BuildDitchCommand command)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            Queue.Enqueue(ticket, command);
            Queue.ApplyPending(_sent);

            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public void AssertRejected(DitchTraceOrder trace, string reason) =>
            AssertRejected(BuildDitches.CommandOf(trace), reason);

        public void AssertRejected(BuildDitchCommand command, string reason, int trace = 0)
        {
            var hash = SavableStateRoundTrip.Hashed(Ditches);
            var channels = Channels();

            var outcome = Send(command);

            Assert.False(outcome.Applied);
            Assert.Equal(DitchReasons.CodeOf(reason, trace), outcome.Reason);
            Assert.NotEqual(ReasonCode.None, outcome.Reason);
            Assert.Equal(hash, SavableStateRoundTrip.Hashed(Ditches));
            Assert.Equal(channels, Channels());
        }

        // A road from north to south across the straight ditch, at x = 9 m.
        public RoadSectionId LayRoad(int typeId, RoadSectionState state)
        {
            var (start, end) = (new Mm2(9_000, 1_000), new Mm2(9_000, 21_000));
            var id = _network.AddSection(new(
                _network.AddRoad(), _network.AddNode(start, Ground), _network.AddNode(end, Ground), typeId,
                RoadWidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, Line(start, end)));
            if (state == RoadSectionState.Built)
            {
                _network.Transition(id, RoadSectionState.UnderConstruction);
                _network.Transition(id, RoadSectionState.Built);
            }

            return id;
        }

        // A built road whose finished order also dug a cell beside its strip.
        public void LayRoadWithABatter(CellIndex batter)
        {
            var id = LayRoad(DirtRoad, RoadSectionState.Built);
            var order = OrderWorksAt(batter, new RoadGroupId(_network.Section(id).Road.Value));
            _network.RememberWorkOrder(id, order);
            Assert.True(Orders.TryMove(order, WorkOrderState.Started));
            var segment = Orders.Segments.Of(order)[0];
            Assert.True(Orders.TryMove(segment, SegmentState.InProgress));
            Assert.True(Orders.TryMove(segment, SegmentState.Finished));
            Assert.True(Orders.TryMove(order, WorkOrderState.Finished));
        }

        // An order that digs one cell and has not started.
        public WorkOrderId OrderWorksAt(CellIndex cell, RoadGroupId group = default) => Orders.Create(
            [new(SegmentTask.Cut, new Duration(1_000), [new(cell, new Elevation(Ground - 1_000))])], [cell],
            group: group);

        public void RaiseWall(CellIndex[] cells) => new TerrainEditor(Terrain).Apply(
            TerrainEdit.ObstacleRise(cells.Select(cell => new CellThickness(cell, 20_000)).ToArray()));

        // Every canal of the map, whichever chunk holds it.
        private FaceChannelRow[] Channels() =>
        [
            .. Enumerable.Range(0, Shape.FaceCount)
                .Select(face => Terrain.TryGetChannel(new FaceIndex(face), out var row) ? row : (FaceChannelRow?)null)
                .OfType<FaceChannelRow>(),
        ];
    }

    private sealed class Decks(RoadNetwork network) : IRoadDecks
    {
        public bool IsFootbridge(RoadSectionId id) => network.Section(id).TypeId == Footbridge;
    }

    private sealed class Catalogue(TypeTable types) : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            [.. savedTextIds.Select(types.IdOf)];
    }

    private sealed class Bare : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }

    private sealed class RefusingEditor : ITerrainEditor
    {
        public bool CanApply(in TerrainEdit edit, out ReasonCode reason)
        {
            reason = TerrainEditReasons.InvalidChannel;
            return false;
        }

        public ImmutableArray<MaterialVolume> Apply(in TerrainEdit edit) => throw new InvalidOperationException();
    }

    private sealed class TypeTable(int minRadiusMm) : IContentTable<DitchType>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public DitchType Get(int id) => new()
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            MinIntakeDepthUnits = 500,
            WidthCm = TypeWidthCm,
            DepthUnits = TypeDepthUnits,
            MaxDepthUnits = 15_000,
            DefaultSlope = Slope,
            MinCurveRadiusMm = minRadiusMm,
        };

        public string TextIdOf(int id) => "earth";

        public string OriginOf(int id) => "base";
    }
}
