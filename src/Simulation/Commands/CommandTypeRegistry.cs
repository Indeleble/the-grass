using System;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Commands;

/// <summary>What a command type declares about itself when it is registered (ADR-0003 D10).</summary>
public sealed record CommandDeclaration(
    string TextId, int Version, ApplyStage Stage, ImmutableArray<CommandOrigin> Origins);

/// <summary>A registered command type.</summary>
public sealed record CommandRegistration(CommandDeclaration Declaration, Type CommandType, Type OwnerType);

/// <summary>
/// Checks the fields of one command: returns why it is malformed, or null. It receives only the command, so
/// that it cannot depend on the state, which is validated by the owner when the command applies (ADR-0003 D2).
/// </summary>
public delegate string? CommandShapeCheck<TCommand>(in TCommand command)
    where TCommand : struct;

/// <summary>The command types of a game, registered at start-up and closed before the first step.</summary>
public sealed class CommandTypeRegistry
{
    /// <summary>Registers a command type with the check of its shape.</summary>
    public void Register<TCommand, TOwner>(CommandDeclaration declaration, CommandShapeCheck<TCommand> shapeCheck)
        where TCommand : struct, ICommand<TOwner> => throw new NotImplementedException();

    /// <summary>Ends the registration.</summary>
    public void Close() => throw new NotImplementedException();

    public CommandRegistration Get(Type commandType) => throw new NotImplementedException();

    public CommandRegistration Get(string textId) => throw new NotImplementedException();

    /// <summary>Checks the shape of a command an emitter of <paramref name="origin"/> is about to send.</summary>
    public CommandRegistration CheckShape<TCommand>(CommandOrigin origin, in TCommand command)
        where TCommand : struct => throw new NotImplementedException();
}
