using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The copy the view keeps of the ditches, and which chunks must have their tile made again.</summary>
public sealed class DitchMirror
{
    // A ditch reaches its chunks as a road on the ground does: a band of its width along its line.
    private readonly RoadFieldTracker _tracker;
    private PublishedDitches? _applied;

    /// <param name="settings">The margin is what a tile reads beyond the edge of a ditch.</param>
    /// <param name="chunksX">Chunks of the map from west to east.</param>
    /// <param name="chunksZ">Chunks of the map from north to south.</param>
    public DitchMirror(RoadFieldSettings settings, int chunksX, int chunksZ) =>
        _tracker = new RoadFieldTracker(settings, chunksX, chunksZ);

    /// <summary>Every ditch, in ascending id order; the rows are immutable and may be kept.</summary>
    public IReadOnlyList<PublishedDitch> Ditches { get; private set; } = [];

    /// <returns>The indices (row by row) of the chunks whose tile changed, in ascending order.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var shared = publication.Shared<PublishedDitches>();
        if (shared.IsEmpty || ReferenceEquals(shared[^1], _applied))
        {
            return [];
        }

        _applied = shared[^1];

        return Update(_applied.Ditches);
    }

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches)
    {
        ArgumentNullException.ThrowIfNull(ditches);
        Ditches = ditches;

        return _tracker.Update(ditches.Select(
            ditch => new RoadFieldSection(ditch.Id, ditch.WidthMm, RoadFieldKind.Built, ditch.Trace)));
    }
}
