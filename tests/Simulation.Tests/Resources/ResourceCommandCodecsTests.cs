using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Commands.CommandCodecChecks;

namespace TheGrass.Simulation.Tests.Resources;

// Layout. Variant: resource text id; count, (attribute text id, value text id) of each discrete attribute; count,
// text id of each continuous attribute carried. Flow: its text id, "" for no type. Sums: count, int128 each.
// enter: flow, site, variant, quantity, sums. enter_loose: flow, cell, variant, quantity, sums. leave: flow, site,
// variant, quantity, has form [form text id], has reservation [group]. reserve: site, variant, quantity, mode (byte),
// group. cancel_reservation and release_commitment: site, variant, quantity, group. set_storage_availability: site,
// available. pick_up: from, variant, quantity, source (byte), group, keeps hold. deliver: from, variant, quantity,
// destination kind (byte), site, cell. enter_transit: flow, variant, quantity, sums, group. remove_storage: storage,
// count, cells. Sites and groups are int64, cells int32, quantities int64.
public class ResourceCommandCodecsTests
{
    private const int StateVersion = 1;
    private const string Excavated = "mining.excavated";
    private const string Vented = "needs.vented";

    private static readonly string[] BaseFlows = [Excavated, Vented];
    private static readonly string[] BaseForms = ["atmosphere", "terrain"];

    private readonly Game _game = new();

    // Discrete pairs as attribute, value, attribute, value...; then the continuous attributes. Earth has the discrete
    // soil and substrate, and the continuous organic_pct and ph.
    public static TheoryData<string[], string[]> VariantsThatDoNotFit => new()
    {
        { ["substrate", "silt"], [] },
        { ["substrate", "silt", "soil", "with"], [] },
        { ["soil", "with", "substrate", "silt", "ph", "with"], [] },
        { ["soil", "with", "substrate", "silt"], ["ph", "ph"] },
        { ["soil", "with", "substrate", "silt"], ["ph", "organic_pct"] },
        { ["soil", "with", "substrate", "silt"], ["soil"] },
    };

    // CA-MON002-1
    [Fact]
    public void WriteThenRead_Enter_GivesAnEqualCommand()
    {
        AssertSameEnter(_game.EnterEarth(), RoundTrip(_game.Codecs, _game.EnterEarth()));
        AssertSameEnter(_game.EnterStone(), RoundTrip(_game.Codecs, _game.EnterStone()));
    }

    // CA-MON002-1
    [Fact]
    public void WriteThenRead_EnterLoose_GivesAnEqualCommand()
    {
        var lot = _game.Earth();
        var command = ResourceCommands.LooseEntry(_game.Flow(Excavated), new CellIndex(int.MaxValue), lot);

        var read = RoundTrip(_game.Codecs, command);

        Assert.Equal(command with { Sums = default }, read with { Sums = default });
        Assert.Equal(command.Sums, read.Sums);
    }

    // CA-MON002-1: with and without a form and a reservation.
    [Fact]
    public void WriteThenRead_Leave_GivesAnEqualCommand()
    {
        var stone = _game.Stone().Variant;
        var withBoth = new LeaveResourceCommand(
            _game.Flow(Vented), new SiteId(long.MaxValue), stone, long.MaxValue, _game.Form("terrain"),
            new CommitGroupId(long.MaxValue));
        var withNeither = new LeaveResourceCommand(_game.Flow(Excavated), new SiteId(1), stone, 1, null);
        var withoutFlow = new LeaveResourceCommand(default, new SiteId(1), stone, 1, null, new CommitGroupId(0));

        Assert.Equal(withBoth, RoundTrip(_game.Codecs, withBoth));
        Assert.Equal(withNeither, RoundTrip(_game.Codecs, withNeither));
        Assert.Equal(withoutFlow, RoundTrip(_game.Codecs, withoutFlow));
    }

    // CA-MON002-1
    [Theory]
    [InlineData(ReservationMode.AllOrNothing, 0L)]
    [InlineData(ReservationMode.Partial, long.MaxValue)]
    public void WriteThenRead_Reserve_GivesAnEqualCommand(ReservationMode mode, long group)
    {
        var command = new ReserveCommand(
            new SiteId(3), _game.Earth().Variant, 250, mode, new CommitGroupId(group));

        Assert.Equal(command, RoundTrip(_game.Codecs, command));
    }

