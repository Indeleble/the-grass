using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPieceChecks;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 038: the pieces of a roads plan (strips, bends and junctions) as one partition
// (ADR-0016 D4; pruebas.md I7 to I10). The shape of the junctions is that of data/logistics/roads/junctions.jsonc.
public sealed class RoadPlanPiecesTests
{
    private const int Path = 1_500;
    private const int Wide = 4_000;

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    // CA-H038-1: the partition, its kinds, its plan parts and the edges of its border.
    [Fact]
    public void Tee_GivesOnePlatformAndAStripPerSection_WithItsBorder()
    {
        var plan = Plan(Road(Wide, M(80, 100), M(100, 100)), Road(Wide, M(100, 100), M(120, 100)), Road(Wide, M(100, 100), M(100, 120)));

        var pieces = Of(plan);

        Assert.Equal(
            [(RoadPieceKind.Strip, 0), (RoadPieceKind.Strip, 1), (RoadPieceKind.Strip, 2), (RoadPieceKind.Junction, 0)],
            pieces.Pieces.Select(piece => (piece.Kind, piece.Section)).OrderBy(pair => pair).ToArray());
        Assert.All(pieces.Pieces, piece => Assert.False(piece.ChangesExisting));
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-5 (TD-245): a section with a junction at both ends has a single strip.
    [Fact]
    public void SectionBetweenTwoJunctions_HasOneStrip()
    {
        var plan = Plan(
            Road(Wide, M(60, 100), M(140, 100)),
            Road(Wide, M(80, 80), M(80, 120)),
            Road(Wide, M(120, 80), M(120, 120)));

        var pieces = Of(plan);

        // Nodes at x = 80 and x = 120 on the first section split it in three parts.
        Assert.Equal(3, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip && piece.Section == 0));
        Assert.Equal(2, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Junction));
        Assert.Single(Containing(pieces, M(100, 100)));
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-8 (decision D-1): a free end is cut square at its node.
    [Theory]
    [InlineData(Path)]
    [InlineData(Wide)]
    public void FreeEnd_IsCutSquareAtItsNode(int widthMm)
    {
        var plan = Plan(Road(widthMm, M(80, 100), M(100, 100)), Road(widthMm, M(100, 100), M(120, 100)), Road(widthMm, M(100, 100), M(100, 120)));

        var pieces = Of(plan);

        var strip = pieces.Pieces.Single(piece => piece.Kind == RoadPieceKind.Strip && piece.Section == 0);
        var positions = PositionsOf(pieces, strip);
        Assert.Contains(new Mm2(80_000, 100_000 - (widthMm / 2)), positions);
        Assert.Contains(new Mm2(80_000, 100_000 + (widthMm / 2)), positions);
        Assert.DoesNotContain(positions, point => point.X < 80_000);
    }

