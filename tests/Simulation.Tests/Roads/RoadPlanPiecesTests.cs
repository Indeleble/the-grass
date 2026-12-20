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
