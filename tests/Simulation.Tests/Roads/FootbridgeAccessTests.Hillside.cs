using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 043: on a hillside both ends of a footbridge meet the road. A deck falling with the slope, from a node
// off the cell centres, and an access from each end over ground that goes on with the same slope.
public sealed partial class FootbridgeAccessTests
{
    private const int HillDeckMm = 8_000;
    private const int AccessMm = 12_000;

    // Tenths of a millimetre of fall in a millimetre: 10 and 20 %.
    public static TheoryData<Mm2, int> Hillsides => new()
    {
        { OnASide, 1 }, { OnASide, 2 }, { OnACorner, 1 }, { OnACorner, 2 }, { OffTheGrid, 1 }, { OffTheGrid, 2 },
    };

    [Theory]
    [MemberData(nameof(Hillsides))]
    public void Hillside_BothEndsOfTheDeckMeetTheGround(Mm2 end, int fall)
    {
        var farRise = -HillDeckMm * fall;
        var far = new Mm2(end.X + HillDeckMm, end.Z);
        var game = new Game((x, _) => -(x - end.X) * fall);
        var deck = game.Network.Section(game.Build(game.Footbridge(end, HillDeckMm, Ground, Ground + farRise)));

        game.Build(Game.Access(deck.Start, end, Ground));
        game.Build(Game.Access(deck.End, far, Ground + farRise, -AccessMm));
        game.Run(StepsToShape);

        AssertGroundAt(game, end, 0, Tolerance);
        AssertGroundAt(game, far, farRise, Tolerance);
        AssertUnderTheDeck(game, end, HillDeckMm, 0, farRise, HillDeckMm);
    }
}
