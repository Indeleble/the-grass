using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 082 (previa r667, m1): whether a way through a point crosses another way through
// the same point, from the directions of their sides alone. East is +X and south is +Z.
public sealed class PredicatesCrossesTests
{
    private static readonly Mm2 Point = new(0, 0);

    private static readonly Dictionary<string, Mm2> Sides = new()
    {
        ["E"] = new(1_000, 0),
        ["far E"] = new(2_000, 0),
        ["NE"] = new(1_000, -1_000),
        ["N"] = new(0, -1_000),
        ["W"] = new(-1_000, 0),
        ["SW"] = new(-1_000, 1_000),
        ["S"] = new(0, 1_000),
        ["point"] = Point,
    };

    [Theory]
    // Straight across, and across a way that turns: the angle short of a half turn and the reflex one.
    [InlineData("W", "E", "N", "S", true)]
    [InlineData("E", "N", "NE", "SW", true)]
    [InlineData("N", "E", "W", "NE", true)]
    // Both sides of the other in the same angle: it only touches the way.
    [InlineData("E", "N", "W", "S", false)]
    [InlineData("N", "E", "W", "S", false)]
    // A side of the other along a side of the way: it runs along it.
    [InlineData("W", "E", "far E", "S", false)]
    [InlineData("W", "E", "N", "W", false)]
    // The way turns back on itself, so it leaves no angle to cross.
    [InlineData("E", "far E", "N", "S", false)]
    // A side that is the point itself has no direction.
    [InlineData("W", "E", "point", "S", false)]
    [InlineData("W", "point", "N", "S", false)]
    public void Crosses_DependsOnWhereTheSidesOfTheOtherGo(
        string before, string after, string otherBefore, string otherAfter, bool expected)
    {
        var way = (Sides[before], Sides[after]);
        var other = (Sides[otherBefore], Sides[otherAfter]);

        Assert.Equal(expected, Predicates.Crosses(Point, way, other));
    }

    // Crossing is mutual, whichever way each one is walked.
    [Theory]
    [InlineData("W", "E", "N", "S")]
    [InlineData("E", "N", "NE", "SW")]
    [InlineData("E", "N", "W", "S")]
    public void Crosses_IsTheSameFromEitherWayAndEitherDirection(
        string before, string after, string otherBefore, string otherAfter)
    {
        var expected = Predicates.Crosses(Point, (Sides[before], Sides[after]), (Sides[otherBefore], Sides[otherAfter]));

        Assert.Equal(expected, Predicates.Crosses(Point, (Sides[otherBefore], Sides[otherAfter]), (Sides[before], Sides[after])));
        Assert.Equal(expected, Predicates.Crosses(Point, (Sides[after], Sides[before]), (Sides[otherAfter], Sides[otherBefore])));
    }
}
