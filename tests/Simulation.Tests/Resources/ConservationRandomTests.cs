using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The account of conservation (F4) over random commands (recursos-y-materiales 010).</summary>
public class ConservationRandomTests
{
    private const string System1 = "random";
    private const int Commands = 10_000;
    private const int Seed = 2_026;

    private static readonly CommitGroupId GroupL = new(1);
    private static readonly StockFlowId Initial = new("scenario.initial");
    private static readonly StockFlowId Extracted = new("mining.extracted");
    private static readonly StockFlowId Produced = new("processes.produced");
    private static readonly StockFlowId Recovered = new("works.recovered");
    private static readonly StockFlowId Consumed = new("works.consumed");

    // CA-12
    [Fact]
    public void RandomCommands_KeepTheAccountOfEveryResourceAndVariantAtTheEndOfEachPhase()
    {
        var game = new Game(audited: true);

        game.Run(Commands, step => Assert.Empty(game.Audit!.Check(game.Sites)));

        // Every kind of command has to have gone through at least once, or the account proves little.
        Assert.Equal(Game.Kinds, game.Applied.Count);
    }

    // CA-REC010-2
    [Fact]
    public void Check_AnAmountThatDidNotEnter_IsNamedByResourceVariantAndKind()
    {
        var game = new Game(audited: true);
        game.Run(200, _ => { });
        var lot = game.StoneLot(1);

        game.Sites.Deposit(game.Sites.Create(SiteKind.Storage), lot);

        Assert.Equal(
            new ConservationViolation(ConservationViolationKind.Balance, "stone", lot.Variant),
            Assert.Single(game.Audit!.Check(game.Sites)));
    }

    // CA-12, CA-REC010-2
    [Fact]
    public void Check_MoreSetAsideThanThereIs_IsNamedForTheStorageAndForTheTotals()
    {
        var game = new Game(audited: true);
        var lot = game.StoneLot(1);
        var storage = game.Sites.Ids[0];
        game.Sites.Deposit(storage, lot);
        game.Audit!.Entered(lot.Variant, 1);

        game.Sites.Reset(storage, Hold.None(lot.Variant).WithReserved(5));

        Assert.Equal(
            [
                new ConservationViolation(ConservationViolationKind.OverSetAside, "stone", lot.Variant),
                new ConservationViolation(ConservationViolationKind.StockRange, "stone", lot.Variant),
            ],
            game.Audit.Check(game.Sites));
    }

    // CA-REC010-3
    [Fact]
    public void Run_WithoutTheInstrumentation_GivesTheSameState()
    {
        var audited = new Game(audited: true);
        var plain = new Game(audited: false);

        audited.Run(2_000, _ => { });
        plain.Run(2_000, _ => { });

        Assert.Null(plain.Sites.Audit);
        Assert.Equal(audited.Bytes(), plain.Bytes());
    }

    private sealed class Game
    {
        // The kinds of command the run draws from.
        public const int Kinds = 11;

        private readonly Random _random = new(Seed);
        private readonly CommandQueue _queue;
        private readonly StockFlowOwners _owners;
        private readonly ContentTable<ResourceDefinition> _catalogue = ResourceFixtures.Catalogue();
        private readonly ResourceState _state;
        private readonly List<CommandTicket> _tickets = [];
        private readonly List<string> _kindsSent = [];

        public Game(bool audited)
        {
            _state = new ResourceState(_catalogue);
            Audit = audited ? new ConservationAudit(_catalogue) : null;
            Sites.Audit = Audit;
            var types = new CommandTypeRegistry();
            ResourceCommands.Register(types);
            ReservationCommands.Register(types);
            TransferCommands.Register(types);
            var emitters = new EmitterTable([System1], []);
            _queue = new CommandQueue(types, emitters);
            _owners = new StockFlowOwners(emitters, _catalogue.IdOf);
            var ownership = new ResourceOwnership(_owners);
            ownership.Declare(Initial, ResourceChangeKind.Initial, System1);
            ownership.Declare(Extracted, ResourceChangeKind.Extraction, System1);
            ownership.Declare(Produced, ResourceChangeKind.Production, System1);
            ownership.Declare(Recovered, ResourceChangeKind.Recovery, System1);
            ownership.Declare(Consumed, ResourceChangeKind.Consumption, System1);
            _owners.Close();
            ResourceCommands.Handle(
                _queue,
                _state,
                ownership,
                new ContentTable<ReturnForm>(Array.Empty<ContentEntry<ReturnForm>>()));
            ReservationCommands.Handle(_queue, Sites);
            TransferCommands.Handle(_queue, _state, ownership);
            for (var i = 0; i < 4; i++)
            {
                Sites.Create(SiteKind.Storage);
            }
        }

        public ConservationAudit? Audit { get; }

        public ResourceSites Sites => _state.Sites;

        /// <summary>The kinds of command that applied at least once.</summary>
        public HashSet<string> Applied { get; } = [];

        public Lot StoneLot(long quantity) => Lot.Create(_catalogue, "stone", quantity);

        public byte[] Bytes()
        {
            var writer = new CanonicalWriter();
            _state.WriteState(writer);
            return writer.WrittenBytes.ToArray();
        }

