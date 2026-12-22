using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPieceChecks;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 078: the network, the pieces and the edits take the nodes of curves that StrokeNodes
// (077) places (roads rule 11; pruebas.md CU-05, CU-11, CU-19; ADR-0016, notes of 2026-12-21 and 2026-12-22). A node
// of a curve has two tangent branches: it has no platform and no bend of its own, and its two strips share one cut.
public sealed partial class CurveNodeCrossTests(ITestOutputHelper output)
{
    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static int Spacing => Rules.MinNodeSpacingMm;

    private static int ToleranceMm => Rules.JunctionShape.ToleranceMm;

    // min_width_m and max_width_m of the dirt road, read from data/logistics/roads/types.jsonc.
    internal static int Narrowest => (int)Math.Round(DirtRoad.MinWidthM * 1_000);

    internal static int Widest => (int)Math.Round(DirtRoad.MaxWidthM * 1_000);

    private static RoadType DirtRoad
    {
        get
        {
            var table = (IContentTable<RoadType>)DataFolderTests.LoadBaseGame().Tables[RoadTypeBinding.Name];

            return table.Get(0);
        }
    }

    public static TheoryData<int, double> TurnsAndWidths
    {
        get
        {
            var data = new TheoryData<int, double>();
            foreach (var width in new[] { Narrowest, Widest })
            {
                // The four of CA-H077-9 and the turn of the largest deviation of the sweep of 077 (7.5°).
                foreach (var turn in new[] { 90, 45, 30, 20, 7.5 })
                {
                    data.Add(width, turn);
                }
            }

            return data;
        }
    }

    // CA-H078-2: in the plans of the four turns of CA-H077-9 split by StrokeNodes, no bend, junction or platform at a
    // node of the curve, only the two strips with one cut, and the pieces cover what the stroke covered.
    [Theory]
    [MemberData(nameof(TurnsAndWidths))]
    public void SplitTurn_HasNoPieceAtItsCurveNodes(int widthMm, double turnDegrees)
    {
        var stroke = Rounded(Turning(turnDegrees), widthMm);

        AssertCurveNodesWithoutPieces(stroke, widthMm, expectedJunctions: 0);
    }

    // CA-H078-2 on the plans of CA-H077-4: a short and a long curve with one frontier node, and the chain of three turns
    // whose two frontiers are one (P6b).
    [Fact]
    public void PlansOfCAH0774_HaveNoPieceAtTheirCurveNodes()
    {
        var shortAndLong = new StrokeNodesTests.Path(60_000, 100_000, 0).Line(20_000).Arc(90).Line(Spacing - 1).Arc(20).Line(20_000).Build();

        AssertCurveNodesWithoutPieces(shortAndLong, StrokeNodesTests.Wide, expectedJunctions: 0);
        AssertCurveNodesWithoutPieces(StrokeNodesTests.Round(StrokeNodesTests.Chain(3)), StrokeNodesTests.Wide, expectedJunctions: 0);
    }

    // CA-H078-2 on the loop of CU-11 (CA-H078-4), with its crossing X as the one real junction.
    [Fact]
    public void Loop_HasNoPieceAtItsCurveNodes()
    {
        AssertCurveNodesWithoutPieces(Rounded(LoopClicks(), Narrowest), Narrowest, expectedJunctions: 1);
    }

    // CA-H078-2, the bound of IsGentleTurn (previa r606, M1): two straight sections at a node whose ways turn a gentle
    // turn less 1 mrad share one cut; 1 mrad over it, the node keeps its bend piece, as it does today.
    [Theory]
    [InlineData(false, -1)]
    [InlineData(false, 1)]
    [InlineData(true, -1)]
    [InlineData(true, 1)]
    public void NodeOfTwoBranches_SharesOneCutUpToAGentleTurn(bool narrow, int offsetMrad)
    {
        var widthMm = narrow ? Narrowest : Widest;
        var turn = (StrokeNodesGoldenVectors.GentleTurnMrad + offsetMrad) / 1_000;
        var node = new Mm2(100_000, 100_000);
        var far = new Mm2(node.X + (int)Math.Round(20_000 * Math.Cos(turn)), node.Z + (int)Math.Round(20_000 * Math.Sin(turn)));
        var plan = RoadPlanPiecesTests.Plan(
            RoadPlanPiecesTests.Road(widthMm, new(80_000, 100_000), node), RoadPlanPiecesTests.Road(widthMm, node, far));

        var pieces = RoadPlanPiecesTests.Of(plan);

        if (offsetMrad < 0)
        {
            AssertOneSharedCut(pieces, node, widthMm);
            Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
        }
        else
        {
            Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
        }
    }

