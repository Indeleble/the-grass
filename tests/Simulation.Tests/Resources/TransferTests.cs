using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>
/// Indivisible transfers between storage, transit, work and pile, with transport and works as fake emitters
/// (recursos-y-materiales 009).
/// </summary>
public class TransferTests
{
    private const string Hauler = "transport";

    private static readonly CommitGroupId GroupL = new(1);
    private static readonly CommitGroupId NoGroup = new(0);
    private static readonly StockFlowId Extracted = new("mining.extracted");
    private static readonly StockFlowId Consumed = new("works.consumed");
    private static readonly StockFlowId Recovered = new("works.recovered");
    private static readonly CellIndex C = new(12);

    private readonly Game _game = new();

    private ResourceSites Sites => _game.State.Sites;

    // CA-17d (a): reserved to transit, to a work and consumed.
    [Fact]
    public void Transfer_FromReservedToConsumed_KeepsEveryAccount()
    {
        var storage = Storage(5);
        Assert.True(Sites.TryReserve(storage, Stone, 2));

        var load = new SiteId(_game.Send(new PickUpResourceCommand(
            storage, Stone, 2, TransferSource.Reserved, NoGroup, KeepsHold: false)).ResultValue);

        Assert.Equal((3L, 0L, 3L, 2L), (Total, Reserved, Free, In(SiteKind.Transit)));

        var work = new SiteId(
            _game.Send(new DeliverResourceCommand(load, Stone, 2, TransferDestination.ToNewWork())).ResultValue);

        Assert.Equal((0L, 2L), (In(SiteKind.Transit), In(SiteKind.Work)));
        Assert.False(Sites.Exists(load));

        Assert.True(_game.Send(Leave(work, 2)).Applied);

        Assert.Equal((3L, 0L), (Total, In(SiteKind.Work)));
    }

    // CA-17d (b): the validation mode takes the reserved amount straight out.
    [Fact]
    public void Leave_FromAReservation_TakesTheReservedAmountAndNotTheFree()
    {
        var storage = Storage(5);
        Assert.True(Sites.TryReserve(storage, Stone, 2));

        Assert.True(_game.Send(Leave(storage, 2, NoGroup)).Applied);

        Assert.Equal((3L, 0L, 3L), (Total, Reserved, Free));
        Assert.Equal(ReservationRejections.NotThatMuch, _game.Send(Leave(storage, 1, NoGroup)).Reason);
        Assert.Equal(3, Total);
    }

    // CA-17e: what was not spent goes back; the exits do not change.
    [Fact]
    public void PickUp_FromACancelledWork_SendsWhatWasNotSpent()
    {
        var work = new SiteId(Deliver(Load(Storage(4), 4), TransferDestination.ToNewWork()));
        Assert.True(_game.Send(Leave(work, 1)).Applied);

        var back = Load(work, 3);

        Assert.Equal((0L, 3L), (In(SiteKind.Work), In(SiteKind.Transit)));
        var heap = Sites.Create(SiteKind.Storage);
        Deliver(back, TransferDestination.ToSite(heap));
        Assert.Equal(3, Total);
    }

    // CA-17c: 3 reserved by a consumer, 2 committed to L and 1 free travel and arrive as they were.
    [Fact]
    public void Emptying_AStorage_CarriesReservationsAndCommitmentsToTheOther()
    {
        var a = Storage(6);
        var b = Sites.Create(SiteKind.Storage);
        Assert.True(Sites.TryReserve(a, Stone, 3));
        Assert.True(Sites.TryCommit(a, Stone, GroupL, 2));

        var loads = new[]
        {
            PickUp(a, 3, TransferSource.Reserved, NoGroup),
            PickUp(a, 2, TransferSource.Committed, GroupL),
            PickUp(a, 1, TransferSource.Free, NoGroup),
        };

        Assert.Equal((0L, 6L), (Total, In(SiteKind.Transit)));
        Array.ForEach(loads, load => Deliver(load, TransferDestination.ToSite(b)));

        Assert.Equal((3L, 2L, 6L), (Sites.ReservedAt(b, Stone), Sites.CommittedAt(b, Stone, GroupL), Total));
        Assert.Equal(1, Free);
    }

