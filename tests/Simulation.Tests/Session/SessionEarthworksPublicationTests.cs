using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The publisher of earthworks registered in the root (story herramientas-024).</summary>
public sealed class SessionEarthworksPublicationTests
{
    private const int Side = 32;
    private const int Ground = 100_000;
    private const int TargetLevel = Ground - 3_000;
    private const int StepsToFinish = 12;

    // CA-H024-1
    [Fact]
    public void AConfirmedOrder_IsInThePublicationOfTheStepThatAppliesIt()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Assert.Equal(0, LastPublished(session).OrderCount);

        Confirm(session);
        SessionFixture.Run(session, 1);

        Assert.Equal(1, LastPublished(session).OrderCount);
    }

    // CA-H024-2
    [Fact]
    public void AStepThatTouchesNoEarthworks_PublishesTheSameReferenceAsTheBefore()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);
        SessionFixture.Run(session, StepsToFinish);
        var before = LastPublished(session);
        Assert.NotEqual(0, before.StockpileCount);

        SessionFixture.Run(session, 1);
        var after = LastPublished(session);

        Assert.Same(before.Earthworks, after.Earthworks);
    }

    // CA-H024-3
    [Fact]
    public void ALoadedGame_IsDeliveredWithItsOrdersBeforeAnyStep()
    {
        var saved = GameSession.Build(SessionFixture.Request());
        Confirm(saved);
        SessionFixture.Run(saved, 1);

        var load = SessionLoad.Load(
            new MemoryStream(SessionContinuityTests.SaveFile(saved)),
            _ => SessionFixture.Request(),
            new ContentAliasTable([]));
        Assert.Null(load.Result.Detail);

        Assert.True(load.Session!.Terraforming.Orders.TryGetState(new WorkOrderId(1), out var state));
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, state);
        var taken = LastPublished(load.Session!);
        Assert.NotNull(taken.Earthworks);
        Assert.Equal(1, taken.OrderCount);
    }

    private static Taken LastPublished(GameSession session)
    {
        Taken last = new(null, 0, 0);
        while (session.View.TryTakeNext(out var publication))
        {
            var earthworks = publication.Shared<PublishedEarthworks>();
            last = earthworks.Length == 0 ? last : new(earthworks[0], earthworks[0].Orders.Length, earthworks[0].Stockpiles.Length);
            session.View.Release(publication);
        }

        return last;
    }

    private static void Confirm(GameSession session) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(new CellIndex((16 * Side) + 16), new Elevation(TargetLevel))]));

    private sealed record Taken(PublishedEarthworks? Earthworks, int OrderCount, int StockpileCount);
}
