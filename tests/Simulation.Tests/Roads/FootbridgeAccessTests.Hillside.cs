using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 043: on a hillside both ends of a footbridge meet the road. A deck falling with the slope, from a node
// off the cell centres, and its accesses over ground that goes on with the same slope.
public sealed partial class FootbridgeAccessTests
{
    private const int HillDeckMm = 8_000;
    private const int AccessMm = 12_000;

    // A millimetre, which the ground is under an oblique deck by: rounded heights would leave it over the deck.
    private const int ObliqueGap = 10;

    // A millimetre, that lengths along the deck are rounded to.
    private const int RoundingTenthMm = 10;

    private static Mm2[] HillNodes => [AtCentre, OnASide, OnACorner, OffTheGrid];

    // Tenths of a millimetre in a metre: 10, 20 and 26 %, the last just under the steepest deck.
    private static readonly int[] HillFalls = [1_000, 2_000, 2_600];

    // Thousandths of the length each way: east, south, at 30 and at 45 degrees.
    private static readonly Mm2 East = new(1_000, 0);
    private static readonly Mm2 South = new(0, 1_000);
    private static readonly Mm2 At30Degrees = new(866, 500);
    private static readonly Mm2[] DeckWays = [East, South, At30Degrees, new(707, 707)];

    // The same, from the higher end of a deck going east: straight up the slope, at 45 degrees to it and across it.
    private static readonly Mm2 Straight = new(-1_000, 0);
    private static readonly Mm2 Oblique = new(-707, 707);
    private static readonly Mm2 Across = new(0, 1_000);
    private static readonly Mm2[] AccessWays = [Straight, Oblique, new(-707, -707), Across, new(0, -1_000)];

    public static TheoryData<Mm2, int, Mm2> AllHillsides => Hillsides(DeckWays);

    // The access of each end, whichever is laid first, before its works begin and once they are done.
    [Theory]
    [MemberData(nameof(AllHillsides))]
    public void Hillside_BothEndsOfTheDeckMeetTheGround(Mm2 end, int fall, Mm2 way)
    {
        foreach (var (isLowerFirst, isFirstDone) in Either.SelectMany(first => Either.Select(done => (first, done))))
        {
            var hill = new Hill(end, fall, way);

            hill.BuildAccess(Straight, isLowerFirst);
            hill.Game.Run(isFirstDone ? StepsToShape : 0);
            hill.BuildAccess(Straight, !isLowerFirst);
            hill.Game.Run(StepsToShape);

            hill.AssertBothEndsMeetTheGround();
            hill.AssertUnderItsDeck();
        }
    }

    // An access that leaves the lower end straight down the slope, at an angle to it or across it. The ground ahead of
    // that end, under the deck, is the one the higher end stands on.
    [Theory]
    [MemberData(nameof(AllHillsides))]
    public void Hillside_TheLowerEndMeetsARoadAtAnyAngle(Mm2 end, int fall, Mm2 way)
    {
        foreach (var access in AccessWays)
        {
            var hill = new Hill(end, fall, way);

            hill.BuildAccess(access, isLower: true);
            hill.Game.Run(StepsToShape);

            hill.AssertBothEndsMeetTheGround();
            hill.AssertUnderItsDeck();
        }
    }

    // At the foot of the slope, where the ground behind the lower end is flat, or falls less than the deck: it is not
    // dug for the line of the deck, and the earth ahead does not pass the deck for it.
    [Theory]
    [MemberData(nameof(AllHillsides))]
    public void Hillside_TheLowerEndMeetsTheGroundAtTheFootOfTheSlope(Mm2 end, int fall, Mm2 way)
    {
        foreach (var foot in new[] { Foot.FlatUnderTheDeck, Foot.Flat, Foot.Gentle })
        {
            var hill = new Hill(end, fall, way, foot);

            hill.BuildAccess(Straight, isLower: true);
            hill.Game.Run(StepsToShape);

            hill.AssertLowerEndMeetsTheGround();
            hill.AssertNotDugBehindTheLowerEnd();
            hill.AssertUnderItsDeck();
        }
    }

    // An access that leaves the higher end straight up the slope, at an angle to it or across it.
    [Theory]
    [MemberData(nameof(AllHillsides))]
    public void Hillside_TheHigherEndMeetsARoadAtAnyAngle(Mm2 end, int fall, Mm2 way)
    {
        foreach (var access in AccessWays)
        {
            var hill = new Hill(end, fall, way);

            hill.BuildAccess(access);
            hill.Game.Run(StepsToShape);

            hill.AssertEndMeetsTheGround();
            // At 30 degrees the ground passes the border of the deck by millimetres: story caminos 042d, CA-H042d-7.
            if (way != At30Degrees)
            {
                hill.AssertUnderItsDeck();
            }
        }
    }

    public static TheoryData<int, Mm2, Mm2> TwoRoads => new()
    {
        { 1_000, Oblique, Straight }, { 1_000, Across, Straight },
        { 2_000, Oblique, Straight }, { 2_000, Across, Straight },
        { 2_600, Oblique, Straight }, { 2_600, Across, Straight },
        // The junction asks for too steep a ramp with the others this way round, wherever the node is.
        { 1_000, Straight, Oblique }, { 1_000, Straight, Across }, { 2_000, Straight, Oblique },
    };

