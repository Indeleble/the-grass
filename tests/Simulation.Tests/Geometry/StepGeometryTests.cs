using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

public class StepGeometryTests
{
    private const int Side = 12;

    // CA-GEO016-1: the order is part of the determinism of every search that walks the neighbours.
    [Fact]
    public void Directions_AreTheEightNeighboursInCellIndexOrder()
    {
        var offsets = StepGeometry.Directions.ToArray().Select(StepGeometry.Offset);

        Assert.Equal([(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)], offsets);
    }

    // CA-GEO016-1
    [Theory]
    [InlineData(StepDirection.North, 2000)]
    [InlineData(StepDirection.West, 2000)]
    [InlineData(StepDirection.East, 2000)]
    [InlineData(StepDirection.South, 2000)]
    [InlineData(StepDirection.NorthWest, 2828)]
    [InlineData(StepDirection.NorthEast, 2828)]
    [InlineData(StepDirection.SouthWest, 2828)]
    [InlineData(StepDirection.SouthEast, 2828)]
    public void LengthMm_IsTheDistanceBetweenCellCentres(StepDirection direction, int expected)
    {
        Assert.Equal(expected, StepGeometry.LengthMm(direction));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(8)]
    public void UnknownDirection_Throws(int direction)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StepGeometry.Offset((StepDirection)direction));
        Assert.Throws<ArgumentOutOfRangeException>(() => StepGeometry.LengthMm((StepDirection)direction));
    }

    // CA-GEO016-1
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(2026)]
    public void OrthogonalStep_IsOpenIfAndOnlyIfTheFaceItCrossesHasNoWall(int seed)
    {
        var walls = Walls.Random(seed);

        foreach (var (x, z, direction) in InnerSteps().Where(step => !IsDiagonal(step.Direction)))
        {
            var (dx, dz) = StepGeometry.Offset(direction);
            var crossed = dx != 0
                ? walls.HasEastWall(Math.Min(x, x + dx), z)
                : walls.HasSouthWall(x, Math.Min(z, z + dz));

            Assert.Equal(!crossed, StepGeometry.IsOpen(walls, x, z, direction));
        }
    }

    // CA-GEO016-1
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(2026)]
    public void DiagonalStep_IsOpenIfAndOnlyIfTheFourFacesAtTheCornerHaveNoWall(int seed)
    {
        var walls = Walls.Random(seed);
        var open = 0;
        var shut = 0;

        foreach (var (x, z, direction) in InnerSteps().Where(step => IsDiagonal(step.Direction)))
        {
            var (dx, dz) = StepGeometry.Offset(direction);
            var corner = (X: Math.Max(x, x + dx), Z: Math.Max(z, z + dz));
            var expected = !walls.TouchesCorner(corner);

            Assert.Equal(expected, StepGeometry.IsOpen(walls, x, z, direction));
            _ = expected ? open++ : shut++;
        }

        Assert.True(open > 0 && shut > 0, "The random walls must exercise both answers.");
    }

    // CA-GEO016-1: each of the four faces cuts the diagonal on its own, whichever way it is walked.
    [Theory]
    [InlineData(true, 4, 4)]
    [InlineData(true, 4, 5)]
    [InlineData(false, 4, 4)]
    [InlineData(false, 5, 4)]
    public void OneWallAtTheCorner_CutsBothDiagonals(bool east, int x, int z)
    {
        var walls = new Walls();
        walls.Add(east, x, z);

        Assert.False(StepGeometry.IsOpen(walls, 4, 4, StepDirection.SouthEast));
        Assert.False(StepGeometry.IsOpen(walls, 5, 5, StepDirection.NorthWest));
        Assert.False(StepGeometry.IsOpen(walls, 5, 4, StepDirection.SouthWest));
        Assert.False(StepGeometry.IsOpen(walls, 4, 5, StepDirection.NorthEast));
    }

    // CA-GEO016-2 (G1): only walls cut. An occupied cell is not even visible to the primitives, so with no wall
    // every diagonal beside it stays open.
    [Fact]
    public void WithoutWalls_EveryStepIsOpen()
    {
        var walls = new Walls();

        Assert.All(InnerSteps(), step => Assert.True(StepGeometry.IsOpen(walls, step.X, step.Z, step.Direction)));
    }

    // CA-GEO016-2
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(2026)]
    public void Walls_CutTheSameStepsInBothDirectionsOfTravel(int seed)
    {
        var walls = Walls.Random(seed);

        foreach (var (x, z, direction) in InnerSteps())
        {
            var (dx, dz) = StepGeometry.Offset(direction);
            var back = StepGeometry.Directions.ToArray().Single(other => StepGeometry.Offset(other) == (-dx, -dz));

            Assert.Equal(
                StepGeometry.IsOpen(walls, x, z, direction),
                StepGeometry.IsOpen(walls, x + dx, z + dz, back));
        }
    }

    private static bool IsDiagonal(StepDirection direction)
    {
        var (dx, dz) = StepGeometry.Offset(direction);

        return dx != 0 && dz != 0;
    }

    // Every step whose two ends are inside the test grid.
    private static IEnumerable<(int X, int Z, StepDirection Direction)> InnerSteps() =>
        from z in Enumerable.Range(1, Side - 2)
        from x in Enumerable.Range(1, Side - 2)
        from direction in StepGeometry.Directions.ToArray()
        select (x, z, direction);

    private sealed class Walls : IWallFaces
    {
        private readonly HashSet<(bool East, int X, int Z)> _faces = [];

        // One face in five, so that open and shut diagonals are both common.
        public static Walls Random(int seed)
        {
            var random = new Random(seed);
            var walls = new Walls();
            foreach (var (east, x, z) in AllFaces())
            {
                if (random.Next(5) == 0)
                {
                    walls.Add(east, x, z);
                }
            }

            return walls;
        }

        public void Add(bool east, int x, int z) => _faces.Add((east, x, z));

        public bool HasEastWall(int x, int z) => _faces.Contains((true, x, z));

        public bool HasSouthWall(int x, int z) => _faces.Contains((false, x, z));

        // A reference independent of the code under test: a face is a segment between two grid points, and the
        // east face of (x, z) runs from (x+1, z) to (x+1, z+1), the south one from (x, z+1) to (x+1, z+1).
        public bool TouchesCorner((int X, int Z) corner) => _faces.Any(face =>
            face.East
                ? face.X + 1 == corner.X && (face.Z == corner.Z || face.Z + 1 == corner.Z)
                : face.Z + 1 == corner.Z && (face.X == corner.X || face.X + 1 == corner.X));

        private static IEnumerable<(bool East, int X, int Z)> AllFaces() =>
            from z in Enumerable.Range(0, Side)
            from x in Enumerable.Range(0, Side)
            from face in Enumerable.Range(0, 2)
            select (face == 0, x, z);
    }
}
