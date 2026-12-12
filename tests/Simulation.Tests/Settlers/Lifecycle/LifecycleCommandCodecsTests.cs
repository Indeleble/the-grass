using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Commands;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;
using static TheGrass.Simulation.Tests.Commands.CommandCodecChecks;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

// Fields, in this order: create_founder (age numerator, denominator); die (settler, cause code); give_birth (father,
// mother, counter numerator, denominator). Ids and ratio halves are int64, the cause an int32, all little-endian.
public class LifecycleCommandCodecsTests
{
    private const int StateVersion = 1;

    private readonly CommandCodecs _codecs = Codecs();

    public static TheoryData<long, long> Ages => new()
    {
        { 0, 1 },
        { 5, 2 },
        { 1, 3 },
        { long.MaxValue, 1 },
        { long.MaxValue, long.MaxValue - 1 },
    };

    // CA-MON001-1: age 0, ratios that are not whole and the largest values.
    [Theory]
    [MemberData(nameof(Ages))]
    public void WriteThenRead_CreateFounder_GivesAnEqualCommand(long numerator, long denominator)
    {
        var command = new CreateFounderCommand(new Ratio(numerator, denominator));

        Assert.Equal(command, RoundTrip(_codecs, command));
    }

    // CA-MON001-1
    [Theory]
    [InlineData(0L, 0)]
    [InlineData(1L, 1)]
    [InlineData(long.MaxValue, int.MaxValue)]
    [InlineData(long.MaxValue, int.MinValue)]
    public void WriteThenRead_Die_GivesAnEqualCommand(long settler, int cause)
    {
        var command = new DieCommand(Settler(settler), cause);

        Assert.Equal(command, RoundTrip(_codecs, command));
    }

    // CA-MON001-1
    [Theory]
    [InlineData(1L, 2L, 7L, 3L)]
    [InlineData(long.MaxValue, long.MaxValue - 1, long.MaxValue, 1L)]
    [InlineData(0L, 0L, 0L, 1L)]
    [InlineData(3L, 4L, long.MinValue, 1L)]
    [InlineData(3L, 4L, -5L, long.MaxValue)]
    public void WriteThenRead_GiveBirth_GivesAnEqualCommand(long father, long mother, long numerator, long denominator)
    {
        var command = new GiveBirthCommand(Settler(father), Settler(mother), new Ratio(numerator, denominator));

        Assert.Equal(command, RoundTrip(_codecs, command));
    }