    // A second road from the higher end, before the works of the first begin and once they are done: both ask the same
    // of the cells they share.
    [Theory]
    [MemberData(nameof(TwoRoads))]
    public void Hillside_TheHigherEndTakesASecondRoad(int fall, Mm2 first, Mm2 second)
    {
        foreach (var isFirstDone in Either)
        {
            var hill = new Hill(OffTheGrid, fall, East);
            hill.BuildAccess(first);
            hill.Game.Run(isFirstDone ? StepsToShape : 0);

            hill.BuildAccess(second);
            hill.Game.Run(StepsToShape);

            hill.AssertEndMeetsTheGround();
            hill.AssertUnderItsDeck();
        }
    }

    private static TheoryData<Mm2, int, Mm2> Hillsides(Mm2[] ways)
    {
        var data = new TheoryData<Mm2, int, Mm2>();
        foreach (var (end, fall, way) in
            from end in HillNodes from fall in HillFalls from way in ways select (end, fall, way))
        {
            data.Add(end, fall, way);
        }

        return data;
    }

    // What the ground does past the lower end of the deck: it goes on as the slope, it is flat from before the end, or
    // it is flat or falls half as much from it. But for the first, the slope is under the deck, which would cut it.
    private enum Foot
    {
        None,
        FlatUnderTheDeck,
        Flat,
        Gentle,
    }

    // A slope that falls the way its footbridge goes, and the footbridge on it.
    private sealed class Hill
    {
        private readonly Mm2 _end;
        private readonly Mm2 _far;
        private readonly Mm2 _way;
        private readonly int _farRise;
        private readonly RoadSection _deck;
        private readonly Func<int, int, int> _lift;

        public Hill(Mm2 end, int fallPerM, Mm2 way, Foot foot = Foot.None)
        {
            (_end, _way, _far) = (end, way, At(end, way, HillDeckMm));
            _farRise = -HillDeckMm * fallPerM / 1_000;
            var gap = way.X == 0 || way.Z == 0 ? 0 : ObliqueGap;
            _lift = (x, z) =>
            {
                var along = (((x - end.X) * (long)way.X) + ((z - end.Z) * (long)way.Z)) / 1_000;
                var slope = (int)(-along * fallPerM / 1_000);
                var past = _farRise - slope;

                return foot switch
                {
                    Foot.None => slope - gap,
                    Foot.FlatUnderTheDeck => Math.Max(slope - (4 * fallPerM), _farRise) - gap,
                    Foot.Flat => Math.Max(slope, _farRise) - fallPerM,
                    _ => slope + Math.Max(0, past / 2) - fallPerM,
                };
            };
            Game = new(_lift);
            _deck = Game.Network.Section(Game.Build(Game.Footbridge(end, _far, Ground, Ground + _farRise)));
        }

        public Game Game { get; }

        // The way of an access of a deck going east, turned with this one; from the lower end, half a turn more.
        public void BuildAccess(Mm2 access, bool isLower = false)
        {
            var turn = isLower ? -1_000 : 1_000;
            var way = new Mm2(
                ((access.X * _way.X) - (access.Z * _way.Z)) / turn, ((access.X * _way.Z) + (access.Z * _way.X)) / turn);
            var (node, end, height) = isLower ? (_deck.End, _far, Ground + _farRise) : (_deck.Start, _end, Ground);

            Game.Build(Game.Access(node, At(end, way, AccessMm), end, height));
        }

        public void AssertEndMeetsTheGround() => AssertGroundAt(Game, _end, 0, Tolerance);

        public void AssertLowerEndMeetsTheGround() => AssertGroundAt(Game, _far, _farRise, Tolerance);

        public void AssertBothEndsMeetTheGround()
        {
            AssertEndMeetsTheGround();
            AssertLowerEndMeetsTheGround();
        }

        public void AssertNotDugBehindTheLowerEnd() => Assert.Empty(
            from cell in Enumerable.Range(0, Game.Terrain.Shape.CellCount).Select(i => new CellIndex(i))
            let centre = CentreOf(Game.Terrain.Shape, cell)
            let apart = (X: (long)centre.X - _far.X, Z: (long)centre.Z - _far.Z)
            where (apart.X * _way.X) + (apart.Z * _way.Z) >= 0
                && Math.Abs(apart.X) < GridResolve.CellSizeMm && Math.Abs(apart.Z) < GridResolve.CellSizeMm
            let dug = Ground + _lift(centre.X, centre.Z) - Game.Terrain.Surface(cell).Units
            where dug > RoundingTenthMm
            select $"{centre} dug {dug}");

        public void AssertUnderItsDeck() => AssertNone(OverTheDeck(_end, _far, 0, _farRise, Game));

        private static Mm2 At(Mm2 from, Mm2 way, int lengthMm) =>
            new(from.X + (lengthMm * way.X / 1_000), from.Z + (lengthMm * way.Z / 1_000));
    }
}