    // CA-MON002-1
    [Fact]
    public void WriteThenRead_CancelAndRelease_GiveEqualCommands()
    {
        var cancel = new CancelReservationCommand(
            new SiteId(4), _game.Grain().Variant, long.MaxValue, new CommitGroupId(0));
        var release = new ReleaseCommitmentCommand(new SiteId(5), _game.Stone().Variant, 1, new CommitGroupId(9));

        Assert.Equal(cancel, RoundTrip(_game.Codecs, cancel));
        Assert.Equal(release, RoundTrip(_game.Codecs, release));
    }

    // CA-MON002-1
    [Theory]
    [InlineData(1L, true)]
    [InlineData(long.MaxValue, false)]
    public void WriteThenRead_SetStorageAvailability_GivesAnEqualCommand(long site, bool isAvailable)
    {
        var command = new SetStorageAvailabilityCommand(new SiteId(site), isAvailable);

        Assert.Equal(command, RoundTrip(_game.Codecs, command));
    }

    // CA-MON002-1
    [Theory]
    [InlineData(TransferSource.Free, 0L, false)]
    [InlineData(TransferSource.Reserved, 7L, true)]
    [InlineData(TransferSource.Committed, long.MaxValue, true)]
    public void WriteThenRead_PickUp_GivesAnEqualCommand(TransferSource source, long group, bool keepsHold)
    {
        var command = new PickUpResourceCommand(
            new SiteId(8), _game.Earth().Variant, 40, source, new CommitGroupId(group), keepsHold);

        Assert.Equal(command, RoundTrip(_game.Codecs, command));
    }

    // CA-MON002-1: a destination of each kind.
    [Fact]
    public void WriteThenRead_Deliver_GivesAnEqualCommandForEveryDestination()
    {
        foreach (var to in new[]
        {
            TransferDestination.ToSite(new SiteId(long.MaxValue)),
            TransferDestination.ToNewWork(),
            TransferDestination.ToPile(new CellIndex(int.MaxValue)),
        })
        {
            var command = new DeliverResourceCommand(new SiteId(2), _game.Grain().Variant, 3, to);

            Assert.Equal(command, RoundTrip(_game.Codecs, command));
        }
    }

    // CA-MON002-1
    [Theory]
    [InlineData(0L)]
    [InlineData(long.MaxValue)]
    public void WriteThenRead_EnterTransit_GivesAnEqualCommand(long group)
    {
        var command = TransferCommands.TransitEntry(_game.Flow(Excavated), _game.Earth(), new CommitGroupId(group));

        var read = RoundTrip(_game.Codecs, command);

        Assert.Equal(command with { Sums = default }, read with { Sums = default });
        Assert.Equal(command.Sums, read.Sums);
    }

    // CA-MON002-1: no cell, one and several.
    [Theory]
    [InlineData]
    [InlineData(0)]
    [InlineData(5, 0, int.MaxValue)]
    public void WriteThenRead_RemoveStorage_GivesTheSameCellsInOrder(params int[] cells)
    {
        var command = new RemoveStorageCommand(new SiteId(6), [.. cells.Select(cell => new CellIndex(cell))]);

        var read = RoundTrip(_game.Codecs, command);

        Assert.Equal(command.Storage, read.Storage);
        Assert.Equal(command.Cells, read.Cells);
    }

    // CA-MON002-2 (TD-378): text ids, never load integers.
    [Fact]
    public void Write_AVariant_WritesTheTextIdsOfTheResourceAndItsAttributes() =>
        Assert.Equal(
            Framed("resources.reserve", 1, writer =>
            {
                writer.Write(3L);
                WriteEarth(writer);
                writer.Write(250L);
                writer.Write((byte)ReservationMode.Partial);
                writer.Write(0L);
            }),
            Bytes(_game.Codecs, new ReserveCommand(
                new SiteId(3), _game.Earth().Variant, 250, ReservationMode.Partial, default)));

