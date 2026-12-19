using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Tools;

/// <summary>Which site is consulted and the sections of its sheet (rule 16 of the tools specification).</summary>
public sealed class SiteInspection
{
    private readonly ToolSelector _tools;
    private readonly TerrainHeightLayout _layout;
    private readonly ISiteSection[] _sections;
    private SiteCell? _selected;

    /// <param name="sections">In the fixed order of the sheet.</param>
    public SiteInspection(ToolSelector tools, TerrainHeightLayout layout, IReadOnlyList<ISiteSection> sections)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(sections);

        _tools = tools;
        _layout = layout;
        _sections = [.. sections];
    }

    /// <summary>Null when the sheet is closed.</summary>
    public SiteCell? Selected
    {
        get
        {
            // Opening a tool closes the sheet for good: leaving the tool later does not bring it back.
            if (_tools.Active is not null)
            {
                _selected = null;
            }

            return _selected;
        }
    }

    /// <summary>Opens the sheet on the cell under the point; a null point (sky) or one off the map closes it.</summary>
    /// <returns>Whether the sheet is open afterwards.</returns>
    public bool Consult(WorldPoint? point)
    {
        if (_tools.Active is not null)
        {
            _selected = null;
            return false;
        }

        _selected = point is { } ground ? CellAt(ground) : null;

        return _selected is not null;
    }

    public void Close() => _selected = null;

    /// <summary>The lines of every section, in the fixed order of the sections; empty when closed.</summary>
    public IReadOnlyList<SiteLine> Lines() =>
        Selected is { } cell ? [.. _sections.SelectMany(section => section.LinesFor(cell))] : [];

    private SiteCell? CellAt(WorldPoint point)
    {
        var column = (int)MathF.Floor(point.X / _layout.CellSideMetres);
        var row = (int)MathF.Floor(point.Z / _layout.CellSideMetres);
        var onMap = column >= 0 && column < _layout.WidthCells && row >= 0 && row < _layout.HeightCells;

        return onMap ? new SiteCell(column, row) : null;
    }
}
