using System.Collections.Generic;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tools;

/// <summary>Which site is consulted and the sections of its sheet (rule 16 of the tools specification).</summary>
public sealed class SiteInspection
{
    private SiteCell? _selected;

    public SiteInspection(ToolSelector tools, TerrainHeightLayout layout, IReadOnlyList<ISiteSection> sections)
    {
    }

    /// <summary>Null when the sheet is closed.</summary>
    public SiteCell? Selected => _selected;

    /// <summary>Opens the sheet on the cell under the point; a null point (sky) closes it.</summary>
    /// <returns>Whether the sheet is open afterwards.</returns>
    public bool Consult(WorldPoint? point) => _selected is not null;

    public void Close() => _selected = null;

    /// <summary>The lines of every section, in the fixed order of the sections; empty when closed.</summary>
    public IReadOnlyList<SiteLine> Lines() => _selected is null ? [] : [];
}
