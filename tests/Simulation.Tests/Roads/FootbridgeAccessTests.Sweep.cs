using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042b, after its first review: decks of every length and fall, over flat ground and over a channel.
public sealed partial class FootbridgeAccessTests
{
    private const int LongAccessMm = 16_000;
    private const int SteepestPerM = 2_679;
    private const int ChannelDepth = 3_000;

    // What a fill falls in a metre: max_batter_angle_deg of the loosest soil in data/, 25 degrees.
    private const int BankPerM = 4_663;

    // Off the grid both ways.
    private static readonly Mm2 OffTheGrid = new(24_300, 33_900);

    // Tenths of a millimetre in a metre at 0, 5, 10, 12, 13, 14 and 15 degrees.
    private static readonly int[] Falls = [0, 874, 1_763, 2_125, 2_308, 2_493, SteepestPerM];

    private static readonly int[] ShortDecks = [2_000, 4_000, 8_000];
    private static readonly int[] FarRises = [0, Half];
    private static readonly int[] AccessWidths = [Width, 4_000];

    // Thousandths of the length each way.
    private static readonly Mm2[] Ways = [new(0, 1_000), new(707, 707), new(866, 500), new(500, 866)];
    private static readonly bool[] Either = [false, true];

    public static TheoryData<Mm2, int> Decks
    {
        get
        {
            var data = new TheoryData<Mm2, int>();
            foreach (var end in new[] { AtCentre, OnASide, OnACorner, OffTheGrid })
            {
                for (var metres = 2; metres <= 12; metres++)
                {
                    data.Add(end, metres * 1_000);
                }
            }

            return data;
        }
    }

    // CA-H042b-2 and 3, the longest deck at its steepest: the bank of the earth that bears the end is all there is under
    // it, and the channel it crosses is as it was.
    [Theory]
    [MemberData(nameof(NodePositions))]
    public void Ground_UnderASteepDeckIsOnlyTheBankOfItsBearing(Mm2 end)
    {
        AssertNone(FaultsOf(new(end, 12_000, SteepestPerM, FarRise: 0, HasChannel: false)));
        AssertNone(FaultsOf(new(end, 12_000, SteepestPerM, FarRise: 0, HasChannel: true)));
    }

