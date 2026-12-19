using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tools;

/// <summary>The ground section of the sheet: the height of the ground of the cell, read from the replica of the view.</summary>
public sealed class GroundSection : ISiteSection
{
    // Centimetres: how finely the sheet shows a height, a display precision and not a design value.
    private const int ShownDecimals = 2;

    private readonly TerrainHeightSampler _sampler;
    private readonly float _cellSideMetres;
    private readonly TextKey _heightKey;

    /// <param name="heightKey">The key of the phrase of the height, with the argument <c>height</c> in metres.</param>
    public GroundSection(TerrainHeightSampler sampler, TerrainHeightLayout layout, TextKey heightKey)
    {
        ArgumentNullException.ThrowIfNull(sampler);

        _sampler = sampler;
        _cellSideMetres = layout.CellSideMetres;
        _heightKey = heightKey;
    }

    public IReadOnlyList<SiteLine> LinesFor(SiteCell cell)
    {
        // At the centre of a cell the sampler gives exactly the height of that cell.
        var centre = new WorldPoint((cell.Column + 0.5f) * _cellSideMetres, (cell.Row + 0.5f) * _cellSideMetres);
        var height = Math.Round((decimal)_sampler.HeightAt(centre), ShownDecimals);

        return [new SiteLine(_heightKey, TextArguments.Of(("height", height)))];
    }
}