        public void Run(int commands, Action<long> atTheEndOfEachPhase)
        {
            var sent = 0;
            for (var step = 0L; sent < commands; step++)
            {
                _tickets.Clear();
                _kindsSent.Clear();
                var inStep = Math.Min(commands - sent, _random.Next(1, 8));
                for (var i = 0; i < inStep; i++, sent++)
                {
                    SendOne(step);
                }

                _queue.ApplyPending(step);
                NoteApplied();
                atTheEndOfEachPhase(step);
            }
        }

        private void NoteApplied()
        {
            for (var i = 0; i < _tickets.Count; i++)
            {
                if (_queue.Outcomes.TryGet(_tickets[i], out var outcome) && outcome.Applied)
                {
                    Applied.Add(_kindsSent[i]);
                }
            }
        }

        private void SendOne(long step)
        {
            var sites = Sites.Ids;
            var site = sites[_random.Next(sites.Count)];
            var lots = Sites.LotsOf(site);
            var variant = lots.Count > 0 ? lots[_random.Next(lots.Count)].Variant : NewLot().Variant;
            var amount = _random.Next(1, 5);
            var group = _random.Next(2) == 0 ? default : GroupL;

            var kind = _random.Next(Kinds);
            if (kind < 4)
            {
                SendFlow(kind, step, new Aim(site, variant, amount, group));
            }
            else if (kind < 8)
            {
                SendHold(kind, new Aim(site, variant, amount, group));
            }
            else
            {
                SendTransfer(kind, new Aim(site, variant, amount, group), sites);
            }
        }

        private readonly record struct Aim(SiteId Site, LotVariant Variant, long Amount, CommitGroupId Group);

        private void SendFlow(int kind, long step, Aim aim)
        {
            switch (kind)
            {
                case 0:
                    Send("enter", ResourceCommands.Entry(Key(EntryFlow(step)), aim.Site, NewLot()));
                    break;
                case 1:
                    var cell = new CellIndex(_random.Next(6));
                    Send("enter_loose", ResourceCommands.LooseEntry(Key(EntryFlow(step)), cell, NewLot()));
                    break;
                case 2:
                    Send("enter_transit", TransferCommands.TransitEntry(Key(EntryFlow(step)), NewLot(), aim.Group));
                    break;
                default:
                    var from = _random.Next(2) == 0 ? (CommitGroupId?)null : aim.Group;
                    Send(
                        "leave",
                        new LeaveResourceCommand(Key(Consumed), aim.Site, aim.Variant, aim.Amount, null, from));
                    break;
            }
        }

        private void SendHold(int kind, Aim aim)
        {
            var (site, variant, amount, group) = aim;
            switch (kind)
            {
                case 4:
                    var mode = _random.Next(2) == 0 ? ReservationMode.Partial : ReservationMode.AllOrNothing;
                    Send("reserve", new ReserveCommand(site, variant, amount, mode, group));
                    break;
                case 5:
                    Send("cancel", new CancelReservationCommand(site, variant, amount, group));
                    break;
                case 6:
                    Send("release", new ReleaseCommitmentCommand(site, variant, amount, GroupL));
                    break;
                default:
                    Send("availability", new SetStorageAvailabilityCommand(site, _random.Next(4) > 0));
                    break;
            }
        }

        private void SendTransfer(int kind, Aim aim, IReadOnlyList<SiteId> sites)
        {
            if (kind == 8)
            {
                var source = (TransferSource)_random.Next(1, 4);
                var keeps = _random.Next(2) == 0;
                Send(
                    "pick_up",
                    new PickUpResourceCommand(aim.Site, aim.Variant, aim.Amount, source, GroupL, keeps));
                return;
            }

            // The last kind delivers the whole load, so that loads do not pile up.
            Deliver(sites, kind == 9 ? aim.Amount : long.MaxValue);
        }

        private void Deliver(IReadOnlyList<SiteId> sites, long amount)
        {
            var loads = sites.Where(site => Sites.KindOf(site) == SiteKind.Transit).ToList();
            if (loads.Count == 0)
            {
                return;
            }

            var load = loads[_random.Next(loads.Count)];
            var lot = Sites.LotsOf(load)[0];
            var to = _random.Next(3) switch
            {
                0 => TransferDestination.ToPile(new CellIndex(_random.Next(6))),
                1 => TransferDestination.ToNewWork(),
                _ => TransferDestination.ToSite(sites[_random.Next(sites.Count)]),
            };
            var kind = amount == long.MaxValue ? "deliver_whole" : "deliver";
            Send(kind, new DeliverResourceCommand(load, lot.Variant, Math.Min(amount, lot.Quantity), to));
        }

        // What a game starts with only enters with its first step.
        private StockFlowId EntryFlow(long step)
        {
            if (step == 0)
            {
                return Initial;
            }

            return _random.Next(3) switch { 0 => Extracted, 1 => Produced, _ => Recovered };
        }

        private Lot NewLot()
        {
            var quantity = _random.Next(1, 10);
            return _random.Next(3) switch
            {
                0 => StoneLot(quantity),
                1 => Lot.Create(_catalogue, "grain", quantity, continuous: [("quality", _random.Next(10_000))]),
                _ => Lot.Create(
                    _catalogue, "earth", quantity, [("substrate", "silt"), ("soil", "without")]),
            };
        }

        private StockFlowKey Key(StockFlowId flow) => _owners.KeyOf(flow);

        private void Send<TCommand>(string kind, TCommand command)
            where TCommand : struct, ICommand<ResourceState>
        {
            _tickets.Add(_queue.SinkForSystem(System1).Emit(command));
            _kindsSent.Add(kind);
        }
    }
}
