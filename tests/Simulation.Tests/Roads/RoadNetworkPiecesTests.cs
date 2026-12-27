using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPlanPiecesTests;
using State = TheGrass.Simulation.Roads.RoadSectionState;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 052a: the network keeps the pieces of its roads as derived data (ADR-0016 D3).
public sealed class RoadNetworkPiecesTests
{
    private const int Path = 1_500;

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    // CA-H052-1: every state that is not final has a piece.
    [Theory]
    [InlineData(1)]
    [InlineData(1, State.UnderConstruction)]
    [InlineData(1, State.Blocked)]
    [InlineData(1, State.UnderConstruction, State.Built)]
    [InlineData(1, State.UnderConstruction, State.Built, State.Cut)]
    [InlineData(1, State.UnderConstruction, State.Built, State.BeingReplaced)]
    [InlineData(1, State.UnderConstruction, State.Built, State.Dismantling)]
    [InlineData(0, State.Cancelled)]
    [InlineData(0, State.UnderConstruction, State.Cancelled)]
    [InlineData(0, State.Split)]
    [InlineData(0, State.UnderConstruction, State.Built, State.Dismantled)]
    [InlineData(0, State.UnderConstruction, State.Built, State.BeingReplaced, State.Replaced)]
    public void ASection_HasItsStripInEveryStateThatIsNotFinal(int strips, params State[] states)
    {
        var roads = new DrawnNetwork();
        var section = roads.Add(M(0, 10), M(20, 10));

        foreach (var state in states)
        {
            // Read in every state, so that the pieces kept are those of an edit.
            _ = roads.Network.Pieces();
            roads.Network.Transition(section, state);
        }

        Assert.Equal(
            Enumerable.Repeat((RoadPieceKind.Strip, section.Value, 0), strips),
            roads.Network.Pieces().Pieces.Select(piece => (piece.Kind, piece.Id, piece.Index)));
    }

    // CA-H052-1: a junction left with two branches is a bend, or nothing where they go on straight, and with one a
    // loose end.
    [Theory]
    [InlineData(0, new[] { RoadPieceKind.Bend })]
    [InlineData(2, new RoadPieceKind[0])]
    public void ANodeThatLosesBranches_GoesFromJunctionToBendToLooseEnd(int first, RoadPieceKind[] left)
    {
        var roads = new DrawnNetwork();
        var node = M(30, 10);
        RoadSectionId[] arms = [roads.Add(M(10, 10), node), roads.Add(node, M(50, 10)), roads.Add(node, M(30, 30))];
        Assert.Equal([RoadPieceKind.Junction], AtNodes(roads));

        roads.Network.Transition(arms[first], State.Cancelled);
        Assert.Equal(left, AtNodes(roads));

        roads.Network.Transition(arms[1], State.Cancelled);
        Assert.Empty(AtNodes(roads));
    }

    // CA-H052-2: the pieces kept edit by edit are those of the network worked out at once, before and after loading.
    [Fact]
    public void PiecesKeptByEdits_AreThoseOfTheWholeNetwork()
    {
        var roads = new DrawnNetwork();
        roads.AssertAsAWhole("empty");

        var a = roads.Add(M(0, 40), M(100, 40));
        roads.AssertAsAWhole("1");
        var parts = roads.SplitAt(a, M(30, 40));
        var b = roads.Add(M(30, 40), M(30, 70));
        roads.AssertAsAWhole("2");
        parts = roads.SplitAt(parts[1], M(70, 40));
        roads.Add(M(70, 10), M(70, 40));
        var south = roads.Add(M(70, 40), M(70, 70));
        roads.AssertAsAWhole("3");
        roads.SplitAt(parts[0], M(36, 40));
        roads.Add(M(36, 40), M(36, 10));
        roads.AssertAsAWhole("4");
        Assert.Equal(2, roads.Network.Pieces().Pieces.Count(piece => piece.Kind == RoadPieceKind.Junction));

        roads.Finish(south);
        var next = roads.AddAgain(south);
        roads.Network.Replace(south, next);
        roads.AssertAsAWhole("5, being replaced");
        roads.Network.Transition(next, State.UnderConstruction);
        roads.AssertAsAWhole("5, under construction");
        roads.Network.Transition(next, State.Built);
        Assert.Equal(State.Replaced, roads.Network.Section(south).Condition.State);
        roads.AssertAsAWhole("5, replaced");

        var e = roads.Add(M(0, 90), M(20, 90));
        roads.AssertAsAWhole("6, confirmed");
        roads.Network.Transition(e, State.Cancelled);
        roads.AssertAsAWhole("6");
        roads.Finish(b);
        roads.Network.Transition(b, State.Dismantled);
        roads.AssertAsAWhole("7");

        var loaded = roads.Game.SavedAndLoaded().Network;
        Assert.Equal(Drawn(roads.Network.Pieces()), Drawn(loaded.Pieces()));
    }

