using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class PublicationHashTests
{
    // Two days of one minute steps, so that the hash is taken at both noons and both closes.
    private const long Steps = 2 * 1_440;

    [Fact]
    public void TheHashIsTheSameWithoutPublishingWithItAndWithARandomInterestOnEveryStep()
    {
        var without = Play(new PublishedGame(publishes: false));

        var published = new PublishedGame(publishes: true);
        var withPublication = Play(published, _ => Drain(published.Registry!.View));

        var watched = new PublishedGame(publishes: true);
        var view = watched.Registry!.View;
        var rolls = new CountedRolls("test.interest");
        var fullSnapshots = 0;
        var withRandomInterest = Play(watched, _ =>
        {
            SetRandomInterest(view, rolls);
            if (rolls.Below(4) == 0)
            {
                watched.Registry.PublishBetweenSteps();
            }

            while (view.TryTakeNext(out var publication))
            {
                fullSnapshots += publication.Shared<FullSnapshot>().Length;
                view.Release(publication);
            }
        });

        Assert.Equal(without, withPublication);
        Assert.Equal(without, withRandomInterest);
        Assert.True(watched.Layer.Built > 0);
        Assert.True(fullSnapshots > 0);
    }

    [Fact]
    public void TheHashDoesNotChangeWhenTheViewTakesAtRandomAndThePublicationsMerge()
    {
        var without = Play(new PublishedGame(publishes: false));
        var game = new PublishedGame(publishes: true);
        var view = game.Registry!.View;
        var rolls = new CountedRolls("test.consumption");
        var held = new Queue<StepPublication>();
        var merged = 0;

        var hashes = Play(game, _ =>
        {
            if (rolls.Below(16) != 0)
            {
                return;
            }

            // The view holds up to two, to interpolate, and may leave some of the ready ones for later.
            var wanted = rolls.Below(8);
            for (ulong taken = 0; taken < wanted && view.TryTakeNext(out var publication); taken++)
            {
                merged += publication.FirstStep < publication.Step ? 1 : 0;
                held.Enqueue(publication);
                while (held.Count > 2)
                {
                    view.Release(held.Dequeue());
                }
            }
        });

        Assert.Equal(without, hashes);
        Assert.True(merged > 0);
    }

    [Fact]
    public void TheInlineRunnerAndTheThreadedOneGiveTheSameHashWhilePublishing()
    {
        var inline = new PublishedGame(publishes: true);
        var inlineHashes = Play(inline, _ => Drain(inline.Registry!.View));
        var game = new PublishedGame(publishes: true);
        var view = game.Registry!.View;
        var rolls = new CountedRolls("test.threaded");

        using var runner = new ThreadedSimulationRunner(game.World);
        for (long upTo = 0; upTo < Steps;)
        {
            upTo = Math.Min(Steps, upTo + 1 + (long)rolls.Below(40));
            runner.Authorize(upTo);
            SetRandomInterest(view, rolls);
            Drain(view);
        }

        runner.WaitUntilIdle();

        var hashes = new List<ulong>();
        TakeHashes(runner, hashes);
        hashes.Add(runner.HashState());
        Assert.Equal(inlineHashes, hashes);
    }

    // The control of the others: if a publisher did write, these fakes would show it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APublisherThatDrawsOrCountsWouldChangeTheHash(bool onlyDraws)
    {
        var without = Play(new PublishedGame(publishes: false));
        PublishedGame? game = null;
        game = new PublishedGame(publishes: true, (in PublishContext context, PublicationWriter writer) =>
        {
            if (onlyDraws)
            {
                game!.State.Draw();
            }
            else
            {
                game!.State.Run(context.StepContext);
            }

            game.PublishState(in context, writer);
        });

        Assert.NotEqual(without, Play(game));
    }

    private static List<ulong> Play(PublishedGame game, Action<long>? betweenSteps = null)
    {
        var runner = new InlineSimulationRunner(game.World);
        var hashes = new List<ulong>();
        for (long step = 1; step <= Steps; step++)
        {
            runner.Authorize(step);
            TakeHashes(runner, hashes);
            betweenSteps?.Invoke(step);
        }

        hashes.Add(runner.HashState());
        return hashes;
    }

    private static void TakeHashes(ISimulationRunner runner, List<ulong> hashes)
    {
        while (runner.TryTakeResult(out var result))
        {
            if (result.Hash is { } hash)
            {
                hashes.Add(hash.Total);
            }
        }
    }

    private static void Drain(ISimulationView view)
    {
        while (view.TryTakeNext(out var publication))
        {
            view.Release(publication);
        }
    }

    private static void SetRandomInterest(ISimulationView view, CountedRolls rolls) =>
        view.SetInterest(new ViewInterest(
            rolls.Below(2) == 0 ? [PublishedGame.Soil] : [],
            NeedsFullSnapshot: rolls.Below(8) == 0));
}