    // CA-H038-3: a bend of a stroke is a node of two branches, and no contour crosses itself (the inner edge
    // of caminomal2.png folded back).
    [Theory]
    [InlineData(Path, 30)]
    [InlineData(Path, 45)]
    [InlineData(Path, 90)]
    [InlineData(Path, 135)]
    [InlineData(Wide, 30)]
    [InlineData(Wide, 45)]
    [InlineData(Wide, 90)]
    [InlineData(Wide, 135)]
    public void BendOfAStroke_IsABendPieceBetweenTwoStrips(int widthMm, int turnDeg)
    {
        var turn = turnDeg * Math.PI / 180;
        var plan = Plan(Road(widthMm, M(80, 100), M(100, 100), M(100 + (20 * Math.Cos(turn)), 100 + (20 * Math.Sin(turn)))));

        var pieces = Of(plan);

        Assert.Equal(
            [RoadPieceKind.Strip, RoadPieceKind.Strip, RoadPieceKind.Bend],
            pieces.Pieces.Select(piece => piece.Kind).ToArray());
        Assert.All(pieces.Pieces, piece => Assert.Equal(0, piece.Section));
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-2 (I9): the zigzag of caminomal2.png with a path across its first section.
    [Fact]
    public void ZigzagOfCaminomal2_IsAPartition()
    {
        var plan = Caminomal2();

        var pieces = Of(plan);

        Assert.Equal(4, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
        var crossing = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Contains(crossing, Containing(pieces, M(100, 100)));
        Assert.Equal(8, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-4 (I9), cases of prototypes/geometria-uniones: one platform for each junction.
    [Theory]
    [InlineData("x_obl")]
    [InlineData("t90")]
    [InlineData("t30")]
    [InlineData("y3")]
    [InlineData("star5")]
    [InlineData("lateral")]
    [InlineData("anchos")]
    public void PrototypeCase_HasOnePlatform(string name)
    {
        var plan = PrototypeCase(name);

        var pieces = Of(plan);

        var platform = Assert.Single(pieces.Pieces, piece => piece.Kind is RoadPieceKind.Junction or RoadPieceKind.Bend);
        Assert.Equal(RoadPieceKind.Junction, platform.Kind);
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-4 (I9), anillo: four nodes round a hole that no piece covers.
    [Fact]
    public void Ring_LeavesItsHoleUncovered()
    {
        Mm2[] corners = [M(80, 80), M(120, 80), M(120, 120), M(80, 120)];
        var plan = Plan([.. corners.Select((corner, i) => Road(Wide, corner, corners[(i + 1) % corners.Length]))]);

        var pieces = Of(plan);

        Assert.Equal(4, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
        Assert.Empty(Containing(pieces, M(100, 100)));
        AssertPartition(pieces, Drawn(plan));
    }

    // CA-H038-4 (ADR-0017 D9): the parts of a road of the network the plan splits, and its junction, change it.
    [Fact]
    public void CrossingOfARoadOfTheNetwork_MarksItsPartsAsChangingIt()
    {
        var network = new PieceTestNetwork();
        network.Add(Wide, M(60, 100), M(140, 100));
        var plan = Plan(Road(Wide, M(100, 80), M(100, 120)));

        var pieces = Of(plan, network);

        var existing = pieces.Pieces.Where(piece => piece.Section < 0).ToList();
        Assert.Equal([RoadPieceKind.Strip, RoadPieceKind.Strip], existing.Select(piece => piece.Kind));
        Assert.All(existing, piece => Assert.True(piece.ChangesExisting));
        Assert.True(Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction).ChangesExisting);
        Assert.All(pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip && piece.Section == 0), piece => Assert.False(piece.ChangesExisting));
        AssertPartition(pieces, [.. Drawn(plan), new([M(60, 100), M(140, 100)], Wide)]);
    }

    // A zigzag 4 m wide by (80; 100) to (164.64; 97.32), whose sections run at 0°, 30°, -30°, 60° and -90°, and a
    // path 1.5 m wide across the middle of its first one at 60° (CA-H038-2).
    internal static RoadPlan Caminomal2() => Plan(
        Road(Wide, M(80, 100), M(120, 100), M(137.32, 110), M(154.64, 100), M(164.64, 117.32), M(164.64, 97.32)),
        Road(Path, M(95, 91.34), M(105, 108.66)));

    internal static RoadPlan PrototypeCase(string name) => name switch
    {
        "x_obl" => Plan(Road(Wide, M(80, 100), M(120, 100)), Road(Wide, M(90, 82.68), M(110, 117.32))),
        "t90" => Plan(Road(Wide, M(80, 100), M(120, 100)), Road(Wide, M(100, 100), M(100, 120))),
        "t30" => Plan(Road(Wide, M(80, 100), M(120, 100)), Road(Wide, M(100, 100), M(117.32, 110))),
        "y3" => Spokes(Wide, 90, 210, 330),
        "star5" => Plan(
            Spoke(2_000, 0), Spoke(Wide, 72), Spoke(3_000, 144), Spoke(Wide, 216), Spoke(2_000, 288)),

        // Two junctions 8 m apart, closer than junction_min_distance (10 m for 4 m), fuse into one (U2).
        "lateral" => Plan(Road(Wide, M(70, 100), M(130, 100)), Road(Wide, M(96, 100), M(96, 80)), Road(Wide, M(104, 100), M(104, 120))),
        "anchos" => Plan(Road(Wide, M(80, 100), M(120, 100)), Road(Path, M(100, 100), M(100, 120))),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static RoadPlan Spokes(int widthMm, params int[] bearings) =>
        Plan([.. bearings.Select(bearing => Spoke(widthMm, bearing))]);

    // From (100; 100) outwards, 20 m at a bearing in degrees from east towards south.
    private static RoadPlanSection Spoke(int widthMm, int bearing)
    {
        var radians = bearing * Math.PI / 180;

        return Road(widthMm, M(100, 100), M(100 + (20 * Math.Cos(radians)), 100 + (20 * Math.Sin(radians))));
    }

    internal static RoadPieces Of(RoadPlan plan, IRoadNetworkReader? network = null) =>
        RoadPlanPieces.Of(plan, network ?? new PieceTestNetwork(), Rules);

    internal static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    // A polyline of straight lines through the points.
    internal static RoadPlanSection Road(int widthMm, params Mm2[] points) =>
        new(new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]), widthMm);

    // A point in metres.
    internal static Mm2 M(double x, double z) => new((int)Math.Round(x * 1_000), (int)Math.Round(z * 1_000));

    internal static DrawnRoad[] Drawn(RoadPlan plan) =>
        [.. plan.Sections.Select(section => new DrawnRoad(
            [.. section.Stroke.Points.ToArray().Select(point => point.Position)], section.WidthMm))];
}

/// <summary>A real network whose sections share the nodes at one place, read as the state is.</summary>
internal sealed class PieceTestNetwork : IRoadNetworkReader
{
    private const int Chunks = 4;
    private const int ChunkSideMm = 1_024_000;

    private readonly RoadNetwork _network = new(Chunks, Chunks, ChunkSideMm);
    private readonly Dictionary<Mm2, RoadNodeId> _nodes = [];
    private readonly RoadId _road;

    public PieceTestNetwork() => _road = _network.AddRoad();

    /// <summary>A built section through the points, straight between each two.</summary>
    public RoadSectionId Add(int widthMm, params Mm2[] points)
    {
        var stroke = new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);
        var id = _network.AddSection(new(
            _road, NodeAt(points[0]), NodeAt(points[^1]), 0, widthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            stroke));

        // A plan may only cut a road whose works are over (D78).
        _network.Transition(id, RoadSectionState.UnderConstruction);
        _network.Transition(id, RoadSectionState.Built);

        return id;
    }

    public IReadOnlyList<RoadSectionId> All => _network.SectionIds;

    public RoadNode Node(RoadNodeId id) => _network.Node(id);

    public RoadSection Section(RoadSectionId id) => _network.Section(id);

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => RoadPlanTopology.SampleAxis(_network.Section(id).Stroke);

    // All of them, which the contract allows; the order is the only promise kept.
    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => _network.SectionIds;

    private RoadNodeId NodeAt(Mm2 position)
    {
        if (!_nodes.TryGetValue(position, out var id))
        {
            id = _network.AddNode(position, 0);
            _nodes[position] = id;
        }

        return id;
    }
}