    // CA-H052-2: loading over a network whose pieces were read leaves none of them, neither whole nor by chunk. The save
    // has other roads under the same ids, fewer nodes than those of the fused junction, and a road that starts where
    // one ended, whose square ends would hide each other from the border.
    [Fact]
    public void LoadingOverANetworkWithPieces_LeavesOnlyThoseOfTheSave()
    {
        var saved = new DrawnNetwork();
        saved.Add(M(20, 90), M(40, 90));
        saved.Add(M(40, 90), M(60, 90));
        saved.Add(M(40, 90), M(40, 70));
        var roads = new DrawnNetwork();
        roads.SplitAt(AddTeeAndCross(roads), M(36, 40));
        roads.Add(M(36, 40), M(36, 10));
        roads.Add(M(0, 90), M(20, 90));
        Assert.NotEmpty(roads.Network.Pieces().Pieces);

        saved.Game.LoadInto(roads.Network);

        roads.AssertAsAWhole("loaded");
        Assert.All(
            Enumerable.Range(0, roads.Network.ChunksX * roads.Network.ChunksZ),
            chunk => Assert.Equal(Drawn(saved.Network.PiecesInChunk(chunk)), Drawn(roads.Network.PiecesInChunk(chunk))));
    }

    // CA-H052-2, the class of defect: streets of short sections with loose ends, nodes of curves, junctions closer than
    // the distance they fuse at and works that replace others, edited at random. In these seeds an edit changes what is
    // past the junctions it touches: only looking at those leaves pieces as they were.
    [Theory]
    [InlineData(457)]
    [InlineData(465)]
    [InlineData(475)]
    [InlineData(481)]
    public void PiecesKeptByRandomEdits_AreThoseOfTheWholeNetwork(int seed)
    {
        const int Edits = 90;
        const int EditsPerRead = 3;
        var random = new Random(seed);
        var roads = new DrawnNetwork();
        for (var i = 0; i < Edits; i++)
        {
            roads.EditAtRandom(random);
            if (i % EditsPerRead == random.Next(EditsPerRead))
            {
                roads.AssertAsAWhole($"seed {seed}, edit {i}");
            }
        }
    }

    // CA-H052-3 (a): a road far from everything makes its own strip again and nothing else.
    [Fact]
    public void AFarRoad_RemakesItsStripAlone()
    {
        var roads = new DrawnNetwork();
        AddTeeAndCross(roads);
        var before = Remade(roads);

        roads.Add(M(0, 90), M(100, 90));

        Assert.Equal(1, Remade(roads) - before);
    }

    // CA-H052-3 (b): a tee 6 m from another one makes again the junction both fuse into, the one at the other end of the
    // road it splits, and their strips.
    [Fact]
    public void ATeeThatFusesWithAnother_RemakesBothJunctionsAndTheirStrips()
    {
        var roads = new DrawnNetwork();
        var middle = AddTeeAndCross(roads);
        var far = roads.Add(M(0, 90), M(100, 90));
        var before = Remade(roads);

        var parts = roads.SplitAt(middle, M(36, 40));
        roads.Add(M(36, 40), M(36, 10));

        Assert.Equal(9, Remade(roads) - before);
        var strips = StripIds(roads);
        Assert.DoesNotContain(middle.Value, strips);
        Assert.DoesNotContain(parts[0].Value, strips);
        Assert.Contains(far.Value, strips);
        roads.AssertAsAWhole("fused");
    }

    // CA-H052-3, what it costs: what an edit reaches is known beforehand, so its pieces are worked out once.
    [Fact]
    public void ATeeThatFusesWithAnother_IsWorkedOutOnce()
    {
        var roads = new DrawnNetwork();
        var middle = AddTeeAndCross(roads);
        _ = roads.Network.Pieces();
        var before = roads.Network.PieceCalculations;

        roads.SplitAt(middle, M(36, 40));
        roads.Add(M(36, 40), M(36, 10));
        _ = roads.Network.Pieces();

        Assert.Equal(1, roads.Network.PieceCalculations - before);
    }

