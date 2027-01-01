using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Story hydraulic works 056, from the root and by the way the roads give up their orders.</summary>
public sealed class SessionClosingBesideDitchTests
{
    private const int Ground = 100_000;
    private const int Depth = 2 * Elevation.UnitsPerMetre;

    // Steps the test allows for a closing to be carried out: one segment set each step, so this is generous.
    private const int StepsToClose = 10;

    [Fact]
    public void Cancel_ARoadOrderBesideADitch_Ends()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var shape = session.Terrain.Shape;
        CellIndex[] Row(int z) => [.. Enumerable.Range(10, 6).Select(x => shape.IndexOf(new GridCell(x, z)))];
        SegmentDefinition Dig(int z) => new(
            SegmentTask.Cut,
            new Duration(1),
            [.. Row(z).Select(cell => new TargetCell(cell, new Elevation(Ground - Depth)))]);
        var orders = session.Terraforming.Orders;
        var order = orders.Create([Dig(10), Dig(11)], [.. Row(10), .. Row(11)], group: new RoadGroupId(1));
        var done = orders.Segments.Of(order).ToArray()[0];
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new ApplySegmentCommand(done, 0, HasSoil: false));
        SessionFixture.Run(session, 1);
        var beside = shape.IndexOf(new GridCell(12, 12));
        new TerrainEditor(session.Terrain).Apply(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(shape.EastFace(beside), 50, Ground - 5_000, 2_000, 1_000, false) }));

        session.Terraforming.RoadWorkOrders.Cancel(order);
        SessionFixture.Run(session, StepsToClose);

        Assert.True(orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Cancelled, state);
        Assert.Equal(Ground, session.Terrain.Surface(beside).Units);
    }
}
