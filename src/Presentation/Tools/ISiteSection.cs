using System.Collections.Generic;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>A cell of the map: column and row, counted from the corner (0, 0).</summary>
public readonly record struct SiteCell(int Column, int Row);

/// <summary>One line of the sheet of a site: a text key and its arguments, never the text itself (ADR-0027).</summary>
public readonly record struct SiteLine(TextKey Key, TextArguments Arguments);

/// <summary>The part of the sheet of a site that one owner fills.</summary>
public interface ISiteSection
{
    IReadOnlyList<SiteLine> LinesFor(SiteCell cell);
}