    // CA-MON002-2 (TD-378): another resource, flow and form first moves every load integer, and nothing else.
    [Fact]
    public void WriteThenRead_WithTheContentLoadedInAnotherOrder_GivesTheSameCommand()
    {
        var other = new Game(first: "aaa");
        Assert.NotEqual(_game.Earth().Variant.ResourceId, other.Earth().Variant.ResourceId);
        Assert.NotEqual(_game.Flow(Vented), other.Flow(Vented));
        Assert.NotEqual(_game.Form("terrain"), other.Form("terrain"));
        var written = _game.LeaveEarth();

        var read = Assert.IsType<LeaveResourceCommand>(other.Codecs.Read(new CanonicalReader(Bytes(_game.Codecs, written))));

        Assert.Equal(other.LeaveEarth(), read);
        Assert.Equal(Bytes(_game.Codecs, written), Bytes(other.Codecs, read));
    }

    // CA-MON002-3
    [Fact]
    public void Write_Enter_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.enter", 1, writer =>
            {
                writer.Write(Excavated);
                writer.Write(12L);
                WriteEarth(writer);
                writer.Write(400L);
                writer.WriteCount(1);
                writer.Write((Int128)6_500 * 400);
            }),
            Bytes(_game.Codecs, _game.EnterEarth()));

    // CA-MON002-3
    [Fact]
    public void Write_EnterLoose_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.enter_loose", 1, writer =>
            {
                writer.Write(Excavated);
                writer.Write(77);
                WriteStone(writer);
                writer.Write(9L);
                writer.WriteCount(0);
            }),
            Bytes(_game.Codecs, ResourceCommands.LooseEntry(_game.Flow(Excavated), new CellIndex(77), _game.Stone())));

    // CA-MON002-3
    [Fact]
    public void Write_Leave_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.leave", 1, writer =>
            {
                writer.Write(Vented);
                writer.Write(12L);
                WriteEarth(writer);
                writer.Write(30L);
                writer.Write(true);
                writer.Write("terrain");
                writer.Write(true);
                writer.Write(4L);
            }),
            Bytes(_game.Codecs, _game.LeaveEarth()));

    // CA-MON002-3
    [Fact]
    public void Write_CancelReservation_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.cancel_reservation", 1, writer =>
            {
                writer.Write(5L);
                WriteStone(writer);
                writer.Write(2L);
                writer.Write(6L);
            }),
            Bytes(_game.Codecs, new CancelReservationCommand(
                new SiteId(5), _game.Stone().Variant, 2, new CommitGroupId(6))));

    // CA-MON002-3
    [Fact]
    public void Write_ReleaseCommitment_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.release_commitment", 1, writer =>
            {
                writer.Write(5L);
                WriteStone(writer);
                writer.Write(2L);
                writer.Write(6L);
            }),
            Bytes(_game.Codecs, new ReleaseCommitmentCommand(
                new SiteId(5), _game.Stone().Variant, 2, new CommitGroupId(6))));

    // CA-MON002-3
    [Fact]
    public void Write_SetStorageAvailability_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.set_storage_availability", 1, "0500000000000000" + "01"),
            Bytes(_game.Codecs, new SetStorageAvailabilityCommand(new SiteId(5), true)));

    // CA-MON002-3
    [Fact]
    public void Write_PickUp_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.pick_up", 1, writer =>
            {
                writer.Write(8L);
                WriteStone(writer);
                writer.Write(40L);
                writer.Write((byte)TransferSource.Committed);
                writer.Write(3L);
                writer.Write(true);
            }),
            Bytes(_game.Codecs, new PickUpResourceCommand(
                new SiteId(8), _game.Stone().Variant, 40, TransferSource.Committed, new CommitGroupId(3), true)));

    // CA-MON002-3
    [Fact]
    public void Write_Deliver_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.deliver", 1, writer =>
            {
                writer.Write(8L);
                WriteStone(writer);
                writer.Write(40L);
                writer.Write((byte)TransferDestinationKind.Pile);
                writer.Write(0L);
                writer.Write(21);
            }),
            Bytes(_game.Codecs, new DeliverResourceCommand(
                new SiteId(8), _game.Stone().Variant, 40, TransferDestination.ToPile(new CellIndex(21)))));

    // CA-MON002-3
    [Fact]
    public void Write_EnterTransit_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.enter_transit", 1, writer =>
            {
                writer.Write(Excavated);
                WriteStone(writer);
                writer.Write(9L);
                writer.WriteCount(0);
                writer.Write(2L);
            }),
            Bytes(_game.Codecs, TransferCommands.TransitEntry(
                _game.Flow(Excavated), _game.Stone(), new CommitGroupId(2))));

    // CA-MON002-3
    [Fact]
    public void Write_RemoveStorage_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("resources.remove_storage", 1, "0600000000000000" + "02000000" + "05000000" + "00000000"),
            Bytes(_game.Codecs, new RemoveStorageCommand(new SiteId(6), [new CellIndex(5), new CellIndex(0)])));

    // CA-MON002-4: an unknown text id of a resource, an attribute, a value, a flow or a form.
    [Theory]
    [InlineData("marble", "substrate", "silt", Excavated, "terrain")]
    [InlineData("earth", "texture", "silt", Excavated, "terrain")]
    [InlineData("earth", "substrate", "sand", Excavated, "terrain")]
    [InlineData("earth", "substrate", "silt", "mining.dreamt", "terrain")]
    [InlineData("earth", "substrate", "silt", "not a flow", "terrain")]
    [InlineData("earth", "substrate", "silt", Excavated, "sky")]
    public void Read_AnUnknownTextId_IsInvalidData(
        string resource, string attribute, string value, string flow, string form) =>
        AssertInvalid(_game.Codecs, Framed("resources.leave", 1, writer =>
        {
            writer.Write(flow);
            writer.Write(12L);
            writer.Write(resource);
            writer.WriteCount(2);
            writer.Write(attribute);
            writer.Write(value);
            writer.Write("soil");
            writer.Write("with");
            writer.WriteCount(0);
            writer.Write(30L);
            writer.Write(true);
            writer.Write(form);
            writer.Write(false);
        }));

    // CA-MON002-4: discrete attributes missing, out of order or continuous; continuous ones repeated, out of order
    // or discrete.
    [Theory]
    [MemberData(nameof(VariantsThatDoNotFit))]
    public void Read_AVariantThatDoesNotFitItsResource_IsInvalidData(string[] discrete, string[] continuous) =>
        AssertInvalid(_game.Codecs, Framed("resources.cancel_reservation", 1, writer =>
        {
            writer.Write(5L);
            writer.Write("earth");
            writer.WriteCount(discrete.Length / 2);
            Array.ForEach(discrete, writer.Write);
            writer.WriteCount(continuous.Length);
            Array.ForEach(continuous, writer.Write);
            writer.Write(2L);
            writer.Write(0L);
        }));

    // CA-MON002-4: the quantity of every command that carries one is above zero.
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Read_AQuantityNotAboveZero_IsInvalidData(long quantity) =>
        AssertInvalid(_game.Codecs, Framed("resources.release_commitment", 1, writer =>
        {
            writer.Write(5L);
            WriteStone(writer);
            writer.Write(quantity);
            writer.Write(6L);
        }));

    // CA-MON002-4: CellIndex would throw ArgumentOutOfRangeException (TD-314).
    [Fact]
    public void Read_ANegativeCell_IsInvalidData() =>
        AssertInvalid(
            _game.Codecs,
            Framed("resources.remove_storage", 1, "0600000000000000" + "01000000" + "FFFFFFFF"));

    // CA-MON002-4
    [Theory]
    [InlineData("resources.reserve", 0)]
    [InlineData("resources.reserve", 3)]
    [InlineData("resources.pick_up", 0)]
    [InlineData("resources.pick_up", 4)]
    [InlineData("resources.deliver", 0)]
    [InlineData("resources.deliver", 4)]
    public void Read_AKindThatDoesNotExist_IsInvalidData(string textId, byte kind) =>
        AssertInvalid(_game.Codecs, Framed(textId, 1, writer =>
        {
            writer.Write(8L);
            WriteStone(writer);
            writer.Write(40L);
            writer.Write(kind);
            writer.Write(0L);
            switch (textId)
            {
                case "resources.pick_up":
                    writer.Write(false);
                    break;
                case "resources.deliver":
                    writer.Write(0);
                    break;
            }
        }));

    // CA-MON002-4
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(int.MinValue)]
    public void Read_AnUnknownVersion_IsInvalidData(int version)
    {
        foreach (var bytes in _game.Samples())
        {
            var reader = new CanonicalReader(bytes);
            var textId = reader.ReadString();
            reader.ReadInt32();
            var fields = bytes[^(bytes.Length - (4 + System.Text.Encoding.UTF8.GetByteCount(textId) + 4))..];

            AssertInvalid(_game.Codecs, Framed(textId, version, Convert.ToHexString(fields)));
        }
    }

    // CA-MON002-4
    [Fact]
    public void Read_DataCutShortAnywhere_IsInvalidData()
    {
        foreach (var bytes in _game.Samples())
        {
            AssertEveryCutIsInvalid(_game.Codecs, bytes);
        }
    }

    // CA-MON002-4 (TD-314): never another exception.
    [Fact]
    public void Read_WithAnyByteSpoilt_GivesACommandOrInvalidData()
    {
        foreach (var bytes in _game.Samples())
        {
            AssertNoSpoiltByteThrowsOtherThanInvalidData(_game.Codecs, bytes);
        }
    }

    // Only a bug makes a command with a load integer that names nothing: writing it says so, it is not saved
    // as something else.
    [Fact]
    public void Write_ALoadIntegerThatNamesNothing_Throws()
    {
        var stone = _game.Stone().Variant;
        var commands = new object[]
        {
            new ReserveCommand(new SiteId(1), stone with { ResourceId = 99 }, 1, ReservationMode.Partial, default),
            new ReserveCommand(new SiteId(1), stone with { Discrete = [0] }, 1, ReservationMode.Partial, default),
            new ReserveCommand(new SiteId(1), _game.Earth().Variant with { Continuous = [2] }, 1, ReservationMode.Partial, default),
            new ReserveCommand(new SiteId(1), _game.Earth().Variant with { Continuous = [1, 0] }, 1, ReservationMode.Partial, default),
            new LeaveResourceCommand(new StockFlowKey(99), new SiteId(1), stone, 1, null),
            new LeaveResourceCommand(_game.Flow(Excavated), new SiteId(1), stone, 1, 99),
        };

        foreach (var command in commands)
        {
            Assert.Throws<InvalidOperationException>(() => _game.WriteBoxed(command));
        }
    }

    // CA-MON002-5
    [Fact]
    public void QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash()
    {
        var original = new Game();
        original.EmitOneOfEach();
        var loaded = new Game();

        loaded.Load(original.Exported());

        Assert.Equal(original.Hash(), loaded.Hash());
        Assert.Equal(original.Exported(), loaded.Exported());
        Assert.NotEqual(new Game().Hash(), loaded.Hash());
    }

    // earth, substrate silt, soil with, carrying ph.
    private static void WriteEarth(ICanonicalWriter writer)
    {
        writer.Write("earth");
        writer.WriteCount(2);
        writer.Write("soil");
        writer.Write("with");
        writer.Write("substrate");
        writer.Write("silt");
        writer.WriteCount(1);
        writer.Write("ph");
    }

    private static void WriteStone(ICanonicalWriter writer)
    {
        writer.Write("stone");
        writer.WriteCount(0);
        writer.WriteCount(0);
    }

    private static void AssertSameEnter(EnterResourceCommand expected, EnterResourceCommand actual)
    {
        Assert.Equal(expected with { Sums = default }, actual with { Sums = default });
        Assert.Equal(expected.Sums, actual.Sums);
    }

    /// <summary>
    /// A game with the resources of <see cref="ResourceFixtures"/>, two flows and two forms, plus a resource, a flow
    /// and a form named <paramref name="first"/> that go before all of them.
    /// </summary>
    internal sealed class Game
        : ICommandHandler<EnterResourceCommand>,
            ICommandHandler<EnterLooseResourceCommand>,
            ICommandHandler<LeaveResourceCommand>,
            ICommandHandler<ReserveCommand>,
            ICommandHandler<CancelReservationCommand>,
            ICommandHandler<ReleaseCommitmentCommand>,
            ICommandHandler<SetStorageAvailabilityCommand>,
            ICommandHandler<PickUpResourceCommand>,
            ICommandHandler<DeliverResourceCommand>,
            ICommandHandler<EnterTransitResourceCommand>,
            ICommandHandler<RemoveStorageCommand>
    {
        public const string System = "mining";
        public const string Mod = "mod_a";

        private readonly ContentTable<ResourceDefinition> _resources;
        private readonly StockFlowOwners _flows;
        private readonly ContentTable<ReturnForm> _forms;

        public Game(string? first = null)
        {
            _resources = first is null ? ResourceFixtures.Catalogue() : ResourceFixtures.Catalogue(first);
            var emitters = new EmitterTable([System], [Mod]);
            _flows = new StockFlowOwners(emitters, _resources.IdOf);
            foreach (var flow in BaseFlows.Concat(first is null ? [] : [$"{first}.{first}"]))
            {
                _flows.DeclareForEveryResource(new StockFlowId(flow), System);
            }

            _flows.Close();
            _forms = new ContentTable<ReturnForm>(BaseForms
                .Concat(first is null ? [] : [first])
                .Select(id => new ContentEntry<ReturnForm>(id, new ReturnForm(), "base")));

            var variants = new LotVariantCodec(_resources);
            var flows = new StockFlowCodec(_flows);
            var types = Types = new CommandTypeRegistry();
            ResourceCommands.Register(types, variants, flows, _forms);
            ReservationCommands.Register(types, variants);
            TransferCommands.Register(types, variants, flows);
            types.Close();

            Codecs = new CommandCodecs(types);
            ResourceCommandCodecs.AddTo(Codecs, variants, flows, _forms);
            ReservationCommandCodecs.AddTo(Codecs, variants);
            TransferCommandCodecs.AddTo(Codecs, variants, flows);

            Queue = new CommandQueue(types, emitters);
            RegisterHandlers();
            State = new CommandQueueState(Queue, Codecs);
        }

        public CommandTypeRegistry Types { get; }

        public CommandCodecs Codecs { get; }

        public CommandQueue Queue { get; }

        public CommandQueueState State { get; }

        public StockFlowKey Flow(string textId) => _flows.KeyOf(new StockFlowId(textId));

        public int Form(string textId) => _forms.IdOf(textId);

        public Lot Earth() => Lot.Create(
            _resources, "earth", 400, [("substrate", "silt"), ("soil", "with")], [("ph", 6_500)]);

        public Lot Grain() => Lot.Create(_resources, "grain", 10, continuous: [("quality", 7_000)]);

        public Lot Stone() => Lot.Create(_resources, "stone", 9);

        public EnterResourceCommand EnterEarth() => ResourceCommands.Entry(Flow(Excavated), new SiteId(12), Earth());

        public EnterResourceCommand EnterStone() =>
            ResourceCommands.Entry(default, new SiteId(long.MaxValue), Stone());

        public LeaveResourceCommand LeaveEarth() => new(
            Flow(Vented), new SiteId(12), Earth().Variant, 30, Form("terrain"), new CommitGroupId(4));

        /// <summary>The bytes of one command of each type.</summary>
        public byte[][] Samples() =>
        [
            Bytes(Codecs, EnterEarth()),
            Bytes(Codecs, ResourceCommands.LooseEntry(Flow(Excavated), new CellIndex(3), Grain())),
            Bytes(Codecs, LeaveEarth()),
            Bytes(Codecs, new ReserveCommand(new SiteId(3), Earth().Variant, 250, ReservationMode.Partial, default)),
            Bytes(Codecs, new CancelReservationCommand(new SiteId(5), Stone().Variant, 2, new CommitGroupId(6))),
            Bytes(Codecs, new ReleaseCommitmentCommand(new SiteId(5), Grain().Variant, 2, new CommitGroupId(6))),
            Bytes(Codecs, new SetStorageAvailabilityCommand(new SiteId(5), true)),
            Bytes(Codecs, new PickUpResourceCommand(
                new SiteId(8), Earth().Variant, 40, TransferSource.Reserved, new CommitGroupId(3), true)),
            Bytes(Codecs, new DeliverResourceCommand(
                new SiteId(8), Stone().Variant, 40, TransferDestination.ToSite(new SiteId(2)))),
            Bytes(Codecs, TransferCommands.TransitEntry(Flow(Vented), Earth(), new CommitGroupId(2))),
            Bytes(Codecs, new RemoveStorageCommand(new SiteId(6), [new CellIndex(5), new CellIndex(0)])),
        ];

        public void EmitOneOfEach()
        {
            var sink = Queue.SinkForSystem(System);
            sink.Emit(EnterEarth());
            sink.Emit(ResourceCommands.LooseEntry(Flow(Excavated), new CellIndex(3), Grain()));
            sink.Emit(LeaveEarth());
            sink.Emit(new ReserveCommand(new SiteId(3), Earth().Variant, 250, ReservationMode.Partial, default));
            sink.Emit(new CancelReservationCommand(new SiteId(5), Stone().Variant, 2, new CommitGroupId(6)));
            sink.Emit(new ReleaseCommitmentCommand(new SiteId(5), Grain().Variant, 2, new CommitGroupId(6)));
            sink.Emit(new SetStorageAvailabilityCommand(new SiteId(5), false));
            sink.Emit(new PickUpResourceCommand(
                new SiteId(8), Earth().Variant, 40, TransferSource.Reserved, new CommitGroupId(3), true));
            sink.Emit(new DeliverResourceCommand(new SiteId(8), Stone().Variant, 40, TransferDestination.ToNewWork()));
            sink.Emit(TransferCommands.TransitEntry(Flow(Vented), Earth(), new CommitGroupId(2)));
            sink.Emit(new RemoveStorageCommand(new SiteId(6), [new CellIndex(5), new CellIndex(0)]));
        }

        public void WriteBoxed(object command)
        {
            var writer = new CanonicalWriter();
            switch (command)
            {
                case ReserveCommand reserve:
                    Codecs.Write(reserve, writer);
                    break;
                case LeaveResourceCommand leave:
                    Codecs.Write(leave, writer);
                    break;
                default:
                    throw new ArgumentException("Not a command of these tests.", nameof(command));
            }
        }

        public byte[] Exported() => SavableStateRoundTrip.Exported(State);

        public ulong Hash() => new StateHasher([State]).Compute().Total;

        public void Load(byte[] saved) => SavableStateRoundTrip.Load(State, saved, StateVersion);

        public CommandResult Validate(in EnterResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in EnterResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in EnterLooseResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in EnterLooseResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in LeaveResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in LeaveResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in ReserveCommand command, in CommandContext context) => Accepted;

        public long Apply(in ReserveCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in CancelReservationCommand command, in CommandContext context) => Accepted;

        public long Apply(in CancelReservationCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in ReleaseCommitmentCommand command, in CommandContext context) => Accepted;

        public long Apply(in ReleaseCommitmentCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in SetStorageAvailabilityCommand command, in CommandContext context) => Accepted;

        public long Apply(in SetStorageAvailabilityCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in PickUpResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in PickUpResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in DeliverResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in DeliverResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in EnterTransitResourceCommand command, in CommandContext context) => Accepted;

        public long Apply(in EnterTransitResourceCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in RemoveStorageCommand command, in CommandContext context) => Accepted;

        public long Apply(in RemoveStorageCommand command, in CommandContext context) => 0;

        private static CommandResult Accepted => new(true, ReasonCode.None);

        private void RegisterHandlers()
        {
            Queue.RegisterHandler<EnterResourceCommand>(this);
            Queue.RegisterHandler<EnterLooseResourceCommand>(this);
            Queue.RegisterHandler<LeaveResourceCommand>(this);
            Queue.RegisterHandler<ReserveCommand>(this);
            Queue.RegisterHandler<CancelReservationCommand>(this);
            Queue.RegisterHandler<ReleaseCommitmentCommand>(this);
            Queue.RegisterHandler<SetStorageAvailabilityCommand>(this);
            Queue.RegisterHandler<PickUpResourceCommand>(this);
            Queue.RegisterHandler<DeliverResourceCommand>(this);
            Queue.RegisterHandler<EnterTransitResourceCommand>(this);
            Queue.RegisterHandler<RemoveStorageCommand>(this);
        }
    }
}