    // CA-H078-2 with the largest deviation the sweep of 077 measured (24.2 mrad at 7.5°): the split turn of 7.5° is in
    // TurnsAndWidths; here a straight branch turned that much, which the bound of the test above covers too.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NodeOfTwoBranches_AtTheLargestDeviationOfTheSweep_SharesOneCut(bool narrow)
    {
        const double LargestDeviationMrad = 24.2;
        var widthMm = narrow ? Narrowest : Widest;
        var turn = LargestDeviationMrad / 1_000;
        var node = new Mm2(100_000, 100_000);
        var far = new Mm2(node.X + (int)Math.Round(20_000 * Math.Cos(turn)), node.Z + (int)Math.Round(20_000 * Math.Sin(turn)));

        var pieces = RoadPlanPiecesTests.Of(RoadPlanPiecesTests.Plan(
            RoadPlanPiecesTests.Road(widthMm, new(80_000, 100_000), node), RoadPlanPiecesTests.Road(widthMm, node, far)));

        AssertOneSharedCut(pieces, node, widthMm);
    }

    // CA-H078-7: a built section of several primitives, a line, an arc and a line in one section as it is built before
    // this story, gives the same pieces and hash as before it (noted on 2026-12-22 against main 43520b5b, before any
    // change), survives a save and a load, and takes a new junction.
    [Fact]
    public void SectionOfSeveralPrimitives_KeepsItsPiecesAndHash()
    {
        const ulong HashBeforeThisStory = 15157007471281978338UL;
        var whole = StrokeNodesTests.Round(Turning(90));
        var game = new CurveNodeGame();
        Assert.True(game.Build(new([new RoadPlanSection(whole, StrokeNodesTests.Wide)])).Applied);
        game.FinishAll();

        var loaded = game.SavedAndLoaded();

        Assert.Equal(HashBeforeThisStory, game.PiecesHash());
        Assert.Equal(game.PiecesHash(), loaded.PiecesHash());
        Assert.Equal(game.StateHash(), loaded.StateHash());
        var tee = RoadPlanPiecesTests.Plan(RoadPlanPiecesTests.Road(StrokeNodesTests.Wide, new(88_000, 100_000), new(88_000, 80_000)));
        Assert.True(loaded.Build(tee).Applied);
        Assert.Single(loaded.Pieces().Pieces, piece => piece.Kind == RoadPieceKind.Junction);
    }

    // CA-H078-9 (ADR-0014:157, guard): a footbridge split at a node of a curve keeps its strips in the order of their
    // sections, and two evaluations give the same pieces. [PREGUNTA: aplicada la recomendada] The layer of deck nodes
    // of ADR-0014 D4 has no code yet (RouteGrid has no deck node): the guard is on what exists, the footbridge strips
    // that the deck nodes will follow, in the order of their sections, and their hash.
    [Fact]
    public void FootbridgeSplitAtACurveNode_KeepsTheOrderOfItsSections()
    {
        const int Deck = 1;
        var rules = new RoadPlanRules(
            Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits, Rules.Elevation, Rules.Types, Rules.SurfaceWorkPerM2)
        {
            Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, default!),
        };
        var stroke = Rounded(Turning(90), Narrowest);
        var plan = new RoadPlan([.. Split(stroke, Narrowest).Sections.Select(section => section with { TypeId = Deck })]);

        var first = RoadPlanPieces.Of(plan, new PieceTestNetwork(), rules);
        var second = RoadPlanPieces.Of(plan, new PieceTestNetwork(), rules);

