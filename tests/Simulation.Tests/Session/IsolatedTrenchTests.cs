using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>
/// Story hidrologia 059 (CA-H059-3): on the valley where the user saw it, a trench that does not touch the river stays
/// dry. The river used to climb its banks and reach it as a film.
/// </summary>
public sealed class IsolatedTrenchTests(ITestOutputHelper output)
{
    private const string Seed = "development";
    private const int AwayCells = 6;
    private const int AcrossCells = 8;
    private const int LengthCells = 20;
    private const int DepthUnits = Elevation.UnitsPerMetre;
    private const int StepsPerDay = 1440;

    [Trait("Category", "Slow")]
    [Fact]
    public void ATrenchTwelveMetresFromTheChannel_IsStillDryAfterADayOfTheSpringRiver()
    {
        var terrain = SessionValley.Generate(
            new ValleyRequest(
                SessionFixture.Content, Seed, MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None).Terrain;
        var trench = TrenchNearTheMiddleOf(terrain);
        var surface = terrain.Surface.ToArray();
        foreach (var cell in trench)
        {
            surface[cell] -= DepthUnits;
        }

        var session = GameSession.Build(new SessionRequest(
            SessionFixture.Content, Seed, [], new SessionPorts(), terrain with { Surface = surface }, 8));
        session.SettleWater();

        SessionFixture.Run(session, StepsPerDay);

        var water = SettledValley.WaterOf(session);
        output.WriteLine($"trench from cell {trench[0]}: {trench.Sum(cell => (long)water[cell])} units");
        // An outlet is emptied at every substep.
        Assert.All(terrain.StaticWater.Channel.Except(terrain.RiverOutlets), cell => Assert.True(water[cell.Value] > 0, "the river has run dry"));
        Assert.All(trench, cell => Assert.Equal(0, water[cell]));
    }

    // The first trench, from the middle of the channel on, whose nearest cell of static water is AwayCells from it.
    internal static int[] TrenchNearTheMiddleOf(InitialTerrain terrain)
    {
        var width = terrain.Shape.WidthCells;
        var lists = terrain.StaticWater;
        var wet = lists.Channel.Concat(lists.Pond).Concat(lists.Wadis).Concat(lists.Meanders)
            .Select(cell => cell.Value).ToHashSet();

        return lists.Channel.Skip(lists.Channel.Count / 2)
            .SelectMany(cell => TrenchesBeside(cell.Value, width))
            .First(trench => !Around(trench, width, AwayCells - 1).Any(wet.Contains));
    }

    private static IEnumerable<int[]> TrenchesBeside(int cell, int width)
    {
        foreach (var (outward, along) in new[] { (width, 1), (-width, 1), (1, width), (-1, width) })
        {
            yield return
            [
                .. Enumerable.Range(AwayCells, LengthCells).SelectMany(away =>
                    Enumerable.Range(-AcrossCells / 2, AcrossCells).Select(across =>
                        cell + (away * outward) + (across * along))),
            ];
        }
    }

    private static IEnumerable<int> Around(int[] trench, int width, int reach) =>
        trench.SelectMany(cell => Enumerable.Range(-reach, (2 * reach) + 1).SelectMany(rows =>
            Enumerable.Range(-reach, (2 * reach) + 1).Select(columns => cell + (rows * width) + columns)));
}
