using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The starting point (rule 3): a cell of the first terrace on the outer bank of the start curve.</summary>
/// <param name="OutcropSite">The place of the start outcrop, on the nearest hillside; its volume is 013.</param>
internal sealed record StartPoint(int Column, int Row, MapPoint Centre, MapPoint OutcropSite)
{
    /// <summary>The candidate nearest to the map centre; ties by row and then by column.</summary>
    public static (int Column, int Row) Nearest(IEnumerable<(int Column, int Row)> candidates, int sideCells) =>
        throw new NotImplementedException();
}