    // CA-17h: cancelled or released on the way, they arrive free.
    [Fact]
    public void Cancel_AndRelease_DuringTheTrip_ArriveFree()
    {
        var a = Storage(5);
        var b = Sites.Create(SiteKind.Storage);
        Assert.True(Sites.TryReserve(a, Stone, 3));
        Assert.True(Sites.TryCommit(a, Stone, GroupL, 2));
        var reserved = PickUp(a, 3, TransferSource.Reserved, NoGroup);
        var committed = PickUp(a, 2, TransferSource.Committed, GroupL);

        Assert.True(_game.Send(new CancelReservationCommand(reserved, Stone, 3, NoGroup)).Applied);
        Assert.True(_game.Send(new ReleaseCommitmentCommand(committed, Stone, 2, GroupL)).Applied);
        Assert.Equal(5, In(SiteKind.Transit));
        Deliver(reserved, TransferDestination.ToSite(b));
        Deliver(committed, TransferDestination.ToSite(b));

        Assert.Equal((5L, 0L, 5L), (Total, Reserved, Free));
    }

    // CA-11c: what is recovered goes into the declared storage or into a pile.
    [Fact]
    public void Recovered_GoesIntoTheStorageOfItsOwnerOrIntoAPile()
    {
        var storage = Sites.Create(SiteKind.Storage);

        _game.Send(ResourceCommands.Entry(_game.Key(Recovered), storage, Lot(1)));
        _game.Send(ResourceCommands.LooseEntry(_game.Key(Recovered), C, Lot(1)));

        Assert.Equal((1L, 1L), (Total, In(SiteKind.Pile)));
    }

    // CA-18d and CA-18e: born on the way, with its commitment, and never as a pile or in the far storage.
    [Fact]
    public void EnterTransit_NewEarthForAFarHeap_TravelsCommitted()
    {
        var heap = Sites.Create(SiteKind.Storage);

        var load = new SiteId(_game.Send(
            TransferCommands.TransitEntry(_game.Key(Extracted), Lot(1), GroupL)).ResultValue);

        Assert.Equal((0L, 1L, 0L), (Total, In(SiteKind.Transit), In(SiteKind.Pile)));
        Deliver(load, TransferDestination.ToSite(heap));
        Assert.Equal((1L, 1L), (Total, Sites.CommittedAt(heap, Stone, GroupL)));
    }

    [Fact]
    public void PickUpAndDeliver_ThroughPiles_MovesThePile()
    {
        var pile = Sites.DropOnPile(C, Lot(4));

        var load = Load(pile, 4);
        Assert.Null(Sites.PileAt(C));
        Deliver(load, TransferDestination.ToPile(new CellIndex(13)));

        Assert.Equal((0L, 4L), (In(SiteKind.Transit), In(SiteKind.Pile)));
    }

    // CA-REC009-5: what cannot be done when it applies is rejected whole.
    [Fact]
    public void Transfer_ThatCannotBeDone_IsRejectedAndChangesNothing()
    {
        var storage = Storage(2);
        var load = PickUp(storage, 1, TransferSource.Free, NoGroup);
        var before = _game.Bytes();

        var rejected = new[]
        {
            _game.Send(Take(storage, 2, TransferSource.Free, NoGroup)),
            _game.Send(Take(storage, 1, TransferSource.Reserved, NoGroup)),
            _game.Send(Take(storage, 1, TransferSource.Committed, GroupL)),
            _game.Send(Take(load, 1, TransferSource.Free, NoGroup)),
            _game.Send(Take(new SiteId(99), 1, TransferSource.Free, NoGroup)),
            _game.Send(new DeliverResourceCommand(load, Stone, 2, TransferDestination.ToSite(storage))),
            _game.Send(new DeliverResourceCommand(storage, Stone, 1, TransferDestination.ToNewWork())),
            _game.Send(new DeliverResourceCommand(load, Stone, 1, TransferDestination.ToSite(new SiteId(99)))),
            _game.Send(new DeliverResourceCommand(load, Stone, 1, TransferDestination.ToSite(load))),
        };

        Assert.All(rejected, outcome => Assert.False(outcome.Applied));
        Assert.Equal(before, _game.Bytes());
    }

