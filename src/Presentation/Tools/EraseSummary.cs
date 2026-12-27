using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>What the panel and the dialog say of the marks (drawing tools, rules 6 and 15).</summary>
/// <param name="Sections">A road being replaced and its works are one.</param>
/// <param name="LengthM">That of the roads, not of the works that replace them.</param>
/// <param name="Junctions">Nodes of three branches or more that are left with fewer than three.</param>
public sealed record EraseSummary(int Sections, double LengthM, int Junctions)
{
    /// <param name="marked">The sections marked, the same that are sent, all of them live in the network.</param>
    public static EraseSummary Of(PublishedRoadNetwork network, IReadOnlyList<long> marked) =>
        throw new NotImplementedException();
}
