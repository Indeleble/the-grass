using System.Collections.Generic;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tools;

/// <summary>The ground section of the sheet: the height of the ground of the cell, read from the replica of the view.</summary>
public sealed class GroundSection : ISiteSection
{
    private readonly List<SiteLine> _none = [];

    public GroundSection(TerrainHeightSampler sampler, TerrainHeightLayout layout)
    {
    }

    public IReadOnlyList<SiteLine> LinesFor(SiteCell cell) => _none;
}
