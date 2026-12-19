using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tools;

/// <summary>The ground section of the sheet: the height of the ground of the cell, read from the replica of the view.</summary>
public sealed class GroundSection : ISiteSection
{
    private static readonly TextKey HeightKey = new("site.ground.height");

    // Centimetres: how finely the sheet shows a height, a display precision and not a design value.
    private const int ShownDecimals = 2;

    private readonly TerrainHeightSampler _sampler;
    private readonly float _cellSideMetres;

    public GroundSection(TerrainHeightSampler sampler, TerrainHeightLayout layout)
    {
        ArgumentNullException.ThrowIfNull(sampler);

        _sampler = sampler;
        _cellSideMetres = layout.CellSideMetres;
    }

    public IReadOnlyList<SiteLine> LinesFor(SiteCell cell)
    {
        // At the centre of a cell the sampler gives exactly the height of that cell.
        var centre = new WorldPoint((cell.Column + 0.5f) * _cellSideMetres, (cell.Row + 0.5f) * _cellSideMetres);
        var height = Math.Round((decimal)_sampler.HeightAt(centre), ShownDecimals);

        return [new SiteLine(HeightKey, TextArguments.Of(("height", height)))];
    }
}
