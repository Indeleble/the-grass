using System.Linq;
using System.Threading;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The river of data/ on a valley of the game (decision of the user, 2026-12-31): in spring it is a shallow stream
/// in its channel, not one that nearly fills it.
/// </summary>
public sealed class ValleyRiverDepthTests(ITestOutputHelper output)
{
    private const string Seed = "development";

    // Half of the first day of spring, which never has the flood peak (hydrology rule 3): the river is in regime.
    private const int StepsToRegime = 720;
    private const double DeepestTypicalMetres = 0.2;

    [Trait("Category", "Slow")]
    [Fact]
    public void TheSpringRiverInRegime_RunsUnderTwentyCentimetresDeepInItsChannel()
    {
        var terrain = SessionValley.Generate(
            new ValleyRequest(
                SessionFixture.Content, Seed, MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None).Terrain;
        var session = GameSession.Build(new SessionRequest(
            SessionFixture.Content, Seed, [], new SessionPorts(), terrain, 8));
        session.SettleWater();

        SessionFixture.Run(session, StepsToRegime);

        var water = SettledValley.WaterOf(session);
        var depths = terrain.StaticWater.Channel.Except(terrain.RiverOutlets)
            .Select(cell => water[cell.Value] * WaterKernelCoefficients.UnitDepthMetres)
            .Order()
            .ToArray();
        var median = depths[depths.Length / 2];
        output.WriteLine($"depth in the channel: median {median:0.000} m, from {depths[0]:0.000} to {depths[^1]:0.000}");
        Assert.True(depths[0] > 0, "the river has run dry");
        Assert.InRange(median, 0, DeepestTypicalMetres);
    }
}