    // CA-H052-3: a road is drawn the same before its works, during them and while they are blocked, and the same built,
    // cut or being dismantled.
    [Theory]
    [InlineData(State.UnderConstruction)]
    [InlineData(State.Blocked)]
    [InlineData(State.UnderConstruction, State.Blocked)]
    [InlineData(State.Blocked, State.ConfirmedNotStarted)]
    [InlineData(State.UnderConstruction, State.Built, State.Cut)]
    [InlineData(State.UnderConstruction, State.Built, State.Cut, State.Built)]
    [InlineData(State.UnderConstruction, State.Built, State.Dismantling)]
    [InlineData(State.UnderConstruction, State.Built, State.Cut, State.Dismantling)]
    public void AStateThatIsDrawnTheSame_RemakesNothing(params State[] states)
    {
        var roads = new DrawnNetwork();
        var section = AddTeeAndCross(roads);
        foreach (var state in states[..^1])
        {
            roads.Network.Transition(section, state);
        }

        var remade = Remade(roads);
        var calculations = roads.Network.PieceCalculations;

        roads.Network.Transition(section, states[^1]);

        Assert.Equal(remade, Remade(roads));
        Assert.Equal(calculations, roads.Network.PieceCalculations);
        roads.AssertAsAWhole($"{states[^1]}");
    }

    // CA-H052-1: a section whose works are to replace it has no strip; it has one again once it is dismantled instead.
    [Fact]
    public void ASectionBeingReplaced_ThatIsDismantledInstead_IsDrawnAgain()
    {
        var roads = new DrawnNetwork();
        var section = AddTeeAndCross(roads);
        roads.Finish(section);
        roads.Network.Replace(section, roads.AddAgain(section));
        roads.AssertAsAWhole("being replaced");
        Assert.DoesNotContain(section.Value, StripIds(roads));

        roads.Network.Transition(section, State.Dismantling);

        roads.AssertAsAWhole("dismantling");
        Assert.Contains(section.Value, StripIds(roads));
    }

    // CA-H052-5: the pieces are neither hashed nor saved.
    [Fact]
    public void ReadingThePieces_DoesNotChangeTheHash()
    {
        var roads = new DrawnNetwork();
        AddTeeAndCross(roads);
        var before = roads.Game.StateHash();

        Assert.NotEmpty(roads.Network.Pieces().Pieces);

        Assert.Equal(before, roads.Game.StateHash());
    }

    // CA-H052-6: what the plan draws is what the network keeps once it is built.
    [Fact]
    public void PiecesOfABuiltPlan_AreThoseOfThePlan()
    {
        var game = new CurveNodeGame();
        foreach (var plan in new[]
        {
            Plan(Road(Path, M(0, 10), M(20, 10))),
            Plan(Road(Path, M(10, 10), M(10, 30))),
            Plan(Road(Path, M(15, 0), M(15, 30))),
        })
        {
            var planned = HashOf(Of(plan, game.Network));

            var outcome = game.Build(plan);

            Assert.True(outcome.Applied, $"{outcome.Reason}");
            Assert.Equal(planned, HashOf(game.Network.Pieces()));
        }
    }

    // CA-H052a-7: a chunk gives whole the pieces that touch it, and of the border of the network the edges they have.
    [Fact]
    public void PiecesInChunk_AreThoseThatTouchIt_WithTheirBorderOfTheNetwork()
    {
        var roads = new DrawnNetwork();
        var node = M(50, 10);
        roads.Add(M(20, 10), node);
        var east = roads.Add(node, M(100, 10));
        roads.Add(node, M(50, 40));

        var pieces = roads.Network.PiecesInChunk(1);

        var strip = Assert.Single(pieces.Pieces);
        Assert.Equal((RoadPieceKind.Strip, east.Value), (strip.Kind, strip.Id));
        var whole = roads.Network.Pieces();
        Assert.Contains(Contours(pieces)[0], Contours(whole));
        Assert.Equal(strip.Contour.Length - 1, pieces.Border.Length);
        Assert.Subset(Borders(whole).ToHashSet(), Borders(pieces).ToHashSet());
        Assert.Equal(Contours(whole), Contours(roads.Network.PiecesInChunk(0)));
    }

