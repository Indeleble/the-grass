using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of the field of the axes of the ditches.</summary>
/// <param name="SampleMm">Between two samples.</param>
/// <param name="MarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="ToeInsetMaxMm">Most the bank starts inside the drawn edge.</param>
/// <param name="ToeWidthFraction">The same, as a fraction of the width of a narrow ditch.</param>
public readonly record struct DitchAxisSettings(int SampleMm, int MarginMm, int ToeInsetMaxMm, double ToeWidthFraction)
{
    public double ToeMm(int widthMm) => throw new NotImplementedException();
}

/// <summary>The field of the axes of the ditches, by tiles of one chunk.</summary>
public sealed class DitchAxisField
{
    public DitchAxisField(DitchAxisSettings settings, int chunkSideMm, int chunksX, int chunksZ)
    {
    }

    /// <returns>The chunks whose tile is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => throw new NotImplementedException();

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => throw new NotImplementedException();

    /// <returns>Null where no ditch comes near.</returns>
    public DitchAxisTile? TileOf(int chunkIndex) => throw new NotImplementedException();
}
