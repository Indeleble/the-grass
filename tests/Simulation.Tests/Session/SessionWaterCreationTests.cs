using System.Collections.Generic;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What a new game takes of the water from its host (hydrology 029e, D91).</summary>
public sealed class SessionWaterCreationTests
{
    private const int ReadDelaySteps = 8;

    // CA-HID029e-1 (D91): the one entry of the host into the ports is the solver of the water.
    [Fact]
    public void ANewGame_WithTheWaterSolverOfItsHost_MountsThatOne()
    {
        WaterSolverFactory host = HostSolver;

        var ports = SessionCreation.PortsOf(Request() with { WaterSolver = host });

        Assert.Same(host, ports.WaterSolver);
    }

    [Fact]
    public void ANewGame_WithoutAWaterSolverOfItsHost_KeepsThatOfItsPorts()
    {
        var request = Request();

        var ports = SessionCreation.PortsOf(request);

        Assert.Same(request.Ports, ports);
    }

    private static NewGameRequest Request() => new(SessionFixture.Content, "valle-1", 0, ReadDelaySteps);

    private static IWaterSolver HostSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        throw new System.InvalidOperationException("never made here");
}