        Assert.Equal(Hash(first), Hash(second));
        Assert.Equal(
            Enumerable.Range(0, plan.Sections.Length),
            first.Pieces.Where(piece => piece.Kind == RoadPieceKind.Footbridge).Select(piece => piece.Section));
    }

    internal static Stroke Rounded(Mm2[] clicks, int widthMm) =>
        StraightStroke.Round(clicks, widthMm, Straight)!.Stroke;

    internal static StrokeNodeLimits LimitsOf(int widthMm) => new(Spacing, widthMm, Straight);

    private static StraightStrokeLimits Straight => ((IRoadRulesReader)Rules).StrokeLimitsOf(0);

    // From (80; 100) east to (100; 100), then 20 m turning that many degrees, towards +Z when positive.
    internal static Mm2[] Turning(double turnDegrees)
    {
        var radians = turnDegrees * Math.PI / 180;
        var kink = new Mm2(100_000, 100_000);

        return
        [
            new(kink.X - 20_000, kink.Z), kink,
            new(kink.X + (int)Math.Round(20_000 * Math.Cos(radians)), kink.Z + (int)Math.Round(20_000 * Math.Sin(radians))),
        ];
    }

    internal static RoadPlan Split(Stroke stroke, int widthMm) =>
        new([.. StrokeNodes.Split(stroke, LimitsOf(widthMm)).Select(section => new RoadPlanSection(section, widthMm))]);

    internal static RoadPlan Whole(Stroke stroke, int widthMm) => new([new RoadPlanSection(stroke, widthMm)]);

    // The nodes StrokeNodes puts between the sections of the plan.
    internal static Mm2[] CurveNodes(RoadPlan plan) =>
        [.. plan.Sections.Skip(1).Select(section => section.Stroke.Points[0].Position)];

    // CU-11 (CA-H078-4): the clicks of the loop in metres, moved by (100; 100) m to stay on the map.
    internal static Mm2[] LoopClicks() =>
    [
        Loop(-5, 0), Loop(20, 0), Loop(20, 20), Loop(0, 20), Loop(0, -6), Loop(-8, -6),
    ];

    internal static Mm2 Loop(double x, double z) => RoadPlanPiecesTests.M(100 + x, 100 + z);

    internal static ulong Hash(params RoadPieces[] parts) => RoadPieces.CanonicalHash(ToleranceMm, parts);

    private static void AssertCurveNodesWithoutPieces(Stroke stroke, int widthMm, int expectedJunctions)
    {
        var plan = Split(stroke, widthMm);
        var pieces = RoadPlanPiecesTests.Of(plan);
        var nodes = CurveNodes(plan);
        Assert.NotEmpty(nodes);

        foreach (var node in nodes)
        {
            AssertOneSharedCut(pieces, node, widthMm);
        }

        var junctions = pieces.Pieces.Count(piece => piece.Kind == RoadPieceKind.Junction);
        Assert.Equal(expectedJunctions, junctions);
        Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Bend);
        Assert.Equal(StripsExpected(plan, expectedJunctions) + junctions, pieces.Pieces.Length);
        AssertPartition(pieces, Drawn(plan));
        Assert.Equal(TwiceArea(pieces), TwiceAreaOfTheBorder(pieces));

        // The stroke unsplit gives its own crossing a bend, not the junction of two sections: its cover is the
        // reference only where there is no crossing. The loop is held against itself cut only on its lines, where
        // its X is a junction too (Loop_BuiltSplit_CoversWhatTheLoopCutOnItsLinesCovers).
        if (expectedJunctions > 0)
        {
            return;
        }

        var whole = RoadPlanPiecesTests.Of(Whole(stroke, widthMm));
        var difference = Math.Abs((double)(TwiceArea(pieces) - TwiceArea(whole))) / 2;
        Assert.True(difference < ToleranceMm * Perimeter(pieces), $"The cover differs by {difference} mm²");
    }

    // A crossing splits each of the two sections it is on in two strips.
    private static int StripsExpected(RoadPlan plan, int crossings) => plan.Sections.Length + (2 * crossings);

    // The only pieces with an edge through the node are two strips, and that edge is one edge of both, used the two
    // ways; no edge of the border comes near the node.
    internal static void AssertOneSharedCut(RoadPieces pieces, Mm2 node, int widthMm)
    {
        var containing = Containing(pieces, node);
        var through = pieces.Pieces
            .Select(piece => (Piece: piece, Edges: EdgesOf(piece).Where(edge => IsThrough(pieces, edge, node)).ToList()))
            .Where(pair => pair.Edges.Count > 0 || containing.Contains(pair.Piece))
            .ToList();

        Assert.True(through.Count == 2, $"{through.Count} pieces at {node}: {string.Join(", ", through.Select(pair => pair.Piece.Kind))}");
        Assert.All(through, pair => Assert.Equal(RoadPieceKind.Strip, pair.Piece.Kind));
        var (first, second) = (Assert.Single(through[0].Edges), Assert.Single(through[1].Edges));
        Assert.Equal(new RoadPieceEdge(first.To, first.From), second);
        var quarter = widthMm / 4.0;
        Assert.DoesNotContain(pieces.Border, edge =>
            SquaredDistanceToSegment(node, pieces.Vertices[edge.From], pieces.Vertices[edge.To]) < quarter * quarter);
    }

    private static bool IsThrough(RoadPieces pieces, RoadPieceEdge edge, Mm2 node) =>
        SquaredDistanceToSegment(node, pieces.Vertices[edge.From], pieces.Vertices[edge.To]) <= 4.0 * ToleranceMm * ToleranceMm;

    private static List<RoadPieceEdge> EdgesOf(RoadPiece piece) =>
        [.. piece.Contour.Select((from, i) => new RoadPieceEdge(from, piece.Contour[(i + 1) % piece.Contour.Length]))];

    private static Int128 TwiceArea(RoadPieces pieces) =>
        pieces.Pieces.Aggregate(Int128.Zero, (sum, piece) => sum + EdgesOf(piece).Aggregate(Int128.Zero, (area, edge) => area + Cross(pieces, edge)));

    private static Int128 TwiceAreaOfTheBorder(RoadPieces pieces) =>
        pieces.Border.Aggregate(Int128.Zero, (area, edge) => area + Cross(pieces, edge));

    private static Int128 Cross(RoadPieces pieces, RoadPieceEdge edge)
    {
        var (a, b) = (pieces.Vertices[edge.From], pieces.Vertices[edge.To]);

        return ((Int128)a.X * b.Z) - ((Int128)a.Z * b.X);
    }

    private static double Perimeter(RoadPieces pieces) => pieces.Border.Sum(edge =>
    {
        var (a, b) = (pieces.Vertices[edge.From], pieces.Vertices[edge.To]);

        return Math.Sqrt(((double)b.X - a.X) * ((double)b.X - a.X) + (((double)b.Z - a.Z) * ((double)b.Z - a.Z)));
    });

    private static DrawnRoad[] Drawn(RoadPlan plan) =>
        [.. plan.Sections.Select(section => new DrawnRoad(RoadPlanTopology.SampleAxis(section.Stroke), section.WidthMm))];
}