    // CA-H052a-7: a chunk includes its borders, as in the index of the axes.
    [Theory]
    [InlineData(64, 100)]
    [InlineData(20, 64)]
    public void PiecesInChunk_APieceThatEndsOnTheBorder_IsInBothChunks(int fromX, int toX)
    {
        var roads = new DrawnNetwork();
        roads.Add(M(fromX, 10), M(toX, 10));

        Assert.Single(roads.Network.PiecesInChunk(0).Pieces);
        Assert.Single(roads.Network.PiecesInChunk(1).Pieces);
        Assert.Empty(roads.Network.PiecesInChunk(4).Pieces);
    }

    // CA-H052a-7: a piece leaves the chunks it was in when an edit takes it away.
    [Fact]
    public void PiecesInChunk_AfterARoadIsCancelled_AreGone()
    {
        var roads = new DrawnNetwork();
        var section = roads.Add(M(20, 10), M(100, 10));
        Assert.Single(roads.Network.PiecesInChunk(1).Pieces);

        roads.Network.Transition(section, State.Cancelled);

        Assert.Empty(roads.Network.PiecesInChunk(1).Pieces);
    }

    // CA-H052-1: a section taken out of the table takes its pieces with it.
    [Fact]
    public void RemoveSection_TakesItsPieces()
    {
        var roads = new DrawnNetwork();
        AddTeeAndCross(roads);
        Assert.NotEmpty(roads.Network.Pieces().Pieces);

        roads.Network.RemoveSection(roads.Live[0].Id);

        roads.AssertAsAWhole("removed");
    }

    [Fact]
    public void ANetworkWithoutRules_HasNoPieces()
    {
        var network = new RoadNetwork(4, 4, 64_000);

        Assert.False(network.HasPieces);
        Assert.Throws<InvalidOperationException>(() => network.Pieces());
        Assert.Throws<InvalidOperationException>(() => network.PiecesInChunk(0));
        Assert.True(new CurveNodeGame().Network.HasPieces);
    }

    // The first three steps of CA-H052-2: gives the part of A between the tee and the cross.
    private static RoadSectionId AddTeeAndCross(DrawnNetwork roads)
    {
        var parts = roads.SplitAt(roads.Add(M(0, 40), M(100, 40)), M(30, 40));
        roads.Add(M(30, 40), M(30, 70));
        parts = roads.SplitAt(parts[1], M(70, 40));
        roads.Add(M(70, 10), M(70, 40));
        roads.Add(M(70, 40), M(70, 70));

        return parts[0];
    }

    private static long Remade(DrawnNetwork roads)
    {
        _ = roads.Network.Pieces();

        return roads.Network.PiecesRemade;
    }

    private static long[] StripIds(DrawnNetwork roads) =>
        [.. roads.Network.Pieces().Pieces.Where(piece => piece.Kind == RoadPieceKind.Strip).Select(piece => piece.Id)];

    private static RoadPieceKind[] AtNodes(DrawnNetwork roads) =>
        [.. roads.Network.Pieces().Pieces.Select(piece => piece.Kind).Where(kind => kind != RoadPieceKind.Strip)];

    private static ulong HashOf(RoadPieces pieces) => RoadPieces.CanonicalHash(Rules.JunctionShape.ToleranceMm, [pieces]);

    // By key, with the contours and the border as positions: the lists of vertices may be numbered differently.
    private static string[] Drawn(RoadPieces pieces) => [.. Contours(pieces), .. Borders(pieces).Order(StringComparer.Ordinal)];

    private static string[] Contours(RoadPieces pieces) => [.. pieces.Pieces.Select(piece =>
        $"{piece.Kind} {piece.Id}/{piece.Index}: {string.Join(' ', piece.Contour.Select(index => pieces.Vertices[index]))}")];

    private static IEnumerable<string> Borders(RoadPieces pieces) =>
        pieces.Border.Select(edge => $"{pieces.Vertices[edge.From]} to {pieces.Vertices[edge.To]}");

    /// <summary>A network edited section by section, whose sections share the node at each place.</summary>
    private sealed class DrawnNetwork
    {
        // Close enough for some junctions to fuse, in lines for some nodes to be nodes of curves.
        private const int PlacesPerSide = 7;
        private const double PlaceSpacingM = 7;

        private readonly Dictionary<Mm2, RoadNodeId> _nodes = [];

        public CurveNodeGame Game { get; } = new();

