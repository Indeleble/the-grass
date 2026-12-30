using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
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
        var command = BuildDitches.CommandOf(
            stroke, 1, new Ratio(-3, 1_000), [new(2, new Elevation(90_000))], [new(4), new(9)]);
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (BuildDitchCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(stroke.Points.ToArray(), read.Points);
        Assert.Equal(stroke.Primitives.ToArray(), read.Primitives);
        Assert.Equal(command.TypeId, read.TypeId);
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

        Assert.Throws<ArgumentException>(() => game.Queue.SinkForMod("mod.first").Emit(command));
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
            BuildDitches.CommandOf(outside, 0, Slope, [], Game.FacesOf(Straight())), DitchReasons.OutsideMap);
    }

    // A malformed order must not break the queue: a vertex of this arc does not fit a position.
    [Fact]
    public void Build_AnArcBeyondEveryPosition_IsRejected()
    {
        var game = new Game();
        var stroke = new Stroke(
            [new(new(int.MaxValue, 0)), new(new(int.MaxValue, 2_000_000))], [new Primitive(900_000)]);

        game.AssertRejected(BuildDitches.CommandOf(stroke, 0, Slope, [], []), DitchReasons.OutsideMap);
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

        game.AssertRejected(BuildDitches.CommandOf(stroke, 0, Slope, [], []), DitchReasons.FaceHasChannel);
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
            BuildDitches.CommandOf(Line(new(5_100, 5_100), new(5_900, 5_900)), 0, Slope, [], []),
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

    private static (byte[] Hash, int Count) HashAfterOneStep(params (string Mod, Stroke Stroke)[] sent)
    {
        var game = new Game();
        foreach (var (mod, stroke) in sent)
        {
            game.Queue.SinkForMod(mod).Emit(Game.Command(stroke));
        }

        game.Queue.ApplyPending(1);

        return (SavableStateRoundTrip.Hashed(game.Ditches), game.Ditches.Count);
    }

    private static Stroke Straight() => Line(new(1_000, 5_000), new(21_000, 5_000));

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
            var footprints = new RoadFootprints(_network, new NoOrders(), Terrain, RoadRulesOfData.Rules);
            Faces = new(Terrain, footprints, _network, new Decks(_network), Orders);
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

        // On a bare grid of the same size, whatever the game already holds.
        public static ChannelChain ChainOf(Stroke stroke) => GridResolve.ResolveChannel(stroke, Side, Side, new Bare());

        public static ImmutableArray<FaceIndex> FacesOf(Stroke stroke) => [.. ChainOf(stroke).Faces.Select(face => face.Face)];

        // What the tool sends for a stroke it has resolved.
        public static BuildDitchCommand Command(Stroke stroke) =>
            BuildDitches.CommandOf(stroke, 0, Slope, [], FacesOf(stroke));

        public CommandOutcome Build(Stroke stroke) => Send(Command(stroke));

        public CommandOutcome Send(BuildDitchCommand command)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            Queue.Enqueue(ticket, command);
            Queue.ApplyPending(_sent);

            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public void AssertRejected(BuildDitchCommand command, string reason)
        {
            var hash = SavableStateRoundTrip.Hashed(Ditches);
            var channels = Channels();

            var outcome = Send(command);

            Assert.False(outcome.Applied);
            Assert.Equal(DitchReasons.CodeOf(reason), outcome.Reason);
            Assert.NotEqual(ReasonCode.None, outcome.Reason);
            Assert.Equal(hash, SavableStateRoundTrip.Hashed(Ditches));
            Assert.Equal(channels, Channels());
        }

        // A road from north to south across the straight ditch, at x = 9 m.
        public void LayRoad(int typeId, RoadSectionState state)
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
        }

        // An order that digs one cell and has not started.
        public WorkOrderId OrderWorksAt(CellIndex cell) => Orders.Create(
            [new(SegmentTask.Cut, new Duration(1_000), [new(cell, new Elevation(Ground - 1_000))])], [cell]);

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

    // Flat roads ask for no order.
    private sealed class NoOrders : IRoadWorkOrderReader
    {
        public bool TryGetState(WorkOrderId order, out WorkOrderState state) => throw new NotSupportedException();

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new NotSupportedException();

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            throw new NotSupportedException();

        public IRoadEarthworksReader InPlaceOf(ImmutableArray<WorkOrderId> replaced) => throw new NotSupportedException();
    }

    private sealed class Decks(RoadNetwork network) : IRoadDecks
    {
        public bool IsFootbridge(RoadSectionId id) => network.Section(id).TypeId == Footbridge;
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
            MaxDepthUnits = 12_000,
            DefaultSlope = Slope,
            MinCurveRadiusMm = minRadiusMm,
        };

        public string TextIdOf(int id) => "earth";

        public string OriginOf(int id) => "base";
    }
}
