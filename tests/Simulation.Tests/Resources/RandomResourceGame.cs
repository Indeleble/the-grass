using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>
/// A game of resources driven by commands drawn from a fixed seed: entries, exits, reservations and transfers over a
/// few storages, loads and piles.
/// </summary>
internal sealed class RandomResourceGame
{
    /// <summary>The kinds of command the run draws from.</summary>
    public const int Kinds = 11;

    private const string Emitter = "random";
    private const int Seed = 2_026;

    private static readonly CommitGroupId GroupL = new(1);
    private static readonly StockFlowId Initial = new("scenario.initial");
    private static readonly StockFlowId Extracted = new("mining.extracted");
    private static readonly StockFlowId Produced = new("processes.produced");
    private static readonly StockFlowId Recovered = new("works.recovered");
    private static readonly StockFlowId Consumed = new("works.consumed");

    private readonly Random _random = new(Seed);
    private readonly ContentTable<ResourceDefinition> _catalogue = ResourceFixtures.Catalogue();
    private readonly List<CommandTicket> _tickets = [];
    private readonly List<string> _kindsSent = [];

    private ResourceState _state;
    private CommandQueue _queue;
    private StockFlowOwners _owners;
    private long _step;

    private readonly Func<ContentTable<ResourceDefinition>, IResourceAudit> _newAudit;

    public RandomResourceGame(Func<ContentTable<ResourceDefinition>, IResourceAudit>? newAudit = null)
    {
        _newAudit = newAudit ?? (catalogue => new ConservationAudit(catalogue));
        _state = new ResourceState(_catalogue, _newAudit(_catalogue));
        (_queue, _owners) = Wire(_state);
        for (var i = 0; i < 4; i++)
        {
            Sites.Create(SiteKind.Storage);
        }
    }

    public IResourceAudit Audit => Sites.Audit;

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

    /// <summary>
    /// Goes on from what was saved: the state is exported, imported into a new one and wired again. The commands
    /// still to be drawn are the same as without it.
    /// </summary>
    public void SaveAndLoad()
    {
        var writer = new CanonicalWriter();
        ((ISavableState)_state).ExportState(writer);

        var loaded = new ResourceState(_catalogue, _newAudit(_catalogue));
        var context = new CatalogueLoadContext(_catalogue);
        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, context);
        loaded.RebuildDerived(context);
        _state = loaded;
        (_queue, _owners) = Wire(loaded);
    }

    public void Run(int commands, Action<long> atTheEndOfEachPhase)
    {
        for (var sent = 0; sent < commands;)
        {
            var inStep = Math.Min(commands - sent, _random.Next(1, 8));
            RunStep(inStep);
            sent += inStep;
            atTheEndOfEachPhase(_step - 1);
        }
    }

    public void RunSteps(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            RunStep(_random.Next(1, 8));
        }
    }

    private void RunStep(int commands)
    {
        _tickets.Clear();
        _kindsSent.Clear();
        for (var i = 0; i < commands; i++)
        {
            SendOne(_step);
        }

        _queue.ApplyPending(_step);
        NoteApplied();
        _step++;
    }

    private (CommandQueue Queue, StockFlowOwners Owners) Wire(ResourceState state)
    {
        var types = new CommandTypeRegistry();
        var emitters = new EmitterTable([Emitter], []);
        var owners = new StockFlowOwners(emitters, _catalogue.IdOf);
        var ownership = new ResourceOwnership(owners);
        ownership.Declare(Initial, ResourceChangeKind.Initial, Emitter);
        ownership.Declare(Extracted, ResourceChangeKind.Extraction, Emitter);
        ownership.Declare(Produced, ResourceChangeKind.Production, Emitter);
        ownership.Declare(Recovered, ResourceChangeKind.Recovery, Emitter);
        ownership.Declare(Consumed, ResourceChangeKind.Consumption, Emitter);
        owners.Close();
        var forms = new ContentTable<ReturnForm>(Array.Empty<ContentEntry<ReturnForm>>());
        var variants = new LotVariantCodec(_catalogue);
        var flows = new StockFlowCodec(owners);
        ResourceCommands.Register(types, variants, flows, forms);
        ReservationCommands.Register(types, variants);
        TransferCommands.Register(types, variants, flows);
        var queue = new CommandQueue(types, emitters);
        ResourceCommands.Handle(queue, state, ownership, forms);
        ReservationCommands.Handle(queue, state.Sites);
        TransferCommands.Handle(queue, state, ownership);
        return (queue, owners);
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
        var aim = new Aim(site, variant, amount, group);

        var kind = _random.Next(Kinds);
        if (kind < 4)
        {
            SendFlow(kind, step, aim);
        }
        else if (kind < 8)
        {
            SendHold(kind, aim);
        }
        else
        {
            SendTransfer(kind, aim, sites);
        }
    }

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
                Send("leave", new LeaveResourceCommand(Key(Consumed), aim.Site, aim.Variant, aim.Amount, null, from));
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
            Send("pick_up", new PickUpResourceCommand(aim.Site, aim.Variant, aim.Amount, source, GroupL, keeps));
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
            _ => Lot.Create(_catalogue, "earth", quantity, [("substrate", "silt"), ("soil", "without")]),
        };
    }

    private StockFlowKey Key(StockFlowId flow) => _owners.KeyOf(flow);

    private void Send<TCommand>(string kind, TCommand command)
        where TCommand : struct, ICommand<ResourceState>
    {
        _tickets.Add(_queue.SinkForSystem(Emitter).Emit(command));
        _kindsSent.Add(kind);
    }

    private readonly record struct Aim(SiteId Site, LotVariant Variant, long Amount, CommitGroupId Group);
}