    // CA-MON001-2
    [Fact]
    public void Write_CreateFounder_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("lifecycle.create_founder", 1, "0500000000000000" + "0200000000000000"),
            Bytes(_codecs, new CreateFounderCommand(new Ratio(10, 4))));

    // CA-MON001-2
    [Fact]
    public void Write_Die_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed("lifecycle.die", 1, "0700000000000000" + "03000000"),
            Bytes(_codecs, new DieCommand(new SettlerId(7), 3)));

    // CA-MON001-2
    [Fact]
    public void Write_GiveBirth_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed(
                "lifecycle.give_birth",
                1,
                "0200000000000000" + "0300000000000000" + "F9FFFFFFFFFFFFFF" + "0300000000000000"),
            Bytes(_codecs, new GiveBirthCommand(new SettlerId(2), new SettlerId(3), new Ratio(-7, 3))));

    // CA-MON001-3 (TD-314): the constructor would throw ArgumentOutOfRangeException.
    [Fact]
    public void Read_CreateFounderOfNegativeAge_IsInvalidData() =>
        AssertInvalid(_codecs, Framed("lifecycle.create_founder", 1, writer => WriteRatio(writer, -1, 2)));

    // CA-MON001-3: a denominator that is zero or negative, or a ratio that is not in lowest terms.
    [Theory]
    [InlineData(1L, 0L)]
    [InlineData(1L, -2L)]
    [InlineData(2L, 4L)]
    [InlineData(0L, 2L)]
    public void Read_CreateFounderOfACorruptRatio_IsInvalidData(long numerator, long denominator) =>
        AssertInvalid(
            _codecs, Framed("lifecycle.create_founder", 1, writer => WriteRatio(writer, numerator, denominator)));

    // CA-MON001-3
    [Theory]
    [InlineData(1L, 0L)]
    [InlineData(6L, 4L)]
    [InlineData(long.MinValue, -1L)]
    public void Read_GiveBirthOfACorruptCounter_IsInvalidData(long numerator, long denominator) =>
        AssertInvalid(_codecs, Framed("lifecycle.give_birth", 1, writer =>
        {
            writer.Write(1L);
            writer.Write(2L);
            WriteRatio(writer, numerator, denominator);
        }));

    // CA-MON001-3 (TD-314): a negative id would throw ArgumentOutOfRangeException from SettlerId.
    [Fact]
    public void Read_DieOfANegativeSettler_IsInvalidData() =>
        AssertInvalid(_codecs, Framed("lifecycle.die", 1, writer =>
        {
            writer.Write(-1L);
            writer.Write(1);
        }));

    // CA-MON001-3
    [Theory]
    [InlineData(-1L, 2L)]
    [InlineData(1L, long.MinValue)]
    public void Read_GiveBirthOfANegativeParent_IsInvalidData(long father, long mother) =>
        AssertInvalid(_codecs, Framed("lifecycle.give_birth", 1, writer =>
        {
            writer.Write(father);
            writer.Write(mother);
            WriteRatio(writer, 1, 1);
        }));

    // CA-MON001-3
    [Theory]
    [InlineData("lifecycle.create_founder")]
    [InlineData("lifecycle.die")]
    [InlineData("lifecycle.give_birth")]
    public void Read_AnUnknownVersion_IsInvalidData(string textId)
    {
        foreach (var version in new[] { 0, 2, int.MaxValue, int.MinValue })
        {
            AssertInvalid(_codecs, Framed(textId, version, writer => WriteRatio(writer, 1, 1)));
        }
    }

    // CA-MON001-3
    [Fact]
    public void Read_DataCutShortAnywhere_IsInvalidData()
    {
        foreach (var bytes in Samples())
        {
            AssertEveryCutIsInvalid(_codecs, bytes);
        }
    }

    // CA-MON001-3 (TD-314): never another exception.
    [Fact]
    public void Read_WithAnyByteSpoilt_GivesACommandOrInvalidData()
    {
        foreach (var bytes in Samples())
        {
            AssertNoSpoiltByteThrowsOtherThanInvalidData(_codecs, bytes);
        }
    }

    // CA-MON001-4: the four codecs, lifecycle and needs, in the queue of one game.
    [Fact]
    public void QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash()
    {
        var original = new Game();
        original.Busy();
        var loaded = new Game();

        loaded.Load(original.Exported());

        Assert.Equal(original.Hash(), loaded.Hash());
        Assert.Equal(original.Exported(), loaded.Exported());
        Assert.NotEqual(new Game().Hash(), loaded.Hash());
    }

    private static SettlerId Settler(long value) => value == 0 ? default : new SettlerId(value);

    private static void WriteRatio(ICanonicalWriter writer, long numerator, long denominator)
    {
        writer.Write(numerator);
        writer.Write(denominator);
    }

    private byte[][] Samples() =>
    [
        Bytes(_codecs, new CreateFounderCommand(new Ratio(5, 2))),
        Bytes(_codecs, new DieCommand(new SettlerId(7), 3)),
        Bytes(_codecs, new GiveBirthCommand(new SettlerId(2), new SettlerId(3), new Ratio(7, 3))),
    ];

    private static CommandTypeRegistry Types()
    {
        var types = new CommandTypeRegistry();
        types.Register<CreateFounderCommand, SettlerTable>(
            CreateFounderCommand.Declaration, (in CreateFounderCommand _) => null);
        types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
        types.Register<GiveBirthCommand, SettlerTable>(GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
        types.Register<SetWorkdayCommand, DayScheduleBook>(SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);
        types.Close();
        return types;
    }

    private static CommandCodecs Codecs() => Codecs(Types());

    private static CommandCodecs Codecs(CommandTypeRegistry types)
    {
        var codecs = new CommandCodecs(types);
        LifecycleCommandCodecs.AddTo(codecs);
        NeedsCommandCodecs.AddTo(codecs);
        return codecs;
    }

    private sealed class Game
        : ICommandHandler<CreateFounderCommand>,
            ICommandHandler<DieCommand>,
            ICommandHandler<GiveBirthCommand>,
            ICommandHandler<SetWorkdayCommand>
    {
        private const string System = "lifecycle";
        private const string Mod = "a_mod";

        public Game()
        {
            var types = Types();
            Queue = new CommandQueue(types, new EmitterTable([System], [Mod]));
            Queue.RegisterHandler<CreateFounderCommand>(this);
            Queue.RegisterHandler<DieCommand>(this);
            Queue.RegisterHandler<GiveBirthCommand>(this);
            Queue.RegisterHandler<SetWorkdayCommand>(this);
            State = new CommandQueueState(Queue, Codecs(types));
        }

        public CommandQueue Queue { get; }

        public CommandQueueState State { get; }

        public void Busy()
        {
            var system = Queue.SinkForSystem(System);
            system.Emit(new CreateFounderCommand(new Ratio(41, 2)));
            system.Emit(new DieCommand(new SettlerId(long.MaxValue), 2));
            system.Emit(new GiveBirthCommand(new SettlerId(4), new SettlerId(5), new Ratio(3_650, 3)));
            Queue.SinkForMod(Mod).Emit(new SetWorkdayCommand(9, 28_800, 61_200));
        }

        public byte[] Exported() => SavableStateRoundTrip.Exported(State);

        public ulong Hash() => new StateHasher([State]).Compute().Total;

        public void Load(byte[] saved) => SavableStateRoundTrip.Load(State, saved, StateVersion);

        public CommandResult Validate(in CreateFounderCommand command, in CommandContext context) => Accepted;

        public long Apply(in CreateFounderCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in DieCommand command, in CommandContext context) => Accepted;

        public long Apply(in DieCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in GiveBirthCommand command, in CommandContext context) => Accepted;

        public long Apply(in GiveBirthCommand command, in CommandContext context) => 0;

        public CommandResult Validate(in SetWorkdayCommand command, in CommandContext context) => Accepted;

        public long Apply(in SetWorkdayCommand command, in CommandContext context) => 0;

        private static CommandResult Accepted => new(true, ReasonCode.None);
    }
}