    // CA-H042b-2, up to the far end, level with the ground.
    [Theory]
    [MemberData(nameof(NodePositions))]
    public void Ground_IsNeverOverTheFarEndOfAShortDeck(Mm2 end) =>
        AssertNone(ShortDecks.SelectMany(
            length => FaultsOf(new(end, length, 2_500, FarRise: 0, HasChannel: false))));

    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(Decks))]
    public void Ground_FitsUnderADeckOfAnyLengthAndFall(Mm2 end, int lengthMm) =>
        AssertNone(
            from fall in Falls
            from farRise in FarRises
            from hasChannel in Either
            from fault in FaultsOf(new(end, lengthMm, fall, fall == 0 ? Half : farRise, hasChannel))
            select fault);

    // The access of the other end, laid before or after, takes nothing over the deck either.
    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(Decks))]
    public void Ground_FitsUnderADeckWithBothItsAccesses(Mm2 end, int lengthMm) =>
        AssertNone(
            from fall in Falls
            from isFarFirst in Either
            let crossing = new Crossing(end, lengthMm, fall, Half, HasChannel: false)
            from fault in OverTheDeck(crossing, BuiltWithBoth(crossing, isFarFirst))
            select $"far first {isFarFirst}: {fault}");

    // An access that comes from the west to a deck that goes away at an angle: along a side of its cells, across them and
    // at neither, with a narrow road and with one whose cells reach under the deck.
    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(Decks))]
    public void Ground_FitsUnderADeckAtAnAngleToItsAccess(Mm2 end, int lengthMm) =>
        AssertNone(
            from way in Ways
            from width in AccessWidths
            from fall in Falls
                // A little longer, which the millimetres of the way cut short.
            let far = new Mm2(end.X + ((lengthMm + 5) * way.X / 1_000), end.Z + ((lengthMm + 5) * way.Z / 1_000))
            let rise = (int)((long)fall * lengthMm / 1_000)
            from fault in OverADeckTo(end, far, rise == 0 ? Half : rise, rise == 0 ? Half : 0, width)
            select $"to {way}, access of {width}, fall {fall}: {fault}");

    private static IEnumerable<string> OverADeckTo(Mm2 end, Mm2 far, int rise, int farRise, int accessWidthMm)
    {
        var game = new Game();
        var deck = game.Network.Section(game.Build(game.Footbridge(end, far, Ground + rise, Ground + farRise)));
        var access = Game.Access(deck.Start, end, Ground + rise, LongAccessMm, accessWidthMm);
        if (game.WhyNotBuildable(access) is { Length: > 0 } why)
        {
            return [why];
        }

        game.Build(access);
        game.Run(StepsToShape);

        return OverTheDeck(end, far, rise, farRise, game);
    }

    public static TheoryData<Mm2> NodePositions => new() { AtCentre, OnASide, OnACorner, OffTheGrid };

    private readonly record struct Crossing(Mm2 End, int LengthMm, int FallPerM, int FarRise, bool HasChannel)
    {
        public override string ToString() =>
            $"({End.X}, {End.Z}) {LengthMm} mm, fall {FallPerM}, far {FarRise}, channel {HasChannel}";

        public int Rise => FarRise + (int)((long)FallPerM * LengthMm / 1_000);

        public Mm2 FarEnd => new(End.X + LengthMm, End.Z);

        // Four metres wide, in the middle of the deck and clear of its far end.
        public int LiftAt(int x) => HasChannel && Math.Abs(x - End.X - (LengthMm / 2)) < Math.Min(2_000, (LengthMm / 2) - CellMm)
            ? -ChannelDepth
            : 0;
    }

    private static void AssertNone(IEnumerable<string> faults)
    {
        var found = faults.ToList();

        Assert.True(found.Count == 0, $"{found.Count} faults:\n{string.Join('\n', found.Take(5))}");
    }

    private static IEnumerable<string> FaultsOf(Crossing crossing)
    {
        var game = new Game((x, _) => crossing.LiftAt(x));
        var deck = game.Network.Section(game.Build(game.Footbridge(
            crossing.End, crossing.LengthMm, Ground + crossing.Rise, Ground + crossing.FarRise)));
        game.Build(Game.Access(deck.Start, crossing.End, Ground + crossing.Rise, LongAccessMm));
        game.Run(StepsToShape);

        return OverTheDeck(crossing, game).Concat(PastTheBank(crossing, game)).Concat(ShortOfTheEnd(crossing, game));
    }

    private static Game BuiltWithBoth(Crossing crossing, bool isFarFirst)
    {
        var game = new Game();
        var deck = game.Network.Section(game.Build(game.Footbridge(
            crossing.End, crossing.LengthMm, Ground + crossing.Rise, Ground + crossing.FarRise)));
        var near = Game.Access(deck.Start, crossing.End, Ground + crossing.Rise, LongAccessMm);
        var far = Game.Access(deck.End, crossing.FarEnd, Ground + crossing.FarRise, -LongAccessMm);
        foreach (var access in isFarFirst ? new[] { far, near } : [near, far])
        {
            game.Build(access);
            game.Run(StepsToShape);
        }

        return game;
    }

    private static IEnumerable<string> OverTheDeck(Crossing crossing, Game game) =>
        OverTheDeck(crossing.End, crossing.FarEnd, crossing.Rise, crossing.FarRise, game)
            .Select(fault => $"{crossing}: {fault}");

    // The worst point of the deck, if the ground is over it by more than the millimetre distances are rounded to.
    private static IEnumerable<string> OverTheDeck(Mm2 end, Mm2 far, int rise, int farRise, Game game)
    {
        var ground = new GroundSurface(game.Terrain);
        var (x, z) = ((double)far.X - end.X, (double)far.Z - end.Z);
        var length = Math.Sqrt((x * x) + (z * z));
        var steps = (int)(length / 100);
        var worst = (
            from step in Enumerable.Range(0, steps + 1)
            from across in Enumerable.Range(-Width / 100, (Width / 50) + 1).Select(i => i * 50)
            let deck = Ground + rise - ((double)(rise - farRise) * step / steps)
            let at = new Mm2(
                (int)Math.Round(end.X + (x * step / steps) - (z * across / length)),
                (int)Math.Round(end.Z + (z * step / steps) + (x * across / length)))
            select (Over: ((double)ground.FineAt(at) / GroundSurface.FinePerTenthMm) - deck, step, across)).Max();

        return worst.Over > GroundSurface.TenthMmPerMm
            ? [$"{worst.Over} over a deck of {length} mm at {worst.step} of {steps}, {worst.across}"]
            : [];
    }

    // CA-H042b-1, where CA-H042b-2 leaves room for it: under a level deck, and under one whose far end is not so near that
    // the same cells are read at both.
    private static IEnumerable<string> ShortOfTheEnd(Crossing crossing, Game game)
    {
        var under = Ground + crossing.Rise
            - ((double)new GroundSurface(game.Terrain).FineAt(crossing.End) / GroundSurface.FinePerTenthMm);
        var allowed = crossing.FallPerM == 0 ? Tolerance : SteepTolerance;

        return (crossing.FallPerM == 0 || crossing.LengthMm >= 6_000) && under > allowed
            ? [$"{crossing}: the ground is {under} under its end"]
            : [];
    }

    // The bank falls half a cell to the first one past those that bear the end, and a whole one to each after it.
    private static IEnumerable<string> PastTheBank(Crossing crossing, Game game)
    {
        var shape = game.Terrain.Shape;

        return
            from cell in Enumerable.Range(0, shape.CellCount).Select(i => new CellIndex(i))
            let centre = CentreOf(shape, cell)
            let past = (centre.X - crossing.End.X) / CellMm
            where past > 0 && centre.X < crossing.FarEnd.X + CellMm
            let bank = Ground + crossing.Rise - (((past * 2) - 1) * BankPerM)
            let before = Ground + crossing.LiftAt(centre.X)
            let now = game.Terrain.Surface(cell).Units
            where now < before || now > Math.Max(before, bank + 1)
            select $"{crossing}: {now - before} laid at {centre}";
    }
}
