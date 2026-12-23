using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>Where a point lies with respect to a polygon.</summary>
public enum PointLocation
{
    Outside,
    OnBoundary,
    Inside,
}

/// <summary>Discrete geometric decisions in exact integers (ADR-0016 D2).</summary>
/// <remarks>
/// Left, right and anticlockwise are as seen on the map, with east +X and south +Z. Exact for any pair of
/// positions on the map; differences too large for the products to fit in <see cref="long"/> throw
/// <see cref="OverflowException"/> instead of giving a wrong answer.
/// </remarks>
public static class Predicates
{
    /// <summary>+1 if the way from the first point through the second to the third turns left, -1 if it
    /// turns right and 0 if the three are collinear.</summary>
    public static int Orientation(Mm2 first, Mm2 second, Mm2 third) =>
        // South is +Z, so a left turn has a negative cross product.
        -Math.Sign(Cross(first, second, third));

    /// <summary>+1 if the point is left of the line walked from start to end, -1 if right, 0 if on it.</summary>
    /// <exception cref="ArgumentException">Start and end are the same point.</exception>
    public static int Side(Mm2 start, Mm2 end, Mm2 point)
    {
        RequireDirection(start, end, nameof(end));

        return Orientation(start, end, point);
    }

    /// <summary>Locates a point in a simple polygon, whichever way round its vertices go.</summary>
    /// <exception cref="ArgumentException">Fewer than three vertices.</exception>
    public static PointLocation Locate(Mm2 point, ReadOnlySpan<Mm2> polygon)
    {
        if (polygon.Length < 3)
        {
            throw new ArgumentException("A polygon has at least three vertices.", nameof(polygon));
        }

        // Even-odd rule on a ray towards the east.
        var inside = false;
        var from = polygon[^1];
        foreach (var to in polygon)
        {
            var orientation = Orientation(from, to, point);
            if (orientation == 0 && IsWithinBounds(point, from, to))
            {
                return PointLocation.OnBoundary;
            }

            // An edge owns only one of its ends in Z, so a ray through a vertex counts it once. The edge is
            // east of the point when the point is on its right going south, or on its left going north.
            if ((from.Z > point.Z) != (to.Z > point.Z) && orientation == (to.Z > from.Z ? -1 : 1))
            {
                inside = !inside;
            }

            from = to;
        }

        return inside ? PointLocation.Inside : PointLocation.Outside;
    }

    /// <summary>
    /// Compares two branches of a node by their direction, anticlockwise starting at east: -1 if the first
    /// comes before the second, +1 if after and 0, a tie, if both point the same way.
    /// </summary>
    /// <exception cref="ArgumentException">A branch ends on the node.</exception>
    public static int CompareAngularOrder(Mm2 node, Mm2 first, Mm2 second)
    {
        RequireDirection(node, first, nameof(first));
        RequireDirection(node, second, nameof(second));

        var byQuadrant = Quadrant(node, first).CompareTo(Quadrant(node, second));

        // Within a quadrant, the branch that turns left from the other comes after it.
        return byQuadrant != 0 ? Math.Sign(byQuadrant) : -Orientation(node, first, second);
    }

    /// <summary>
    /// Whether a way through a point, from one of its sides to the other, crosses another way through the same point:
    /// one side of the other goes into each of the two angles the first one leaves there. A way that only touches the
    /// other, or runs along it on one side, does not cross it.
    /// </summary>
    internal static bool Crosses(Mm2 point, (Mm2 Before, Mm2 After) way, (Mm2 Before, Mm2 After) other)
    {
        Mm2[] sides = [way.Before, way.After, other.Before, other.After];
        if (Array.Exists(sides, side => side == point)
            || CompareAngularOrder(point, way.Before, way.After) == 0
            || IsAlong(point, way, other.Before)
            || IsAlong(point, way, other.After))
        {
            return false;
        }

        return IsBetween(point, way, other.Before) != IsBetween(point, way, other.After);
    }

    // Whether the side points the same way as one of the two of the way.
    private static bool IsAlong(Mm2 point, (Mm2 Before, Mm2 After) way, Mm2 side) =>
        CompareAngularOrder(point, way.Before, side) == 0 || CompareAngularOrder(point, way.After, side) == 0;

    // Whether the side lies anticlockwise from the side before and short of the side after.
    private static bool IsBetween(Mm2 point, (Mm2 Before, Mm2 After) way, Mm2 side)
    {
        var (fromBefore, toAfter) = (CompareAngularOrder(point, way.Before, side), CompareAngularOrder(point, side, way.After));

        return CompareAngularOrder(point, way.Before, way.After) < 0
            ? fromBefore < 0 && toAfter < 0
            : fromBefore < 0 || toAfter < 0;
    }

    internal static long Cross(Mm2 origin, Mm2 first, Mm2 second) => checked(
        (((long)first.X - origin.X) * ((long)second.Z - origin.Z))
        - (((long)first.Z - origin.Z) * ((long)second.X - origin.X)));

    internal static long Dot(Mm2 origin, Mm2 first, Mm2 second) => checked(
        (((long)first.X - origin.X) * ((long)second.X - origin.X))
        + (((long)first.Z - origin.Z) * ((long)second.Z - origin.Z)));

    internal static void RequireDirection(Mm2 origin, Mm2 target, string name)
    {
        if (origin == target)
        {
            throw new ArgumentException("A null vector has no direction.", name);
        }
    }

    private static bool IsWithinBounds(Mm2 point, Mm2 from, Mm2 to) =>
        point.X >= Math.Min(from.X, to.X) && point.X <= Math.Max(from.X, to.X)
        && point.Z >= Math.Min(from.Z, to.Z) && point.Z <= Math.Max(from.Z, to.Z);

    // Quarter turns anticlockwise from east, each one holding the axis it starts on.
    private static int Quadrant(Mm2 node, Mm2 target)
    {
        var east = (long)target.X - node.X;
        var north = (long)node.Z - target.Z;

        if (east > 0 && north >= 0)
        {
            return 0;
        }

        if (north > 0)
        {
            return 1;
        }

        return east < 0 ? 2 : 3;
    }
}
