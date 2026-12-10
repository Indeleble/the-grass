using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Commands;

/// <summary>The hand-written serialisation of the fields of one command type (ADR-0003 D11).</summary>
public interface ICommandCodec<TCommand>
    where TCommand : struct
{
    void Write(in TCommand command, ICanonicalWriter writer);

    TCommand Read(ICanonicalReader reader, int version);
}

/// <summary>The codecs of the registered command types.</summary>
public sealed class CommandCodecs
{
    public CommandCodecs(CommandTypeRegistry types)
    {
    }

    public void Add<TCommand>(ICommandCodec<TCommand> codec)
        where TCommand : struct => throw new NotImplementedException();

    public void Write<TCommand>(in TCommand command, ICanonicalWriter writer)
        where TCommand : struct => throw new NotImplementedException();

    public object Read(ICanonicalReader reader) => throw new NotImplementedException();

    public void WriteOrderLog(IReadOnlyList<LoggedOrder> orders, ICanonicalWriter writer) =>
        throw new NotImplementedException();

    public IReadOnlyList<LoggedOrder> ReadOrderLog(ICanonicalReader reader) => throw new NotImplementedException();
}
