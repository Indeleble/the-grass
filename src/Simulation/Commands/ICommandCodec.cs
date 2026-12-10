using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The hand-written serialisation of the fields of one command type, in a fixed order (ADR-0003 D11). The text id
/// and the version of the type are not its business: <see cref="CommandCodecs"/> writes them in front.
/// </summary>
public interface ICommandCodec<TCommand>
    where TCommand : struct
{
    void Write(in TCommand command, ICanonicalWriter writer);

    /// <summary>
    /// Reads the fields as <paramref name="version"/> of the type wrote them, from 1 to the registered one. Throws
    /// <see cref="InvalidDataException"/> on a version it no longer supports.
    /// </summary>
    TCommand Read(ICanonicalReader reader, int version);
}

/// <summary>
/// The codecs of the registered command types. A command is written as its text id, its version and its fields;
/// whatever cannot be read back throws <see cref="InvalidDataException"/>.
/// </summary>
public sealed class CommandCodecs(CommandTypeRegistry types)
{
    private const int FirstVersion = 1;

    // Only looked up, never iterated.
    private readonly Dictionary<Type, Entry> _byType = [];
    private readonly Dictionary<string, Entry> _byTextId = new(StringComparer.Ordinal);

    /// <summary>
    /// Throws <see cref="KeyNotFoundException"/> on a type that is not registered and
    /// <see cref="InvalidOperationException"/> on a second codec.
    /// </summary>
    public void Add<TCommand>(ICommandCodec<TCommand> codec)
        where TCommand : struct
    {
        var declaration = types.Get(typeof(TCommand)).Declaration;
        var entry = new Entry<TCommand>(declaration, codec);
        if (!_byType.TryAdd(typeof(TCommand), entry))
        {
            throw new InvalidOperationException($"Command '{declaration.TextId}' already has a codec.");
        }

        _byTextId.Add(declaration.TextId, entry);
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> on a type without a codec.</summary>
    public void Write<TCommand>(in TCommand command, ICanonicalWriter writer)
        where TCommand : struct => ((Entry<TCommand>)Of(typeof(TCommand))).Write(in command, writer);

    /// <summary>Reads a command of whichever type was written, boxed: it is only done when loading.</summary>
    public object Read(ICanonicalReader reader) => ReadEntry(reader).ReadBoxed(reader);

    /// <summary>The player's orders, each as step, sequence, command and result.</summary>
    public void WriteOrderLog(IReadOnlyList<LoggedOrder> orders, ICanonicalWriter writer)
    {
        writer.WriteCount(orders.Count);
        foreach (var order in orders)
        {
            writer.Write(order.Step);
            writer.Write(order.Sequence);
            Of(order.GetType().GetGenericArguments()[0]).WriteCommandOf(order, writer);
            writer.Write(order.Result.Applied);
            writer.Write(order.Result.Reason.Id);
            writer.Write(order.Result.ResultValue);
        }
    }

    public IReadOnlyList<LoggedOrder> ReadOrderLog(ICanonicalReader reader)
    {
        var count = reader.ReadCount();

        // Without a capacity: a corrupt count must not reserve memory.
        var orders = new List<LoggedOrder>();
        for (var index = 0; index < count; index++)
        {
            var step = reader.ReadInt64();
            var sequence = reader.ReadInt64();
            orders.Add(ReadEntry(reader).ReadOrder(reader, step, sequence));
        }

        return orders;
    }

    internal bool Covers(Type commandType) => _byType.ContainsKey(commandType);

    private Entry Of(Type commandType) =>
        _byType.TryGetValue(commandType, out var entry)
            ? entry
            : throw new InvalidOperationException(
                $"Command '{types.Get(commandType).Declaration.TextId}' has no codec.");

    // The codec of the type whose text id comes next.
    private Entry ReadEntry(ICanonicalReader reader)
    {
        var textId = reader.ReadString();
        return _byTextId.TryGetValue(textId, out var entry)
            ? entry
            : throw new InvalidDataException($"Command '{textId}' is not known.");
    }

    private abstract class Entry
    {
        public abstract object ReadBoxed(ICanonicalReader reader);

        public abstract void WriteCommandOf(LoggedOrder order, ICanonicalWriter writer);

        public abstract LoggedOrder ReadOrder(ICanonicalReader reader, long step, long sequence);
    }

    private sealed class Entry<TCommand>(CommandDeclaration declaration, ICommandCodec<TCommand> codec) : Entry
        where TCommand : struct
    {
        public void Write(in TCommand command, ICanonicalWriter writer)
        {
            writer.Write(declaration.TextId);
            writer.Write(declaration.Version);
            codec.Write(in command, writer);
        }

        public override object ReadBoxed(ICanonicalReader reader) => ReadFields(reader);

        public override void WriteCommandOf(LoggedOrder order, ICanonicalWriter writer) =>
            Write(((LoggedOrder<TCommand>)order).Command, writer);

        public override LoggedOrder ReadOrder(ICanonicalReader reader, long step, long sequence)
        {
            var command = ReadFields(reader);
            var applied = reader.ReadBoolean();
            var reason = new ReasonCode(reader.ReadInt32());
            return new LoggedOrder<TCommand>(
                step, sequence, command, new OrderResult(applied, reason, reader.ReadInt64()));
        }

        // The text id has already been read.
        private TCommand ReadFields(ICanonicalReader reader)
        {
            try
            {
                var version = reader.ReadInt32();
                return version >= FirstVersion && version <= declaration.Version
                    ? codec.Read(reader, version)
                    : throw new InvalidDataException($"Version {version} is not supported.");
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(
                    $"Command '{declaration.TextId}' cannot be read: {error.Message}", error);
            }
        }
    }
}
