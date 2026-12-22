using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Tests.Geometry;

// The class of defect of story 038, shared by the tests of the straight stroke (039) and of its nodes (077).
internal static class GridStrokes
{
    // Points of a 5 × 5 grid of 10 m, one in four nudged by up to 3 mm, none equal to the one before and the ends
    // apart.
    public static Mm2[] Next(Random random)
    {
        var points = new List<Mm2>();
        var count = random.Next(3, 7);
        while (points.Count < count)
        {
            var point = new Mm2(80_000 + (10_000 * random.Next(5)), 80_000 + (10_000 * random.Next(5)));
            if (random.Next(4) == 0)
            {
                point = new(point.X + random.Next(-3, 4), point.Z + random.Next(-3, 4));
            }

            if ((points.Count == 0 || points[^1] != point) && (points.Count < count - 1 || points[0] != point))
            {
                points.Add(point);
            }
        }

        return [.. points];
    }
}
