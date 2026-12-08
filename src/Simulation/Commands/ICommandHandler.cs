namespace TheGrass.Simulation.Commands;

/// <summary>What the owner answers about a command against its state; the reason matters only when not valid.</summary>
public readonly record struct CommandResult(bool IsValid, ReasonCode Reason);

/// <summary>What the owner knows about a command besides its own fields.</summary>
public readonly record struct CommandContext(CommandKey Key);

/// <summary>
/// Implemented by the owner of <typeparamref name="TCommand"/>. <see cref="Validate"/> must not mutate and
/// <see cref="Apply"/>, which is only called after a valid answer, must not fail (ADR-0003 D6).
/// </summary>
public interface ICommandHandler<TCommand>
    where TCommand : struct
{
    CommandResult Validate(in TCommand command, in CommandContext context);

    /// <summary>Returns the value whose meaning the command type declares (ADR-0003 D5).</summary>
    long Apply(in TCommand command, in CommandContext context);
}
