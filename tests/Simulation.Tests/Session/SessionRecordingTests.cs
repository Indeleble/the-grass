using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A game recorded and repeated through the root (story montaje 044).</summary>
public sealed class SessionRecordingTests
{
    private const int SecondsPerHour = 3_600;
    private const int StepsBefore = 5;
    private const int StepsAfter = 40;

    private static readonly SetWorkdayCommand Accepted = new(1, 8 * SecondsPerHour, 16 * SecondsPerHour);

    // CA-H044M-3
    [Fact]
    public void Replay_OfARecordedGame_EndsWithItsHashAndItsResults()
    {
        var (played, orders) = Play(record: true);

        var repeated = Mounted();
        var replay = repeated.ReplayOf(orders);
        Repeat(replay, repeated, played.World.StepCount);

        Assert.Equal(played.OrderLog.Orders.Count, replay.FedCount);
        Assert.Equal(2, replay.FedCount);
        Assert.Empty(replay.DifferencesIn(repeated.OrderLog));
        Assert.Equal(played.World.ComputeHash().Total, repeated.World.ComputeHash().Total);
    }

    // CA-H044M-5
    [Fact]
    public void Recording_DoesNotChangeTheHash()
    {
        var recorded = Play(record: true).Played;
        var plain = Play(record: false).Played;

        Assert.Equal(plain.World.ComputeHash().Total, recorded.World.ComputeHash().Total);
    }

    // CA-H044M-1 and 4: the game ended between the two times an order is handed over.
    [Fact]
    public void Replay_OfAnOrderWithoutItsResult_GivesItWithoutADifference()
    {
        var (played, orders) = Play(record: true);

        var repeated = Mounted();
        var replay = repeated.ReplayOf(orders.Take(orders.Count - 1));
        Repeat(replay, repeated, played.World.StepCount);

        Assert.Equal((2, 1), (replay.FedCount, replay.WithoutResultCount));
        Assert.Empty(replay.DifferencesIn(repeated.OrderLog));
    }

    private static void Repeat(OrderLogReplay replay, GameSession repeated, long steps)
    {
        for (var step = 1; step <= steps; step++)
        {
            replay.FeedStep(step, repeated.PlayerInbox);
            SessionFixture.Run(repeated, 1);
        }
    }

    private static (GameSession Played, List<ReadOnlyMemory<byte>> Orders) Play(bool record)
    {
        var session = Mounted();
        var orders = new List<ReadOnlyMemory<byte>>();
        if (record)
        {
            session.RecordOrders(orders.Add);
        }

        SessionFixture.Run(session, StepsBefore);
        session.PlayerInbox.Submit(Accepted);
        SessionFixture.Run(session, StepsBefore);
        session.PlayerInbox.Submit(Accepted with { StartSecond = 9 * SecondsPerHour });
        SessionFixture.Run(session, StepsAfter);
        return (session, orders);
    }

    private static GameSession Mounted() => GameSession.Build(SessionFixture.Request());
}