        public RoadNetwork Network => Game.Network;

        public RoadSection[] Live => [.. Network.SectionIds.Where(Network.HasLiveSection).Select(Network.Section)];

        public RoadSectionId Add(Mm2 start, Mm2 end, int widthMm = Path, int sagittaMm = 0) => Network.AddSection(new(
            Network.AddRoad(), NodeAt(start), NodeAt(end), 0, widthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(start), new(end)], [new Primitive(sagittaMm)])));

        /// <summary>The works that lay a section again, on its own road.</summary>
        public RoadSectionId AddAgain(RoadSectionId id)
        {
            var old = Network.Section(id);

            return Network.AddSection(new(
                old.Road, old.Start, old.End, old.TypeId, old.WidthMm, old.PlanMode, old.ProfileMode, old.Stroke));
        }

        public IReadOnlyList<RoadSectionId> SplitAt(RoadSectionId id, Mm2 at)
        {
            var old = Network.Section(id);
            var node = NodeAt(at);
            var (start, end) = (Network.Node(old.Start).Position, Network.Node(old.End).Position);

            return Network.Split(
                id,
                [
                    new(old.Road, old.Start, node, old.TypeId, old.WidthMm, old.PlanMode, old.ProfileMode, Line(start, at)),
                    new(old.Road, node, old.End, old.TypeId, old.WidthMm, old.PlanMode, old.ProfileMode, Line(at, end)),
                ]);
        }

        public void Finish(RoadSectionId id)
        {
            Network.Transition(id, State.UnderConstruction);
            Network.Transition(id, State.Built);
        }

        public void EditAtRandom(Random random)
        {
            var live = Live;
            var chosen = live.Length == 0 ? default : live[random.Next(live.Length)];
            switch (live.Length == 0 ? 0 : random.Next(8))
            {
                case 0 or 1 or 2 or 3:
                    AddAtRandom(random);
                    break;
                case 4 when chosen.Condition.State == State.ConfirmedNotStarted:
                    Finish(chosen.Id);
                    break;
                case 5 when chosen.Condition.State == State.Built:
                    Network.Replace(chosen.Id, AddAgain(chosen.Id));
                    break;
                case 6 when chosen.Condition.State is State.Built or State.BeingReplaced:
                    Network.Transition(chosen.Id, State.Dismantled);
                    break;
                case 7 when chosen.Condition.State == State.ConfirmedNotStarted:
                    Network.Transition(chosen.Id, State.Cancelled);
                    break;
                default:
                    break;
            }
        }

        public void AssertAsAWhole(string label)
        {
            var whole = Drawn(RoadPlanPieces.OfNetwork(Network, [.. Live.Select(section => section.Id)], Rules));

            var kept = Drawn(Network.Pieces());

            Assert.True(whole.SequenceEqual(kept), $"{label}: {string.Join('\n', whole.Except(kept).Prepend("missing").Append("left over").Concat(kept.Except(whole)))}");
        }

        private void AddAtRandom(Random random)
        {
            var (x, z) = (random.Next(PlacesPerSide), random.Next(PlacesPerSide));
            var (stepX, stepZ) = (random.Next(-1, 2), random.Next(-1, 2));
            if ((stepX, stepZ) == (0, 0))
            {
                stepX = 1;
            }

            // Mostly lines along the rows, so that many go on straight from each other; some long, some bulging.
            var reach = random.Next(1, 4);
            var (start, end) = (PlaceAt(x, z), PlaceAt(x + (stepX * reach), z + (stepZ * reach)));
            var isThere = Live.Any(section => _nodes.TryGetValue(start, out var from) && _nodes.TryGetValue(end, out var to)
                && ((section.Start, section.End) == (from, to) || (section.Start, section.End) == (to, from)));
            if (!isThere)
            {
                Add(start, end, random.Next(4) == 0 ? 4_000 : Path, random.Next(5) == 0 ? 700 : 0);
            }
        }

        // From 50 m on, so that no place falls off the map.
        private static Mm2 PlaceAt(int x, int z) => M(50 + (x * PlaceSpacingM), 50 + (z * PlaceSpacingM));

        private static Stroke Line(Mm2 start, Mm2 end) => new([new(start), new(end)], [default(Primitive)]);

        private RoadNodeId NodeAt(Mm2 position) => _nodes.TryGetValue(position, out var id)
            ? id
            : _nodes[position] = Network.AddNode(position, 0);
    }
}
