using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

public class ReservationTests
{
    private const long Step = 40;

    private static readonly CommitGroupId GroupL = new(1);
    private static readonly CommitGroupId NoGroup = new(0);
    private static readonly string[] Systems = ["consumer.a", "consumer.b", "storage.owner"];

    private readonly ContentTable<ResourceDefinition> _catalogue = Catalogue();
    private readonly Game _game;

    public ReservationTests() => _game = new Game(_catalogue);

    private ResourceSites Sites => _game.State.Sites;

    private StockQueries Stock => _game.State.Stock;

    private StockFilter AnyStone => StockFilter.Create(_catalogue, "stone");

    private LotVariant Stone => Lot.Create(_catalogue, "stone", 1).Variant;

    [Fact]
    public void Variant_OfTwoLotsAlike_IsEqualOrdersTheSameAndKeepsItsDispersionCode()
    {
        var (first, second) = (Stone, Stone);

        Assert.True(typeof(LotVariant).IsValueType);
        Assert.Equal(first, second);
        Assert.Equal(0, first.CompareTo(second));
        Assert.Equal(first.ResourceId, first.GetHashCode());
    }

    // The default value has no vectors: comparing it must not fail (comandos 018).
    [Fact]
    public void Variant_Default_ComparesWithoutFailing()
    {
        LotVariant none = default!;

        Assert.Equal(0, none.CompareTo(none));
        Assert.True(none.CompareTo(Stone) <= 0);
        Assert.NotEqual(none, Lot.Create(_catalogue, "wood", 1).Variant);
    }

    [Theory]
    [InlineData(ReservationMode.AllOrNothing, 0, 7)]
    [InlineData(ReservationMode.Partial, 7, 0)]
    public void Reserve_MoreThanThereIs_GrantsByTheModeAndSaysHowMuch(
        ReservationMode mode, long granted, long stillReservable)
    {
        var storage = Storage(7);

        var outcome = _game.Send("consumer.a", new ReserveCommand(storage, Stone, 8, mode, NoGroup));

        Assert.True(outcome.Applied);
        Assert.Equal(granted, outcome.ResultValue);
        Assert.Equal(stillReservable, Stock.Reservable(AnyStone));
    }

    [Theory]
    [InlineData("consumer.a", "consumer.b")]
    [InlineData("consumer.b", "consumer.a")]
    public void Reserve_TwoInTheSameStep_AreServedInTheOrderOfTheQueue(string first, string second)
    {
        var hashes = Enumerable.Range(0, 2).Select(_ =>
        {
            var game = new Game(_catalogue);
            var storage = game.State.Sites.Create(SiteKind.Storage);
            game.State.Sites.Deposit(storage, Lot.Create(_catalogue, "stone", 7));
            var ask = new ReserveCommand(storage, Stone, 5, ReservationMode.AllOrNothing, NoGroup);

            // Sent in the reverse of the order they apply in: what counts is the key, not the arrival.
            var late = game.Sink(string.CompareOrdinal(first, second) < 0 ? second : first).Emit(ask);
            var early = game.Sink(string.CompareOrdinal(first, second) < 0 ? first : second).Emit(ask);
            game.Queue.ApplyPending(Step);

            Assert.Equal(5, game.OutcomeOf(early).ResultValue);
            Assert.Equal(0, game.OutcomeOf(late).ResultValue);
            Assert.Equal(2, game.State.Stock.Reservable(AnyStone));
            return game.Bytes();
        }).ToArray();

        Assert.Equal(hashes[0], hashes[1]);
    }

    [Fact]
    public void Cancel_AReservation_ReturnsItToFreeInTheSameStorage()
    {
        var a = Storage(5);
        var b = Storage(5);
        _game.Send("consumer.a", new ReserveCommand(a, Stone, 3, ReservationMode.AllOrNothing, NoGroup));

        var outcome = _game.Send("consumer.a", new CancelReservationCommand(a, Stone, 3, NoGroup));

        Assert.True(outcome.Applied);
        Assert.Equal(0, Sites.ReservedAt(a, Stone));
        Assert.Equal(0, Sites.ReservedAt(b, Stone));
        Assert.Equal(10, Stock.Free(AnyStone));
    }

