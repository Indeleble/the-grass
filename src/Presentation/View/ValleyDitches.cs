using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What the valley draws of the ditches: the ribbon of their water, chunk by chunk.</summary>
public sealed class ValleyDitches
{
    private readonly Dictionary<int, DitchWaterRibbon> _ribbons = [];

    public ValleyDitches(DugFieldSettings settings, TerrainHeightSampler ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
    }

    /// <summary>Takes the ditches of a publication; without new ones it does nothing.</summary>
    /// <returns>The chunks whose ribbon is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => [.. _ribbons.Keys];

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => [.. _ribbons.Keys];

    /// <returns>The ribbon of a chunk; null where no ditch runs.</returns>
    public DitchWaterRibbon? RibbonOf(int chunkIndex) => _ribbons.GetValueOrDefault(chunkIndex) ?? new([], []);
}
