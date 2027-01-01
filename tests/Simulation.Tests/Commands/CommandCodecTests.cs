using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandCodecTests
{
    private const int WorldStepSeconds = 60;

    private readonly CommandTypeRegistry _types = FakeTypes();
    private readonly CommandCodecs _codecs;

    public CommandCodecTests()
    {
        _codecs = new CommandCodecs(_types);
        _codecs.Add(new PlainCodec());
        _codecs.Add(new NamedCodec());
        _codecs.Add(new PlanCodec());
        _codecs.Add(new TransferCodec());
    }

    // CA-C013-1
    [Fact]
    public void WriteThenRead_EachFixedSizeType_GivesAnEqualCommand()
    {
        var plain = new Plain(1_234_567_890_123, -4, true);
        var named = new Named("well", 7);
        var transfer = new Transfer(59_999, new TripId(12), 30);

        Assert.Equal(plain, RoundTrip(plain));
        Assert.Equal(named, RoundTrip(named));
        Assert.Equal(transfer, RoundTrip(transfer));
    }

    // CA-C013-1: a type of variable size.
    [Theory]
    [InlineData()]
    [InlineData(3, 1, 2)]
    public void WriteThenRead_ATypeOfVariableSize_GivesTheSameElementsInOrder(params int[] cells)
    {
        var plan = new Plan([.. cells]);

        Assert.Equal(cells, RoundTrip(plan).Cells);
    }

    // ADR-0003 D11: the text id and the version go in front of the fields.
    [Fact]
    public void Write_ACommand_PutsItsTextIdAndVersionInFront()
    {
        var reader = new CanonicalReader(Bytes(new Named("well", 7)));

        Assert.Equal("test.named", reader.ReadString());
        Assert.Equal(2, reader.ReadInt32());
    }

    // CA-C013-1
    [Fact]
    public void Write_ARegisteredTypeWithoutACodec_ThrowsNamingIt()
    {
        var codecs = new CommandCodecs(_types);

        var error = Assert.Throws<InvalidOperationException>(
            () => codecs.Write(new Plain(1, 2, true), new CanonicalWriter()));

        Assert.Contains("test.plain", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_ASecondCodecForAType_IsRefused() =>
        Assert.Throws<InvalidOperationException>(() => _codecs.Add(new PlainCodec()));

    [Fact]
    public void Add_ACodecOfATypeThatIsNotRegistered_IsRefused() =>
        Assert.Throws<KeyNotFoundException>(() => new CommandCodecs(new CommandTypeRegistry()).Add(new PlainCodec()));

    // CA-C013-3
    [Fact]
    public void Read_AnUnknownTypeId_IsInvalidDataNamingIt()
    {
        var writer = new CanonicalWriter();
        writer.Write("test.gone");
        writer.Write(1);

        AssertInvalid(writer.WrittenBytes.ToArray(), "test.gone");
    }

    // CA-C013-3
    [Fact]
    public void Read_ARegisteredTypeWithoutACodec_IsInvalidDataNamingIt()
    {
        var bytes = Bytes(new Plain(1, 2, true));

        var error = Assert.Throws<InvalidDataException>(
            () => new CommandCodecs(_types).Read(new CanonicalReader(bytes)));

        Assert.Contains("test.plain", error.Message, StringComparison.Ordinal);
    }

    // CA-C013-3
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Read_AVersionThatIsNotSupported_IsInvalidDataNamingTheType(int version)
    {
        var writer = new CanonicalWriter();
        writer.Write("test.named");
        writer.Write(version);
        writer.Write("well");
        writer.Write((byte)7);

        AssertInvalid(writer.WrittenBytes.ToArray(), "test.named");
    }

    // CA-C013-3
    [Fact]
    public void Read_AnEarlierVersionThatIsSupported_IsRead()
    {
        var writer = new CanonicalWriter();
        writer.Write("test.named");
        writer.Write(1);
        writer.Write("well");

        var command = _codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(new Named("well", 0), command);
    }

    // CA-C013-3
    [Fact]
    public void Read_DataCutShortAnywhere_IsInvalidData()
    {
        var bytes = Bytes(new Plan([3, 1, 2]));

        for (var length = 0; length < bytes.Length; length++)
        {
            var cut = bytes[..length];
            Assert.Throws<InvalidDataException>(() => _codecs.Read(new CanonicalReader(cut)));
        }
    }

    // CA-C013-3
    [Fact]
    public void Read_DataCutShortAfterTheTypeId_NamesTheType()
    {
        var bytes = Bytes(new Plan([3, 1, 2]));

        AssertInvalid(bytes[..^1], "test.plan");
    }

    // CA-C013-3
    [Fact]
    public void Read_ANegativeNumberOfElements_IsInvalidDataNamingTheType()
    {
        var writer = new CanonicalWriter();
        writer.Write("test.plan");
        writer.Write(1);
        writer.Write(-1);

        AssertInvalid(writer.WrittenBytes.ToArray(), "test.plan");
    }

    // CA-C013-3
    [Fact]
    public void WriteThenRead_TheDefaultCommandOfEachTypeThatAllowsIt_GivesDefault()
    {
        Assert.Equal(default(Plain), RoundTrip(default(Plain)));
        Assert.Equal(default(Transfer), RoundTrip(default(Transfer)));
    }

    // CA-C013-3: the shape of these two forbids their default value.
    [Fact]
    public void CheckShape_TheDefaultCommandOfATypeThatForbidsIt_Throws()
    {
        Assert.Throws<ArgumentException>(() => _types.CheckShape(CommandOrigin.Player, default(Named)));
        Assert.Throws<ArgumentException>(() => _types.CheckShape(CommandOrigin.Player, default(Plan)));
    }

    // CA-C013-4
    [Fact]
    public void WriteThenReadOrderLog_GivesTheSameEntries()
    {
        LoggedOrder[] orders =
        [
            new LoggedOrder<Plain>(40, 1, new Plain(5, 6, false), new OrderResult(true, ReasonCode.None, 99)),
            new LoggedOrder<Named>(41, 2, new Named("well", 7), new OrderResult(false, new ReasonCode(3), 0)),
            new LoggedOrder<Transfer>(
                41, 3, new Transfer(10, new TripId(1), 2), new OrderResult(false, RejectionReasons.TripDiscarded, 0)),
        ];

        Assert.Equal(orders, ReadLog(LogBytes(orders)));
    }

    // TD-260: an array compares by reference, so the round trip of an order that carries one is compared by bytes.
    [Fact]
    public void WriteThenReadOrderLog_WithAnArray_GivesTheSameBytes()
    {
        var bytes = LogBytes(
            [new LoggedOrder<Plan>(40, 1, new Plan([3, 1, 2]), new OrderResult(true, ReasonCode.None, 0))]);

        Assert.Equal(bytes, LogBytes(ReadLog(bytes)));
    }

    [Fact]
    public void WriteThenReadOrderLog_Empty_GivesNoEntry() => Assert.Empty(ReadLog(LogBytes([])));

    [Fact]
    public void ReadOrderLog_CutShortAnywhere_IsInvalidData()
    {
        var bytes = LogBytes(
            [new LoggedOrder<Plain>(40, 1, new Plain(5, 6, false), new OrderResult(true, ReasonCode.None, 99))]);

        for (var length = 0; length < bytes.Length; length++)
        {
            var cut = bytes[..length];
            Assert.Throws<InvalidDataException>(() => ReadLog(cut));
        }
    }

    private static CommandTypeRegistry FakeTypes()
    {
        var types = new CommandTypeRegistry(WorldStepSeconds);
        types.Register<Plain, FakeOwner>(Declaration("test.plain", 1), (in Plain _) => null);
        types.Register<Named, FakeOwner>(
            Declaration("test.named", 2), (in Named named) => named.Label is null ? "no label" : null);
        types.Register<Plan, FakeOwner>(Declaration("test.plan", 1), (in Plan _) => null);
        types.Register<Transfer, FakeOwner>(Declaration("test.transfer", 1), (in Transfer _) => null);
        types.Close();
        return types;
    }

    private static CommandDeclaration Declaration(string textId, int version) =>
        new(textId, version, ApplyStage.General, [CommandOrigin.Player]);

    private byte[] Bytes<TCommand>(TCommand command)
        where TCommand : struct
    {
        var writer = new CanonicalWriter();
        _codecs.Write(in command, writer);
        return writer.WrittenBytes.ToArray();
    }

    private TCommand RoundTrip<TCommand>(TCommand command)
        where TCommand : struct
    {
        var bytes = Bytes(command);
        return Assert.IsType<TCommand>(_codecs.Read(new CanonicalReader(bytes)));
    }

    private byte[] LogBytes(IReadOnlyList<LoggedOrder> orders)
    {
        var writer = new CanonicalWriter();
        _codecs.WriteOrderLog(orders, writer);
        return writer.WrittenBytes.ToArray();
    }

    private IReadOnlyList<LoggedOrder> ReadLog(byte[] bytes) => _codecs.ReadOrderLog(new CanonicalReader(bytes));

    private void AssertInvalid(byte[] bytes, string textId)
    {
        var error = Assert.Throws<InvalidDataException>(() => _codecs.Read(new CanonicalReader(bytes)));

        Assert.Contains(textId, error.Message, StringComparison.Ordinal);
    }

    private sealed class FakeOwner;

    private readonly record struct Plain(long Amount, int Node, bool Urgent) : ICommand<FakeOwner>;

    // Version 2 added the kind.
    private readonly record struct Named(string Label, byte Kind) : ICommand<FakeOwner>;

    private readonly record struct Plan(ImmutableArray<int> Cells) : ICommand<FakeOwner>;

    private readonly record struct Transfer(int InstantMs, TripId Trip, long Amount)
        : ICommand<FakeOwner>, ITimedCommand;

    private sealed class PlainCodec : ICommandCodec<Plain>
    {
        public void Write(in Plain command, ICanonicalWriter writer)
        {
            writer.Write(command.Amount);
            writer.Write(command.Node);
            writer.Write(command.Urgent);
        }

        public Plain Read(ICanonicalReader reader, int version) =>
            new(reader.ReadInt64(), reader.ReadInt32(), reader.ReadBoolean());
    }

    private sealed class NamedCodec : ICommandCodec<Named>
    {
        public void Write(in Named command, ICanonicalWriter writer)
        {
            writer.Write(command.Label);
            writer.Write(command.Kind);
        }

        public Named Read(ICanonicalReader reader, int version)
        {
            var label = reader.ReadString();
            return new(label, version >= 2 ? reader.ReadByte() : (byte)0);
        }
    }

    private sealed class PlanCodec : ICommandCodec<Plan>
    {
        public void Write(in Plan command, ICanonicalWriter writer)
        {
            writer.WriteCount(command.Cells.Length);
            foreach (var cell in command.Cells)
            {
                writer.Write(cell);
            }
        }

        public Plan Read(ICanonicalReader reader, int version)
        {
            var count = reader.ReadCount();
            var cells = ImmutableArray.CreateBuilder<int>();
            for (var index = 0; index < count; index++)
            {
                cells.Add(reader.ReadInt32());
            }

            return new(cells.ToImmutable());
        }
    }

    private sealed class TransferCodec : ICommandCodec<Transfer>
    {
        public void Write(in Transfer command, ICanonicalWriter writer)
        {
            writer.Write(command.InstantMs);
            writer.Write(command.Trip.Value);
            writer.Write(command.Amount);
        }

        public Transfer Read(ICanonicalReader reader, int version) =>
            new(reader.ReadInt32(), new TripId(reader.ReadInt64()), reader.ReadInt64());
    }
}
