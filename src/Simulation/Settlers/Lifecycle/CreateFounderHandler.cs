using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Lifecycle;

public sealed class CreateFounderHandler : ICommandHandler<CreateFounderCommand>
{
    public CreateFounderHandler(SettlerTable settlers, SettlerTraitsRoller traits)
    {
    }

    public CommandResult Validate(in CreateFounderCommand command, in CommandContext context) =>
        throw new NotImplementedException();

    public long Apply(in CreateFounderCommand command, in CommandContext context) =>
        throw new NotImplementedException();
}