    [Fact]
    public void ExportThenImport_OfALoadWithAReservation_KeepsIt()
    {
        var storage = Storage(3);
        Assert.True(Sites.TryReserve(storage, Stone, 2));
        var load = PickUp(storage, 2, TransferSource.Reserved, NoGroup);
        var loaded = new ResourceState(_game.Catalogue);
        var context = new CatalogueLoadContext(_game.Catalogue);
        var writer = new CanonicalWriter();
        ((ISavableState)_game.State).ExportState(writer);

        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, context);
        loaded.RebuildDerived(context);

        Assert.Equal(2, loaded.Sites.ReservedAt(load, Stone));
    }

    private LotVariant Stone => Lot(1).Variant;

    private long Total => _game.State.Stock.Total(StockFilter.Create(_game.Catalogue, "stone"));

    private long Reserved => _game.State.Stock.Reserved(StockFilter.Create(_game.Catalogue, "stone"));

    private long Free => _game.State.Stock.Free(StockFilter.Create(_game.Catalogue, "stone"));

    private long In(SiteKind kind) => Sites.Ids.Where(site => Sites.KindOf(site) == kind)
        .Sum(site => Sites.LotsOf(site).Sum(lot => lot.Quantity));

    private Lot Lot(long quantity) =>
        TheGrass.Simulation.Resources.Lot.Create(_game.Catalogue, "stone", quantity);

    private SiteId Storage(long quantity)
    {
        var storage = Sites.Create(SiteKind.Storage);
        Sites.Deposit(storage, Lot(quantity));
        return storage;
    }

    private PickUpResourceCommand Take(SiteId from, long quantity, TransferSource source, CommitGroupId group) =>
        new(from, Stone, quantity, source, group, KeepsHold: true);

    private SiteId PickUp(SiteId from, long quantity, TransferSource source, CommitGroupId group)
    {
        var outcome = _game.Send(Take(from, quantity, source, group));
        Assert.True(outcome.Applied);
        return new SiteId(outcome.ResultValue);
    }

    private SiteId Load(SiteId from, long quantity) => PickUp(from, quantity, TransferSource.Free, NoGroup);

    private long Deliver(SiteId load, TransferDestination to)
    {
        var amount = Sites.LotsOf(load).Single().Quantity;
        var outcome = _game.Send(new DeliverResourceCommand(load, Stone, amount, to));
        Assert.True(outcome.Applied);
        return outcome.ResultValue;
    }

    private LeaveResourceCommand Leave(SiteId from, long quantity, CommitGroupId? reservation = null) =>
        new(_game.Key(Consumed), from, Stone, quantity, ReturnForm: null, reservation);

    private sealed class Game
    {
        private readonly CommandQueue _queue;
        private readonly StockFlowOwners _owners;
        private long _step;

        public Game()
        {
            State = new ResourceState(Catalogue);
            var types = new CommandTypeRegistry();
            var emitters = new EmitterTable([Hauler], []);
            _owners = new StockFlowOwners(emitters, Catalogue.IdOf);
            var ownership = new ResourceOwnership(_owners);
            ownership.Declare(Extracted, ResourceChangeKind.Extraction, Hauler);
            ownership.Declare(Consumed, ResourceChangeKind.Consumption, Hauler);
            ownership.Declare(Recovered, ResourceChangeKind.Recovery, Hauler);
            _owners.Close();
            var forms = new ContentTable<ReturnForm>(Array.Empty<ContentEntry<ReturnForm>>());
            var variants = new LotVariantCodec(Catalogue);
            var flows = new StockFlowCodec(_owners);
            ResourceCommands.Register(types, variants, flows, forms);
            ReservationCommands.Register(types, variants);
            TransferCommands.Register(types, variants, flows);
            _queue = new CommandQueue(types, emitters);
            ResourceCommands.Handle(_queue, State, ownership, forms);
            ReservationCommands.Handle(_queue, State.Sites);
            TransferCommands.Handle(_queue, State, ownership);
        }

        public ContentTable<ResourceDefinition> Catalogue { get; } = ResourceFixtures.Catalogue();

        public ResourceState State { get; }

        public StockFlowKey Key(StockFlowId flow) => _owners.KeyOf(flow);

        public CommandOutcome Send<TCommand>(TCommand command)
            where TCommand : struct, ICommand<ResourceState>
        {
            var ticket = _queue.SinkForSystem(Hauler).Emit(command);
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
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
