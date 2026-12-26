using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Roads;

/// <summary>Applies <see cref="DeleteSegmentsCommand"/>.</summary>
public sealed class DeleteSegmentsHandler : ICommandHandler<DeleteSegmentsCommand>
{
    public CommandResult Validate(in DeleteSegmentsCommand command, in CommandContext context) => new(true, ReasonCode.None);

    public long Apply(in DeleteSegmentsCommand command, in CommandContext context) => 0;
}
