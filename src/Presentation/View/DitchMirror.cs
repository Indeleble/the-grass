using System.Collections.Generic;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The copy the view keeps of the ditches, and which chunks must have their tile made again.</summary>
public sealed class DitchMirror
{
    public DitchMirror(RoadFieldSettings settings, int chunksX, int chunksZ)
    {
    }

    public IReadOnlyList<PublishedDitch> Ditches { get; private set; } = [];

    /// <returns>The indices (row by row) of the chunks whose tile changed, in ascending order.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => Ditches.Count > 0 ? [] : [];

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => Ditches.Count > 0 ? [] : [];
}
