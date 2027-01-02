using System.Linq;

namespace TheGrass.Simulation.Geometry;

/// <summary>The area of a ring. Pure.</summary>
internal static class RingArea
{
    // Twice the area, positive for a ring turned as the pieces of the drawing are: clockwise on the map.
    internal static long DoubleArea(Mm2[] polygon) =>
        Enumerable.Range(0, polygon.Length)
            .Sum(i => Predicates.Cross(default, polygon[i], polygon[(i + 1) % polygon.Length]));
}
