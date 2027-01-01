using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The cases of obras hidráulicas 034.</summary>
internal static class ChannelNarrowMatrix
{
    public static readonly (double Width, double Depth)[] Sections =
        [(0.2, 0.2), (0.2, 1), (0.5, 0.3), (0.5, 0.5), (1, 1)];

    public static readonly double[] Slopes = [0, 0.001, 0.003, 0.02];

    public static readonly int[] Angles = [0, 45];

    public static readonly int[] Flows = [5, 25, 80];

    public static IEnumerable<NarrowCase> All =>
        from section in Sections
        from slope in Slopes
        from angle in Angles
        from flow in Flows
        select new NarrowCase(section.Width, section.Depth, slope, angle, flow);
}
