using System;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.TestMods;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A game mounted by the root gives the same hash whatever runs it (ADR-0029, criterion 5).</summary>
public sealed class RunnerEquivalenceTests
{
    // More than a day, so that the day closes while the other thread asks.
    private const int Steps = 1_500;

    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    // CA-MON011-2
    [Fact]
    public async Task ThreadedRunnerWithSavesAndPublicationsBetweenSteps_GivesTheHashOfTheInlineOne()
    {
        var inline = Game();
        SessionFixture.Run(inline, Steps);

        var threaded = Game();
        var token = TestContext.Current.CancellationToken;
        // On a thread of its own, as the host's is, so that the pool, busy with other tests, delays nothing.
        var (hash, saves) = await Task.Factory
            .StartNew(
                () => RunWhileAsking(threaded),
                token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default)
            .WaitAsync(Limit, token);

        Assert.True(saves > 0);
        Assert.Equal(inline.World.ComputeHash().Total, hash);
    }

    private static GameSession Game()
    {
        var session = GameSession.Build(
            SessionFixture.Request(mods: new LoadedMod("counter", "1.0.0", new CounterMod())));
        SessionFixture.CreateSettlers(session, 6);
        return session;
    }

    private static (ulong Hash, int Saves) RunWhileAsking(GameSession session)
    {
        using var runner = new ThreadedSimulationRunner(session.World);
        runner.Authorize(Steps);
        var saves = 0;
        for (long reached = 0; reached < Steps; reached = runner.RunBetweenSteps(() => session.World.StepCount))
        {
            session.Saves.TakeBetweenSteps(runner, saves % 2 == 0 ? SaveMode.Background : SaveMode.Frozen);
            session.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: saves % 2 == 0));
            runner.RunBetweenSteps(session.Publishers.PublishBetweenSteps);
            while (session.View.TryTakeNext(out var publication))
            {
                session.View.Release(publication);
            }

            saves++;
            Thread.Yield();
        }

        runner.WaitUntilIdle();
        return (runner.HashState(), saves);
    }
}
