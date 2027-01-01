using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using Xunit.Sdk;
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
        Assert.Equal(1, BorderLoops(pieces));
    }

    // I9 (previa r434 m2): the check of the partition rejects a piece that strays far from the roads, even when it
    // crosses no other one.
    [Fact]
    public void PartitionCheck_RejectsAPieceFarFromTheRoads()
    {
        var plan = PrototypeCase("t90");
        var pieces = Of(plan);

        var corner = pieces.Vertices.IndexOf(M(80, 98));
        var astray = pieces with { Vertices = pieces.Vertices.SetItem(corner, M(60, 80)) };

        var failure = Assert.ThrowsAny<XunitException>(() => AssertPartition(astray, Drawn(plan)));
        Assert.Contains("far from every road", failure.Message, StringComparison.Ordinal);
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

    // Previa r434 n1: a stroke that turns back exactly onto its previous point, C→A→B→A→D, turns at B, whatever
    // the runtime: its two neighbours there are the same point.
    [Fact]
    public void StrokeTurningBackOntoItsPreviousPoint_BendsWhereItTurns()
    {
        var pieces = Of(TurningBack());

        Assert.Equal(3, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
    }

    // CA-H038-12 with previa r434 n1: built, the stroke that turns back gives the pieces of its plan.
    [Fact]
    public void NetworkOfAStrokeTurningBack_GivesThePiecesOfThePlan()
    {
        var network = new PieceTestNetwork();
        network.Add(Wide, [.. TurningBack().Sections[0].Stroke.Points.ToArray().Select(point => point.Position)]);

        var built = RoadPlanPieces.OfNetwork(network, network.All, Rules);

        Assert.Equal(Hash(Of(TurningBack())), Hash(built));
    }

    private static RoadPlan TurningBack() =>
        Plan(Road(Wide, M(80, 100), M(100, 100), M(110, 100), M(100, 100), M(100, 120)));

    // Previa r434 n2: a stroke that turns back along its own line to another point, C→A→B→E with E between A and
    // B, turns at B: its way reverses there.
    [Fact]
    public void StrokeTurningBackAlongItsLineToAnotherPoint_BendsWhereItTurns()
    {
        var pieces = Of(TurningBackShort());

        Assert.Equal(3, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
    }

    // CA-H038-12 with previa r434 n2: built, the stroke that turns back short gives the pieces of its plan.
    [Fact]
    public void NetworkOfAStrokeTurningBackShort_GivesThePiecesOfThePlan()
    {
        var network = new PieceTestNetwork();
        network.Add(Wide, [.. TurningBackShort().Sections[0].Stroke.Points.ToArray().Select(point => point.Position)]);

        var built = RoadPlanPieces.OfNetwork(network, network.All, Rules);

        Assert.Equal(Hash(Of(TurningBackShort())), Hash(built));
    }

    private static RoadPlan TurningBackShort() =>
        Plan(Road(Wide, M(80, 100), M(100, 100), M(110, 100), M(105, 100), M(105, 120)));

    // Previa r434 n2, the class of defect: strokes of 3 to 6 points on a small grid, with lines that go on ahead,
    // turn back exactly or short or long, and points a few millimetres apart, never throw, and the network they
    // leave gives the pieces of their plan (I7).
    [Fact]
    public void StrokesWithNeighboursInLineOrTurningBack_NeverThrowAndBuildAsPlanned()
    {
        var random = new Random(434);
        var crossingThemselves = 0;
        for (var trial = 0; trial < 400; trial++)
        {
            var points = GridStroke(random);
            var label = string.Join(" → ", points);
            var plan = Plan(Road(Wide, points));
            var network = new PieceTestNetwork();
            if (RoadPlanTopology.Resolve(plan, network, Rules).Single().Stops.Length > 2)
            {
                // A stroke that crosses itself has a node there (066): it is no section with two nodes.
                AssertDrawsAndEvaluates(plan, label);
                crossingThemselves++;
                continue;
            }

            network.Add(Wide, points);

            AssertContoursSimple(Of(plan));
            var planned = Hash(Of(plan));
            var built = Hash(RoadPlanPieces.OfNetwork(network, network.All, Rules));

            Assert.True(planned == built, $"Plan and network differ for {label}");
        }

        Assert.InRange(crossingThemselves, MinCrossingThemselves, MaxCrossingThemselves);
    }

    // Previa r506 M1: of the 400 strokes of the grid about 120 cross themselves (123 with seed 434, 121 with 39,
    // straight or rounded), so the code of 066 and 067 is tried, and 240 or more are still built and compared
    // with the network.
    internal const int MinCrossingThemselves = 60;
    internal const int MaxCrossingThemselves = 160;

    // Points of a 5 × 5 grid of 10 m, one in four nudged by up to 3 mm, none equal to the one before and the
    // ends apart, so the stroke is a section with two nodes.
    private static Mm2[] GridStroke(Random random)
    {
        var points = new List<Mm2>();
        var count = random.Next(3, 7);
        while (points.Count < count)
        {
            var point = M(80 + (10 * random.Next(5)), 80 + (10 * random.Next(5)));
            if (random.Next(4) == 0)
            {
                point = new(point.X + random.Next(-3, 4), point.Z + random.Next(-3, 4));
            }

            if ((points.Count == 0 || points[^1] != point) && (points.Count < count - 1 || points[0] != point))
            {
                points.Add(point);
            }
        }

        return [.. points];
    }

    // CA-H068-1: two tight bends whose cuts do not fit in the strip between them, as drawn (mm), and one such bend
    // beside a junction, whichever way the road is walked.
    [Theory]
    [InlineData("100000,100000 120000,100000 106000,110000 126000,110000", null)]
    [InlineData("126000,110000 106000,110000 120000,100000 100000,100000", null)]
    [InlineData("100000,100000 100000,106000 90000,101000", "80000,100000 120000,100000")]
    [InlineData("90000,101000 100000,106000 100000,100000", "80000,100000 120000,100000")]
    public void TightBendsWhoseCutsDoNotFit_GiveSimpleAnticlockwiseContours(string road, string? across)
    {
        var sections = new List<RoadPlanSection> { Road(Wide, PointsMm(road)) };
        if (across is not null)
        {
            sections.Add(Road(Wide, PointsMm(across)));
        }

        var pieces = Of(Plan([.. sections]));

        AssertContoursSimple(pieces);
    }

    // Story 068, the class of defect, strokes of the generators over other seeds: two ends on one node, a chord of a
    // few millimetres, a vertex beside a cut.
    [Theory]
    [InlineData("100000,80000 90002,120003 120000,90000 110000,100000 100000,90000 120000,90000")]
    [InlineData("80000,80000 100000,110000 120003,89999 120000,90000 120000,110000 120003,99999")]
    [InlineData("109998,89998 100003,120003 90000,90002 90000,90000 100000,80000")]
    [InlineData("120000,110000 90000,80000 79998,99997 80000,100000 120002,110000 120000,80000")]
    public void DegenerateStrokes_GiveSimpleAnticlockwiseContours(string road)
    {
        Mm2[] points = PointsMm(road);

        var pieces = Of(Plan(Road(Wide, points)));
        var reversed = Of(Plan(Road(Wide, [.. Enumerable.Reverse(points)])));

        AssertContoursSimple(pieces);
        AssertContoursSimple(reversed);
        Assert.Equal(Hash(pieces), Hash(reversed));
    }

    // CA-H068-1: the bends that do not fit are not drawn, whichever of the two the road reaches first.
    [Fact]
    public void TightBendsWhoseCutsDoNotFit_AreCutSquareBetweenThem()
    {
        Mm2[] points = PointsMm("100000,100000 120000,100000 106000,110000 126000,110000");

        var pieces = Of(Plan(Road(Wide, points)));
        var reversed = Of(Plan(Road(Wide, [.. Enumerable.Reverse(points)])));

        Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
        Assert.Equal(3, pieces.Pieces.Length);
        Assert.Equal(Hash(pieces), Hash(reversed));
    }

    // Previa r797 (1): two cuts that just fill a part fit in it (CA-H068-1): both bends are drawn, against each
    // other, with no strip between them.
    [Theory]
    [InlineData(Wide, 8_000)]
    [InlineData(Path, 5_500)]
    public void TightBendsWhoseCutsJustFit_AreBothDrawnWithNoStripBetween(int widthMm, int sideMm)
    {
        Mm2[] points = [new(100_000, 100_000), new(120_000, 100_000), new(120_000, 100_000 + sideMm), new(100_000, 100_000 + sideMm)];

        var pieces = Of(Plan(Road(widthMm, points)));

        Assert.Equal(2, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
        Assert.Equal(2, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        AssertContoursSimple(pieces);
        Assert.Equal(Hash(pieces), Hash(Of(Plan(Road(widthMm, [.. Enumerable.Reverse(points)])))));
    }

    // Previa r797, 2nd round (1): a millimetre more than what the two cuts take is a strip, thin but simple: it is
    // drawn, so that no gap is left across the road.
    [Theory]
    [InlineData(Wide, 8_001)]
    [InlineData(Path, 5_501)]
    public void TightBendsWithAMillimetreToSpare_KeepTheThinStripBetween(int widthMm, int sideMm)
    {
        Mm2[] points = [new(100_000, 100_000), new(120_000, 100_000), new(120_000, 100_000 + sideMm), new(100_000, 100_000 + sideMm)];

        var pieces = Of(Plan(Road(widthMm, points)));

        Assert.Equal(2, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
        Assert.Equal(3, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        AssertContoursSimple(pieces);
        Assert.Equal(Hash(pieces), Hash(Of(Plan(Road(widthMm, [.. Enumerable.Reverse(points)])))));
    }

    // Previa r797 (3): a part that is not simple for what lies between its cuts, an arc tighter than half the width,
    // keeps the bends at its ends.
    [Fact]
    public void ArcTighterThanHalfTheWidthBetweenTwoBends_KeepsBothBends()
    {
        var plan = Plan(new RoadPlanSection(
            new Stroke(
                [
                    new(M(40, 90)), new(M(50, 100)), new(M(100, 100)), new(M(101, 101)), new(M(101, 151)),
                    new(M(111, 161)),
                ],
                [default, default, new Primitive(TightArcSagittaMm), default, default]),
            Wide));

        var pieces = Of(plan);

        Assert.Equal(2, pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Bend));
        AssertContoursSimple(pieces);
    }

    // A quarter circle of 1 m of radius, from east to south.
    private const int TightArcSagittaMm = 293;

    // Previa r797 (4): a road that passes beside itself gives the same pieces walked either way.
    [Theory]
    [InlineData(500, "140000,120000 100000,120000 110000,130000 100000,110000", 2137)]
    [InlineData(4_000, "120000,120000 120000,110000 130000,130000 110000,110000", -2962)]
    [InlineData(8_000, "106000,104000 104000,104000 106000,108000 106000,102000", 1588)]
    public void RoadPassingBesideItself_GivesTheSamePiecesEitherWay(int widthMm, string road, int lastSagittaMm) =>
        AssertSameEitherWay(widthMm, PointsMm(road), [0, 0, lastSagittaMm]);

    // Previa r797 (4): so does a ring with no bend, cut in two, with an even number of vertices: three arcs of one
    // circle of 10 m of radius, of 70°, 120° and 170°, closed by a chord of 3 mm.
    [Fact]
    public void RingWithNoBend_GivesTheSamePiecesEitherWay() =>
        AssertSameEitherWay(
            Path,
            [M(120, 110), M(113.42, 119.397), M(100.152, 108.264), M(120, 109.997), M(120, 110)],
            [1_808, 5_000, 9_128, 0]);

    private static void AssertSameEitherWay(int widthMm, Mm2[] points, int[] sagittas)
    {
        var there = Arcs(widthMm, points, sagittas);
        var back = Arcs(widthMm, [.. Enumerable.Reverse(points)], [.. Enumerable.Reverse(sagittas).Select(sagitta => -sagitta)]);

        Assert.Equal(Hash(Of(Plan(there))), Hash(Of(Plan(back))));
    }

    private static RoadPlanSection Arcs(int widthMm, Mm2[] points, int[] sagittas) => new(
        new Stroke(
            [.. points.Select(point => new StrokePoint(point))], [.. sagittas.Select(sagitta => new Primitive(sagitta))]),
        widthMm);

    // Previa r797, 2nd round (2): a strip whose edge folds back on itself to the very millimetre touches itself at
    // one vertex, which the check of a partition lets through.
    [Theory]
    [InlineData("102000,106000 100000,106000 108003,106000", -375, -255)]
    [InlineData("104000,108000 106003,107998", 994, 0)]
    public void StripPinchedAtAVertex_GivesContoursWithNoRepeatedVertex(string road, int firstSagittaMm, int secondSagittaMm)
    {
        Mm2[] points = PointsMm(road);
        int[] sagittas = [.. new[] { firstSagittaMm, secondSagittaMm }.Take(points.Length - 1)];

        AssertContoursSimple(Of(Plan(Arcs(Wide, points, sagittas))));
        AssertSameEitherWay(Wide, points, sagittas);
    }

    // Previa r797, 3rd round (1): points of an edge that round to the same millimetre one after another are one
    // vertex of a simple contour, not a pinch: the strip is not split there.
    [Theory]
    [InlineData("100000,100000 110000,100000 110001,100000 120001,100010", 0)]
    [InlineData("100000,100000 101531,100000", ArcOfTheHalfWidthSagittaMm)]
    public void StripWithEdgePointsOnOneMillimetre_IsDrawnInOnePiece(string road, int firstSagittaMm)
    {
        Mm2[] points = PointsMm(road);
        var sagittas = new int[points.Length - 1];
        sagittas[0] = firstSagittaMm;

        var pieces = Of(Plan(Arcs(Wide, points, sagittas)));

        Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Strip);
        AssertContoursSimple(pieces);
    }

    // 45° of a circle of 2 m of radius, half the wide road: its inner edge is one point.
    private const int ArcOfTheHalfWidthSagittaMm = 152;

    // Story 068: a mod may ask for a road far narrower or far wider than those of data/.
    [Theory]
    [InlineData(10)]
    [InlineData(500)]
    [InlineData(20_000)]
    [InlineData(60_000)]
    public void TightBendsOfAnExtremeWidth_GiveSimpleAnticlockwiseContours(int widthMm)
    {
        var plan = Plan(Road(widthMm, PointsMm("100000,100000 120000,100000 106000,110000 126000,110000")));

        AssertContoursSimple(Of(plan));
    }

    internal static void AssertContoursSimple(RoadPieces pieces) =>
        AssertNoEdgesMeet(pieces, mayOverlap: static (_, _) => true);

    private static Mm2[] PointsMm(string points) => [.. points.Split(' ')
        .Select(point => point.Split(','))
        .Select(point => new Mm2(
            int.Parse(point[0], CultureInfo.InvariantCulture), int.Parse(point[1], CultureInfo.InvariantCulture)))];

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
        Assert.Equal(2, BorderLoops(pieces));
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

    // CA-H038-7 (I7): two builds give one hash, and another plan another one.
    [Fact]
    public void Hash_IsTheSameForTwoBuildsAndTellsPlansApart()
    {
        var first = Hash(Of(Caminomal2()));

        Assert.Equal(first, Hash(Of(Caminomal2())));
        Assert.NotEqual(first, Hash(Of(PrototypeCase("t90"))));
        Assert.NotEqual(Hash(Of(PrototypeCase("t90"))), Hash(Of(PrototypeCase("t30"))));
    }

    // CA-H038-7 (I8): the zigzag and the path in either order give the same hash; only the provisional
    // identifiers may differ.
    [Fact]
    public void Hash_DoesNotDependOnTheOrderOfTheSections()
    {
        var plan = Caminomal2();

        var reversed = Of(Plan([.. plan.Sections.Reverse()]));

        Assert.Equal(Hash(Of(plan)), Hash(reversed));
    }

    // CA-H038-7 (I10): moved to (3900; 3900) the pieces are the same once moved back.
    [Fact]
    public void Translation_GivesTheSamePiecesOnceUndone()
    {
        var (dx, dz) = (3_800_000, 3_800_000);
        var moved = Of(Transformed(Caminomal2(), point => new(point.X + dx, point.Z + dz)));

        var back = moved with { Vertices = [.. moved.Vertices.Select(point => new Mm2(point.X - dx, point.Z - dz))] };

        Assert.Equal(Hash(Of(Caminomal2())), Hash(back));
    }

    // CA-H038-7 (I10): turned 17° or 90° round (100; 100), the same topology and the same geometry once
    // turned back, within geometric_tolerance_m.
    [Theory]
    [InlineData(17)]
    [InlineData(90)]
    public void Rotation_GivesTheSamePiecesOnceUndone(int degrees)
    {
        var turn = degrees * Math.PI / 180;
        var turned = Of(Transformed(Caminomal2(), point => Turned(point, turn)));

        var back = turned with { Vertices = [.. turned.Vertices.Select(point => Turned(point, -turn))] };

        // [PREGUNTA: aplicada la recomendada] Off a right angle the turned plan is not the same plan: its nodes are
        // rounded to the grid, a tolerance away, before the pieces are drawn and rounded back. Measured: 2 mm.
        var rounds = degrees % 90 == 0 ? 1 : 2;
        AssertSameWithin(Of(Caminomal2()), back, rounds * Rules.JunctionShape.ToleranceMm);
    }

    // CA-H038-9 (ADR-0016 D4): a far section added at the end of the plan leaves the pieces there were as they
    // were, and a fused junction takes the lowest identifier of its nodes.
    [Fact]
    public void FarSectionAddedAtTheEnd_LeavesThePiecesThereWere()
    {
        var plan = PrototypeCase("lateral");
        var before = Of(plan);

        var after = Of(Plan([.. plan.Sections, Road(Wide, M(300, 300), M(340, 300))]));

        foreach (var piece in before.Pieces)
        {
            var same = Assert.Single(after.Pieces, other => (other.Kind, other.Id, other.Index) == (piece.Kind, piece.Id, piece.Index));
            Assert.Equal(PositionsOf(before, piece), PositionsOf(after, same));
        }

        // The nodes of the plan, in its order: (70; 100), (96; 100), (104; 100)...
        Assert.Equal(CompoundJunction.ProvisionalId(1), Assert.Single(before.Pieces, piece => piece.Kind == RoadPieceKind.Junction).Id);
    }

    // CA-H038-11: a footbridge between two roads is a strip of its own kind, with no platform of its own.
    [Fact]
    public void FootbridgeBetweenTwoRoads_IsAFootbridgeStrip()
    {
        const int Deck = 1;
        var rules = new RoadPlanRules(
            Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits, Rules.Elevation, Rules.Types, Rules.SurfaceWorkPerM2)
        {
            Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, default!),
        };
        var plan = Plan(
            Road(Wide, M(60, 100), M(80, 100)),
            Road(Path, M(80, 100), M(100, 100)) with { TypeId = Deck },
            Road(Wide, M(100, 100), M(120, 100)));

        var pieces = RoadPlanPieces.Of(plan, new PieceTestNetwork(), rules);

        var footbridge = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Footbridge);
        Assert.Equal(1, footbridge.Section);
        Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);

        // A change of width narrows the wide road over the cut of its node, up to junction_max_tangent_m.
        AssertPartition(
            pieces, new([M(60, 100), M(77, 100)], Wide), new([M(80, 100), M(100, 100)], Path), new([M(103, 100), M(120, 100)], Wide));
    }

    // CA-H038-12: the network the plan of caminomal2.png leaves gives the pieces of the plan, under its own
    // identifiers.
    [Fact]
    public void NetworkOfTheConfirmedPlan_GivesThePiecesOfThePlan()
    {
        var (network, sections) = Caminomal2Built();

        var pieces = RoadPlanPieces.OfNetwork(network, network.All, Rules);

        Assert.Equal(Hash(Of(Caminomal2())), Hash(pieces));
        var crossing = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Equal(network.Section(sections[0]).End.Value, crossing.Id);
        Assert.Equal(
            sections.Select(id => id.Value).Order(),
            pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip).Select(piece => piece.Id).Distinct().Order());
        Assert.All(pieces.Pieces, piece => Assert.Equal((-1, false), (piece.Section, piece.ChangesExisting)));
    }

    // CA-H038-12: asked for in two sets that share the crossing, the network gives the same pieces, and the
    // junction they share the same in both.
    [Fact]
    public void NetworkAskedInTwoSets_GivesTheSamePiecesAsAtOnce()
    {
        var (network, sections) = Caminomal2Built();

        var first = RoadPlanPieces.OfNetwork(network, [sections[0], sections[2]], Rules);
        var second = RoadPlanPieces.OfNetwork(network, [sections[1], sections[3]], Rules);

        Assert.Equal(Hash(RoadPlanPieces.OfNetwork(network, network.All, Rules)), Hash(first, second));
        var shared = Assert.Single(first.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Equal(PositionsOf(first, shared), PositionsOf(second, Assert.Single(second.Pieces, piece => piece.Kind == RoadPieceKind.Junction)));
        Assert.DoesNotContain(first.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
    }

    // CA-H038-12 (U2; previa r434 M1): three tees 8 m apart fuse into one junction of five branches through the
    // middle one; asked for from either end, the network gives that junction whole.
    [Fact]
    public void ThreeTeesFusedThroughTheMiddle_GiveTheSameJunctionWhicheverSetIsAsked()
    {
        var network = new PieceTestNetwork();
        RoadSectionId[] street =
        [
            network.Add(Wide, M(80, 100), M(100, 100)),
            network.Add(Wide, M(100, 100), M(108, 100)),
            network.Add(Wide, M(108, 100), M(116, 100)),
            network.Add(Wide, M(116, 100), M(136, 100)),
        ];
        RoadSectionId[] spurs = [.. Enumerable.Range(0, 3).Select(i => network.Add(Wide, M(100 + (8 * i), 100), M(100 + (8 * i), 80)))];

        var west = RoadPlanPieces.OfNetwork(network, [spurs[0], street[0], street[1]], Rules);
        var east = RoadPlanPieces.OfNetwork(network, [spurs[2], street[3]], Rules);
        var middle = RoadPlanPieces.OfNetwork(network, [spurs[1], street[2]], Rules);

        var whole = RoadPlanPieces.OfNetwork(network, network.All, Rules);
        var junction = Assert.Single(whole.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        foreach (var part in new[] { west, east, middle })
        {
            var same = Assert.Single(part.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
            Assert.Equal(junction.Id, same.Id);
            Assert.Equal(PositionsOf(whole, junction), PositionsOf(part, same));
        }

        Assert.Equal(Hash(whole), Hash(west, east, middle));
    }

    // CA-H038-12 (previa r434 M2): an arc split by a path and built keeps its chords as the points of its stroke;
    // they are not bends, so the network gives the pieces of the plan.
    [Fact]
    public void NetworkOfASplitArc_GivesThePiecesOfThePlan()
    {
        var arc = new RoadPlanSection(
            new Stroke([new(M(80, 100)), new(M(120, 100))], [new Primitive(2_000)]), Wide);
        var axis = RoadPlanTopology.SampleAxis(arc.Stroke);
        var middle = axis.Length / 2;
        var crossing = axis[middle];
        var plan = Plan(arc, Road(Path, crossing with { Z = 90_000 }, crossing with { Z = 110_000 }));
        var network = new PieceTestNetwork();
        network.Add(Wide, axis[..(middle + 1)]);
        network.Add(Wide, axis[middle..]);
        network.Add(Path, crossing with { Z = 90_000 }, crossing);
        network.Add(Path, crossing, crossing with { Z = 110_000 });

        var built = RoadPlanPieces.OfNetwork(network, network.All, Rules);

        Assert.DoesNotContain(built.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
        Assert.Equal(Hash(Of(plan)), Hash(built));
    }

    // CA-H038-9 with a network (previa r434 M3): the parts of a road of the network the plan splits keep their
    // identifiers when a far section is added at the end of the plan.
    [Fact]
    public void FarSectionAddedAtTheEnd_LeavesThePartsOfASplitRoadAsTheyWere()
    {
        var network = new PieceTestNetwork();
        network.Add(Wide, M(60, 100), M(140, 100));
        var plan = Plan(Road(Wide, M(100, 80), M(100, 120)));
        var before = Of(plan, network);

        var after = Of(Plan([.. plan.Sections, Road(Wide, M(300, 300), M(340, 300))]), network);

        foreach (var piece in before.Pieces.Where(piece => piece.Section < 0))
        {
            var same = Assert.Single(after.Pieces, other => (other.Kind, other.Id, other.Index) == (piece.Kind, piece.Id, piece.Index));
            Assert.Equal(PositionsOf(before, piece), PositionsOf(after, same));
        }
    }

    // ADR-0017 D9 (previa r434 m3): a new tee 8 m from a tee of the network fuses with it, and the strips of the
    // network that reach the fused platform come with the plan, marked as changing it.
    [Fact]
    public void NewTeeFusedWithATeeOfTheNetwork_BringsItsStripsMarked()
    {
        var network = new PieceTestNetwork();
        network.Add(Wide, M(70, 100), M(104, 100));
        network.Add(Wide, M(104, 100), M(130, 100));
        network.Add(Wide, M(104, 100), M(104, 120));
        var plan = Plan(Road(Wide, M(96, 100), M(96, 80)));

        var pieces = Of(plan, network);

        var existing = pieces.Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip && piece.Section < 0).ToList();
        // (70; 100) to the new node, and the two other branches of the old tee; the part between both nodes lies
        // under the fused platform.
        Assert.Equal(3, existing.Count);
        Assert.All(existing, piece => Assert.True(piece.ChangesExisting));
        AssertPartition(
            pieces, [.. Drawn(plan), new([M(70, 100), M(130, 100)], Wide), new([M(104, 100), M(104, 120)], Wide)]);
    }

    // The sections the plan of CA-H038-2 leaves once built: the zigzag and the path, both split at the crossing.
    private static (PieceTestNetwork Network, RoadSectionId[] Sections) Caminomal2Built()
    {
        var network = new PieceTestNetwork();
        RoadSectionId[] sections =
        [
            network.Add(Wide, M(80, 100), M(100, 100)),
            network.Add(Wide, M(100, 100), M(120, 100), M(137.32, 110), M(154.64, 100), M(164.64, 117.32), M(164.64, 97.32)),
            network.Add(Path, M(95, 91.34), M(100, 100)),
            network.Add(Path, M(100, 100), M(105, 108.66)),
        ];

        return (network, sections);
    }

    private static ulong Hash(params RoadPieces[] parts) => RoadPieces.CanonicalHash(Rules.JunctionShape.ToleranceMm, parts);

    private static RoadPlan Transformed(RoadPlan plan, Func<Mm2, Mm2> move) => Plan([.. plan.Sections.Select(section =>
        Road(section.WidthMm, [.. section.Stroke.Points.ToArray().Select(point => move(point.Position))]))]);

    private static Mm2 Turned(Mm2 point, double radians)
    {
        var (x, z) = (point.X - 100_000.0, point.Z - 100_000.0);
        var (cos, sin) = (Math.Cos(radians), Math.Sin(radians));

        return new((int)Math.Round(100_000 + (x * cos) - (z * sin)), (int)Math.Round(100_000 + (x * sin) + (z * cos)));
    }

    // Each piece matched by kind and nearest first vertex, with every vertex within the tolerance, starting at
    // whichever of its vertices fits best: turning back may change which one is lowest.
    private static void AssertSameWithin(RoadPieces expected, RoadPieces actual, int toleranceMm)
    {
        Assert.Equal(expected.Vertices.Length, actual.Vertices.Length);
        Assert.Equal(expected.Pieces.Select(piece => piece.Kind).Order(), actual.Pieces.Select(piece => piece.Kind).Order());
        foreach (var piece in expected.Pieces)
        {
            var positions = PositionsOf(expected, piece);
            var best = actual.Pieces.Where(other => other.Kind == piece.Kind && other.Contour.Length == piece.Contour.Length)
                .Select(other => Deviation(positions, PositionsOf(actual, other)))
                .DefaultIfEmpty(double.MaxValue)
                .Min();
            Assert.True(best <= toleranceMm, $"{piece.Kind} {piece.Id}/{piece.Index} is {best:F2} mm off");
        }
    }

    // On each axis, as a coordinate is said to be within ± the tolerance: rounding a turned point to the grid and
    // back may move it a millimetre on both.
    private static double Deviation(Mm2[] expected, Mm2[] actual) => Enumerable.Range(0, actual.Length)
        .Min(shift => expected.Select((point, i) => OffBy(point, actual[(i + shift) % actual.Length])).Max());

    private static int OffBy(Mm2 expected, Mm2 actual) => Math.Max(Math.Abs(expected.X - actual.X), Math.Abs(expected.Z - actual.Z));

    // CA-H038-6 (ADR-0016 D8): the evaluator lays its platform over the very junction of the pieces.
    [Theory]
    [InlineData("t90")]
    [InlineData("x_obl")]
    [InlineData("lateral")]
    public void PlatformOfTheEvaluator_CoversTheCellsOfTheJunctionPiece(string name)
    {
        var plan = PrototypeCase(name);
        var world = new PieceTestWorld(new PieceTestNetwork());

        var surface = new RoadPlanEvaluator(Rules).SurfacesOf(plan, world)[0];

        var pieces = Of(plan);
        var junction = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        var shape = world.Terrain.Shape;
        var runs = PathFootprint.Cells([PositionsOf(pieces, junction)], [], shape.WidthCells, shape.HeightCells);
        Assert.Equal(
            RoadPlanSurface.CellsOf(runs, shape).Select(cell => cell.Index),
            Assert.Single(surface.Platforms).Cells);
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

    // Previa r506 M1: a stroke of a generator that crosses itself is no section with two nodes to build and
    // compare, but its pieces and its evaluation still go through the code of 066 and 067 without throwing, and
    // every contour is simple (CA-H068-2).
    internal static void AssertDrawsAndEvaluates(RoadPlan plan, string label)
    {
        var pieces = Record.Exception(() => AssertContoursSimple(Of(plan)));
        Assert.True(pieces is null, $"Pieces fail for {label}: {pieces}");
        var evaluation = new PlanEvaluation();
        var evaluating = Record.Exception(() =>
            new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new PieceTestNetwork(), TestTerrain.Flat), evaluation));
        Assert.True(evaluating is null, $"Evaluation throws for {label}: {evaluating}");
    }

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

/// <summary>The readers a plan is evaluated with: the network and flat ground.</summary>
internal sealed class PieceTestWorld(IRoadNetworkReader roads) : IWorldReaders
{
    public IRoadNetworkReader Roads => roads;

    public ITerrainReader Terrain => TestTerrain.Flat;

    public IRoadEarthworksReader Earthworks { get; } = new TestEarthworks();
}
