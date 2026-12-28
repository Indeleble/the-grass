using System;
using System.IO;
using System.Linq;
using TheGrass.Content.Saves;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Saves;

/// <summary>The lines about the water beside a recording (story montaje 047).</summary>
public sealed class WaterDiagnosticsLogTests : IDisposable
{
    private const int Interval = 60;
    private const int StepsOfTheFirstDay = 1_080;

    // The step after which the sheet of the day close is published.
    private const int UntilTheSheet = StepsOfTheFirstDay + 8;

    // A pit of one cell, 2 m deep, far from the river; 1 m3 of water in it.
    private const int PitX = 20;
    private const int PitZ = 25;
    private const int PitUnits = 10_000;
    private const int MapSide = 32;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-water-log-");

    private string LogPath => Path.Combine(_folder.FullName, "game.water.log");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H047M-1, 4 and 6: read with the log still open.
    [Fact]
    public void Log_OfADayWithWaterInAPit_WritesTheBalancesAndWarnsOfIt()
    {
        var session = GameSession.Build(SessionFixture.RequestOverRelief(Pit));
        using (var log = WaterDiagnosticsLog.Start(LogPath, session, Interval))
        {
            session.Water.Requests.Deposit(new WaterDeposit(new CellIndex((PitZ * MapSide) + PitX), PitUnits));
            SessionFixture.Run(session, Interval + 8);

            Assert.Equal(
                ["balance day=1 step=60 total_m3=1.0000 river_m3=0.0000 added_m3=1.0000 outflow_m3=0.0000 "
                    + "withdrawn_m3=0.0000 discrepancy_m3=0.0000"],
                Lines());

            SessionFixture.Run(session, UntilTheSheet - Interval - 8);
        }

        var lines = Lines();
        Assert.Equal(StepsOfTheFirstDay / Interval, lines.Count(line => line.StartsWith("balance ", StringComparison.Ordinal)));
        Assert.Equal(
            ["warning isolated_water day=1 step=1080 bodies=1 cells=1 m3=1.0000 largest_x_m=41 largest_z_m=51 largest_m3=1.0000"],
            lines.Where(line => !line.StartsWith("balance ", StringComparison.Ordinal)));
    }

    // CA-H047M-4
    [Fact]
    public void Log_OfADayWithoutIsolatedWater_SaysThereIsNone()
    {
        var session = GameSession.Build(SessionFixture.Request());
        using (WaterDiagnosticsLog.Start(LogPath, session, StepsOfTheFirstDay))
        {
            SessionFixture.Run(session, UntilTheSheet);
        }

        Assert.Contains("isolated_water day=1 step=1080 none", Lines());
    }

    // CA-H047M-5
    [Fact]
    public void Logging_DoesNotChangeTheHash()
    {
        var plain = GameSession.Build(SessionFixture.Request());
        var logged = GameSession.Build(SessionFixture.Request());
        using (WaterDiagnosticsLog.Start(LogPath, logged, Interval))
        {
            SessionFixture.Run(plain, Interval);
            SessionFixture.Run(logged, Interval);
        }

        Assert.Equal(plain.World.ComputeHash().Total, logged.World.ComputeHash().Total);
    }

    // CA-H047M-2
    [Fact]
    public void Lines_OfABalanceThatDoesNotClose_WarnOfIt() => Assert.Equal(
        [
            "balance day=2 step=1140 total_m3=3.0000 river_m3=0.5000 added_m3=0.0000 outflow_m3=0.0000 "
                + "withdrawn_m3=0.0000 discrepancy_m3=-1.5000",
            "warning water_discrepancy day=2 step=1140 m3=-1.5000",
        ],
        WaterDiagnosticsLog.LinesOf(2, new WaterBalance(1_140, 30_000, -10_000, 5_000, 0, 0, 0)));

    // The game goes on when its log no longer can.
    [Fact]
    public void Log_OnceClosed_DoesNotStopTheGame()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var log = WaterDiagnosticsLog.Start(LogPath, session, 1);
        log.Dispose();

        SessionFixture.Run(session, Interval);

        Assert.NotNull(log.Failure);
        Assert.Empty(Lines());
    }

    // The search runs in the pool: what it throws would come out when the game is closed, and stop the closing.
    [Fact]
    public void Dispose_AfterASearchThatThrew_KeepsWhyAndDoesNotThrow()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var log = WaterDiagnosticsLog.Start(
            LogPath, session, StepsOfTheFirstDay, _ => throw new InvalidOperationException("no memory"));
        SessionFixture.Run(session, UntilTheSheet);

        var thrown = Record.Exception(log.Dispose);

        Assert.Null(thrown);
        Assert.Equal("no memory", log.Failure);
    }

    private static int Pit(int xMm, int zMm) =>
        xMm / GridResolve.CellSizeMm == PitX && zMm / GridResolve.CellSizeMm == PitZ ? -20_000 : 0;

    private string[] Lines()
    {
        using var file = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
