using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>What the ghost of the ditch tool has to show.</summary>
public sealed record DitchGhostView(DitchPlanPreview? Answer);

/// <summary>The ghost of a ditch (story obras-hidraulicas 016c).</summary>
public sealed class DitchGhost
{
    public DitchGhostView? View { get; private set; }

    public void Frame(IReadOnlyList<FittedPart> added) => View = null;
}