    [Fact]
    public void Cancel_AReservationTakenFromACommitment_ReturnsItToThatCommitment()
    {
        var storage = Storage(2);
        Sites.TryCommit(storage, Stone, GroupL, 2);
        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 2, ReservationMode.AllOrNothing, GroupL));

        _game.Send("consumer.a", new CancelReservationCommand(storage, Stone, 2, GroupL));

        Assert.Equal(2, Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(0, Sites.ReservedAt(storage, Stone));
        Assert.Equal(0, Stock.Free(AnyStone));
    }

    [Theory]
    [InlineData("consumer.a", "consumer.b")]
    [InlineData("consumer.b", "consumer.a")]
    public void Reserve_OfItsOwnCommitment_NeverPassesThroughFree(string owner, string stranger)
    {
        var storage = Storage(2);
        Sites.TryCommit(storage, Stone, GroupL, 2);

        var own = _game.Sink(owner)
            .Emit(new ReserveCommand(storage, Stone, 2, ReservationMode.AllOrNothing, GroupL));
        var other = _game.Sink(stranger)
            .Emit(new ReserveCommand(storage, Stone, 2, ReservationMode.Partial, NoGroup));
        _game.Queue.ApplyPending(Step);

        Assert.Equal(2, _game.OutcomeOf(own).ResultValue);
        Assert.Equal(0, _game.OutcomeOf(other).ResultValue);
        Assert.Equal(0, Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(2, Sites.ReservedAt(storage, Stone));
        Assert.Equal(0, Stock.Free(AnyStone));
    }

    [Fact]
    public void Reserve_ForAGroup_TakesItsCommitmentFirst_AndACancelGivesBackBothParts()
    {
        var storage = Storage(5);
        Sites.TryCommit(storage, Stone, GroupL, 2);

        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 4, ReservationMode.AllOrNothing, GroupL));

        Assert.Equal(0, Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(1, Stock.Free(AnyStone));
        _game.Send("consumer.a", new CancelReservationCommand(storage, Stone, 4, GroupL));
        Assert.Equal(2, Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(3, Stock.Free(AnyStone));
        Assert.Equal(0, Stock.Reserved(AnyStone));
    }

    [Fact]
    public void ReleaseCommitment_MakesItFree_AndTheStockDoesNotChange()
    {
        var storage = Storage(5);
        Sites.TryCommit(storage, Stone, GroupL, 3);

        var outcome = _game.Send("storage.owner", new ReleaseCommitmentCommand(storage, Stone, 2, GroupL));

        Assert.True(outcome.Applied);
        Assert.Equal(1, Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(4, Stock.Free(AnyStone));
        Assert.Equal(5, Stock.Total(AnyStone));
    }

    [Fact]
    public void SetStorageAvailability_Unavailable_LeavesNothingReservableAndTheReservationsAsTheyWere()
    {
        var storage = Storage(3);
        Sites.TryCommit(storage, Stone, GroupL, 2);
        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 1, ReservationMode.AllOrNothing, NoGroup));
        Assert.Equal(2, Stock.Reservable(AnyStone, GroupL));

        var outcome = _game.Send("storage.owner", new SetStorageAvailabilityCommand(storage, IsAvailable: false));

        Assert.True(outcome.Applied);
        Assert.Equal(0, Stock.Reservable(AnyStone, GroupL));
        Assert.Equal(1, Sites.ReservedAt(storage, Stone));
    }

    [Fact]
    public void Reserve_OnAnUnavailableStorage_IsRejected()
    {
        var storage = Storage(7);
        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 2, ReservationMode.AllOrNothing, NoGroup));
        Sites.SetAvailable(storage, false);

        var outcome = _game.Send(
            "consumer.b", new ReserveCommand(storage, Stone, 1, ReservationMode.Partial, NoGroup));

        Assert.False(outcome.Applied);
        Assert.Equal(ReservationRejections.StorageUnavailable, outcome.Reason);
        Assert.Equal(2, Sites.ReservedAt(storage, Stone));
    }

    [Fact]
    public void Commands_OnWhatIsNotAStorage_AreRejected()
    {
        var pile = Sites.CreateOfKind(SiteKind.Pile);
        Sites.Deposit(pile, Lot.Create(_catalogue, "stone", 3));
        var missing = new SiteId(99);

        var onPile = _game.Send(
            "consumer.a", new ReserveCommand(pile, Stone, 1, ReservationMode.Partial, NoGroup));
        var onNothing = _game.Send(
            "consumer.a", new ReserveCommand(missing, Stone, 1, ReservationMode.Partial, NoGroup));
        var availability = _game.Send("storage.owner", new SetStorageAvailabilityCommand(missing, false));

        Assert.All(
            [onPile, onNothing, availability],
            outcome => Assert.Equal(ReservationRejections.NotAStorage, outcome.Reason));
    }

    [Fact]
    public void CancelAndRelease_OfMoreThanThereIs_AreRejectedAndNothingChanges()
    {
        var storage = Storage(5);
        Sites.TryCommit(storage, Stone, GroupL, 1);
        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 2, ReservationMode.AllOrNothing, NoGroup));
        var before = _game.Bytes();

        var cancel = _game.Send("consumer.a", new CancelReservationCommand(storage, Stone, 3, NoGroup));
        var release = _game.Send("storage.owner", new ReleaseCommitmentCommand(storage, Stone, 2, GroupL));

        Assert.Equal(ReservationRejections.NotThatMuch, cancel.Reason);
        Assert.Equal(ReservationRejections.NotThatMuch, release.Reason);
        Assert.Equal(before, _game.Bytes());
    }

    [Fact]
    public void Reservations_AreSavedAndCanBeCancelledAfterALoad()
    {
        var storage = Storage(5);
        Sites.TryCommit(storage, Stone, GroupL, 2);
        _game.Send("consumer.a", new ReserveCommand(storage, Stone, 3, ReservationMode.AllOrNothing, GroupL));
        var loaded = new Game(_catalogue);
        var context = new CatalogueLoadContext(_catalogue);

        loaded.State.ImportState(new CanonicalReader(_game.Bytes()), loaded.State.StateVersion, context);
        loaded.State.RebuildDerived(context);

        Assert.Equal(_game.Bytes(), loaded.Bytes());
        loaded.Send("consumer.a", new CancelReservationCommand(storage, Stone, 3, GroupL));
        Assert.Equal(2, loaded.State.Sites.CommittedAt(storage, Stone, GroupL));
        Assert.Equal(3, loaded.State.Stock.Free(AnyStone));
    }

    [Fact]
    public void Emit_AMalformedCommand_Throws()
    {
        var storage = Storage(5);
        var sink = _game.Sink("consumer.a");

        Assert.Throws<ArgumentException>(
            () => sink.Emit(new ReserveCommand(storage, Stone, 0, ReservationMode.Partial, NoGroup)));
        Assert.Throws<ArgumentException>(
            () => sink.Emit(new ReserveCommand(storage, default!, 1, ReservationMode.Partial, NoGroup)));
        Assert.Throws<ArgumentException>(() => sink.Emit(new ReserveCommand(storage, Stone, 1, default, NoGroup)));
        Assert.Throws<ArgumentException>(
            () => sink.Emit(new ReleaseCommitmentCommand(storage, Stone, 1, NoGroup)));
    }

    private SiteId Storage(long quantity)
    {
        var storage = Sites.Create(SiteKind.Storage);
        Sites.Deposit(storage, Lot.Create(_catalogue, "stone", quantity));
        return storage;
    }

    /// <summary>The resources of a game behind its command queue.</summary>
    private sealed class Game
    {
        private long _step = Step;

        public Game(IContentTable<ResourceDefinition> catalogue)
        {
            State = new ResourceState(catalogue);
            var types = new CommandTypeRegistry();
            ReservationCommands.Register(types, new LotVariantCodec(catalogue));
            Queue = new CommandQueue(types, new EmitterTable(Systems, []));
            ReservationCommands.Handle(Queue, State.Sites);
        }

        public ResourceState State { get; }

        public CommandQueue Queue { get; }

        public ICommandSink Sink(string system) => Queue.SinkForSystem(system);

        public CommandOutcome Send<TCommand>(string system, TCommand command)
            where TCommand : struct
        {
            var ticket = Sink(system).Emit(command);
            Queue.ApplyPending(++_step);
            return OutcomeOf(ticket);
        }

        public CommandOutcome OutcomeOf(CommandTicket ticket)
        {
            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public byte[] Bytes()
        {
            var writer = new CanonicalWriter();
            State.WriteState(writer);
            return writer.WrittenBytes.ToArray();
        }
    }
}
