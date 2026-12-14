using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

/// <summary>Story tools 008: the player's orders go in from outside and what they gave comes out published.</summary>
public class PlayerOutcomePublisherTests
{
    private const string Publisher = "commands.player_outcomes";
    private const int EightHours = 8 * 3_600;
    private const int SixteenHours = 16 * 3_600;
    private const int StepsPerDay = 1_440;

    private static SetWorkdayCommand Accepted => new(1, EightHours, SixteenHours);

    // It does not start on a world step.
    private static SetWorkdayCommand Rejected => new(1, EightHours + 1, SixteenHours);

    // CA-H008-1
    [Fact]
    public void AnOrderGivenFromAnotherThread_IsSealedAndApplied()
    {
        var session = GameSession.Build(SessionFixture.Request());
        CommandTicket ticket = default;
        var view = new Thread(() => ticket = session.PlayerInbox.Submit(Accepted));
        view.Start();
        view.Join();

        SessionFixture.Run(session, 1);

        Assert.Equal(0, session.PlayerInbox.QueuedCount);
        var outcome = Assert.Single(Published(session));
        Assert.Equal(ticket, outcome.Ticket);
        Assert.True(outcome.Applied);
        Assert.Single(session.Commands.OrderLog.Orders);
    }

    // CA-H008-2
    [Fact]
    public void TheOutcomesOfAStep_ArePublishedInTheOrderTheyApplied()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var accepted = session.PlayerInbox.Submit(Accepted);
        var rejected = session.PlayerInbox.Submit(Rejected);

        SessionFixture.Run(session, 1);

        Assert.Equal(
            [
                new CommandOutcome(accepted, true, ReasonCode.None, 0),
                new CommandOutcome(rejected, false, WorkdayRejections.NotOnWorldStep, 0),
            ],
            Published(session));
    }

    // CA-H008-2
    [Fact]
    public void AStepWithoutOrders_PublishesNoneOfThePreviousOne()
    {
        var session = GameSession.Build(SessionFixture.Request());
        session.PlayerInbox.Submit(Accepted);
        SessionFixture.Run(session, 1);
        Published(session);

        SessionFixture.Run(session, 1);

        Assert.Empty(Published(session));
    }

    // CA-H008-3
    [Fact]
    public void WithdrawnOrdersAndThoseOfSystemsAndMods_AreNotPublished()
    {
        var session = GameSession.Build(SessionFixture.Request(mods: ScriptedMod.Loaded("test", _ => { })));
        var withdrawn = session.PlayerInbox.Submit(Accepted);
        Assert.True(session.PlayerInbox.TryWithdraw(withdrawn));

        // Only systems and mods may send this one. There is no storage, so both are applied and turned down.
        var fromOutside = new SetStorageAvailabilityCommand(new SiteId(1), true);
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(fromOutside);
        session.Commands.SinkForMod("test").Emit(fromOutside);

        SessionFixture.Run(session, 1);

        Assert.Equal(2, session.Rejections.Entries().Sum(entry => entry.Count));
        Assert.Empty(Published(session));
    }

    // CA-H008-4
    [Fact]
    public void ADay_HasTheSameHashWithAndWithoutThePublisher()
    {
        var without = new WithoutPublisher();

        Assert.Equal(PlayADay(new AsListed()), PlayADay(without));
        Assert.Equal(1, without.Removed);
    }

    // CA-H008-5
    [Fact]
    public void APausedGame_PublishesNoOutcomeAndKeepsTheOrderQueued()
    {
        var session = GameSession.Build(SessionFixture.Request());
        session.PlayerInbox.Submit(Accepted);
        SessionFixture.Run(session, 1);
        Published(session);
        session.PlayerInbox.Submit(Accepted);

        // What a paused game does: it publishes the last step again for a new interest.
        session.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Assert.True(session.Publishers.PublishBetweenSteps());

        Assert.Empty(Published(session));
        Assert.Equal(1, session.PlayerInbox.QueuedCount);
    }

    private static List<CommandOutcome> Published(GameSession session)
    {
        var outcomes = new List<CommandOutcome>();
        while (session.View.TryTakeNext(out var publication))
        {
            outcomes.AddRange(publication.Events<CommandOutcome>().ToArray());
            session.View.Release(publication);
        }

        return outcomes;
    }

    private static ulong PlayADay(IRegistrationOrder order)
    {
        var session = GameSession.Build(SessionFixture.Request(), order);
        session.PlayerInbox.Submit(Accepted);
        session.PlayerInbox.Submit(Rejected);
        SessionFixture.Run(session, StepsPerDay);
        return session.World.ComputeHash().Total;
    }

    private sealed class AsListed : IRegistrationOrder
    {
        public void Reorder<T>(List<T> items)
        {
        }
    }

    private sealed class WithoutPublisher : IRegistrationOrder
    {
        public int Removed { get; private set; }

        public void Reorder<T>(List<T> items) =>
            Removed += items.RemoveAll(item => item is IStatePublisher { PublisherId: Publisher });
    }
}
