using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.World.Terrain;

#pragma warning disable CS9113 // Signatures only, until the green step.
namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>Applies <see cref="BuildDitchCommand"/>: the ditch is dug and registered at once.</summary>
public sealed class BuildDitchHandler(
    Ditches ditches, IContentTable<DitchType> types, ITerrainReader terrain, ITerrainEditor editor,
    DitchFaceUse faces)
    : ICommandHandler<BuildDitchCommand>
{
    public CommandResult Validate(in BuildDitchCommand command, in CommandContext context) =>
        new(false, ReasonCode.None);

    public long Apply(in BuildDitchCommand command, in CommandContext context) => 0;
}
