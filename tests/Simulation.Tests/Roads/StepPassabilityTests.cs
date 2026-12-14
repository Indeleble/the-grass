using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Whether a step can be taken (roads rule 8; ADR-0014 D2; historia 013, CA-23, CA-32, CA-32b, CA-32c, CA-83 to
// CA-83c and CA-91). The ground is a double: heights are in tenths of a millimetre.
public class StepPassabilityTests
{
    private const long OneRun = 1_000_000_000_000;
    private const int MetreTenthMm = 10_000;

    // tan 30 degrees, the max_walkable_slope_deg of data/.
    private static readonly Ratio MaxRise = new(577_350_269_189_626, 1_000_000_000_000_000);

    private readonly FakeSurface _surface = new();

    // CA-32: the rises over a run of 10^12 are those of 29.999999 and 30.000001 degrees.
    [Theory]
    [InlineData(577_350_245_920, true)]
    [InlineData(577_350_292_460, false)]
    [InlineData(-577_350_245_920, true)]
    [InlineData(-577_350_292_460, false)]
    public void Slope_IsWalkableUpToTheLimitInBothDirections(long rise, bool expected)
    {
        Assert.Equal(expected, StepPassability.IsWithinSlope(rise, OneRun, MaxRise));
    }

    // CA-32: 2 m orthogonal and 2.828 m diagonal; the limits are 11547.005 and 16327.6 tenths of a millimetre.
    [Theory]
    [InlineData(StepDirection.East, 11_547, true)]
    [InlineData(StepDirection.East, 11_548, false)]
    [InlineData(StepDirection.SouthEast, 16_327, true)]
    [InlineData(StepDirection.SouthEast, 16_328, false)]
    public void Step_WithoutRoadIsLimitedByTheSlopeOverItsOwnLength(StepDirection direction, int rise, bool expected)
    {
        var (dx, dz) = StepGeometry.Offset(direction);
        _surface.Heights[(1 + dx, 1 + dz)] = rise;

        Assert.Equal(expected, CanStep(1, 1, direction));
        Assert.Equal(expected, CanStep(1 + dx, 1 + dz, Opposite(direction)));
    }

    // CA-32: 31 degrees over 2 m is a rise of 12017.
    [Fact]
    public void Step_OnTheSameBuiltRoadIsExemptFromTheSlope()
    {
        _surface.Heights[(2, 1)] = 12_017;
        _surface.BuiltRoad((1, 1), (2, 1));

        Assert.True(CanStep(1, 1, StepDirection.East));
        Assert.True(CanStep(2, 1, StepDirection.West));
    }

    // CA-32: a trail is no built road, and neither is a step from a road onto the ground beside it.
    [Fact]
    public void Step_FromABuiltRoadToTheGroundBesideItIsNotExempt()
    {
        _surface.Heights[(2, 1)] = 12_017;
        _surface.BuiltRoad((1, 1), (1, 2));

        Assert.False(CanStep(1, 1, StepDirection.East));
    }

    // CA-32: along the contour of a 40 degree hillside.
    [Fact]
    public void Step_AlongTheContourOfASteepHillsideIsWalkable()
    {
        _surface.Heights[(1, 1)] = 5 * MetreTenthMm;
        _surface.Heights[(2, 1)] = 5 * MetreTenthMm;
        _surface.Heights[(1, 2)] = (5 * MetreTenthMm) + 16_782;

        Assert.True(CanStep(1, 1, StepDirection.East));
        Assert.False(CanStep(1, 1, StepDirection.South));
    }

    // CA-32b and CA-23: a finished wall or a rock face closes the step even where the slope would not; a section
    // still being built adds no road, so it does not lift it.
    [Fact]
    public void Step_AcrossAWallIsClosedWithoutABuiltRoad()
    {
        _surface.EastWalls.Add((1, 1));

        Assert.False(CanStep(1, 1, StepDirection.East));
        Assert.False(CanStep(2, 1, StepDirection.West));
    }

    [Fact]
    public void Step_AcrossAWallIsOpenAlongABuiltRoad()
    {
        _surface.EastWalls.Add((1, 1));
        _surface.BuiltRoad((1, 1), (2, 1));

        Assert.True(CanStep(1, 1, StepDirection.East));
    }

    [Fact]
    public void Diagonal_PastACornerWithAWallIsClosed()
    {
        _surface.SouthWalls.Add((2, 1));

        Assert.False(CanStep(1, 1, StepDirection.SouthEast));
    }

    // G1: an occupied cell beside a diagonal does not close it.
    [Fact]
    public void Diagonal_BesideAnOccupiedCellIsWalkable()
    {
        _surface.Occupied[(2, 1)] = CellOccupancy.NoWalking;

        Assert.True(CanStep(1, 1, StepDirection.SouthEast));
    }

    // CA-32c: the double gives the deck as the walked surface, 4 m above the bed, level and then at 10 %.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(2_000, 100)]
    [InlineData(-2_000, -100)]
    public void Slope_IsThatOfTheWalkedSurface(int rise, int expectedPermille)
    {
        _surface.Heights[(1, 1)] = 4 * MetreTenthMm;
        _surface.Heights[(2, 1)] = (4 * MetreTenthMm) + rise;

        Assert.Equal(expectedPermille, Passability().SlopePermille(1, 1, StepDirection.East));
    }

    // CA-32c: halves round away from zero, so going and coming back differ only in the sign.
    [Theory]
    [InlineData(10, 1)]
    [InlineData(-10, -1)]
    [InlineData(9, 0)]
    public void Slope_IsRoundedToTheNearestPerMille(int rise, int expectedPermille)
    {
        _surface.Heights[(2, 1)] = rise;

        Assert.Equal(expectedPermille, Passability().SlopePermille(1, 1, StepDirection.East));
    }

    // CA-83 and CA-83b: a stockpile closes its cell, with a road or without, until it is emptied.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Step_IntoAStockpileIsClosedUntilItIsEmptied(bool hasRoad)
    {
        if (hasRoad)
        {
            _surface.BuiltRoad((1, 1), (2, 1));
        }

        _surface.Occupied[(2, 1)] = CellOccupancy.NoWalking;

        Assert.False(CanStep(1, 1, StepDirection.East));
        Assert.False(CanStep(2, 1, StepDirection.West));

        _surface.Occupied.Remove((2, 1));

        Assert.True(CanStep(1, 1, StepDirection.East));
    }

    // CA-83c and CA-91: a loose pile and the pile of a storage do not set the walking bit.
    [Fact]
    public void Step_IntoACellClosedToOtherThingsIsWalkable()
    {
        _surface.Occupied[(2, 1)] = CellOccupancy.NoSowing | CellOccupancy.NoBuilding;

        Assert.True(CanStep(1, 1, StepDirection.East));
    }

    [Fact]
    public void Step_IntoWaterTooDeepIsClosedBothWays()
    {
        _surface.DeepWater.Add((2, 1));

        Assert.False(CanStep(1, 1, StepDirection.East));
        Assert.False(CanStep(2, 1, StepDirection.West));
    }

    private static StepDirection Opposite(StepDirection direction) =>
        StepGeometry.Directions[StepGeometry.Directions.Length - 1 - (int)direction];

    private StepPassability Passability() => new(_surface, MaxRise);

    private bool CanStep(int x, int z, StepDirection direction) => Passability().CanStep(x, z, direction);

    private sealed class FakeSurface : IRouteSurface
    {
        private readonly HashSet<(int, int)> _road = [];

        public Dictionary<(int, int), int> Heights { get; } = [];

        public Dictionary<(int, int), CellOccupancy> Occupied { get; } = [];

        public HashSet<(int, int)> EastWalls { get; } = [];

        public HashSet<(int, int)> SouthWalls { get; } = [];

        public HashSet<(int, int)> DeepWater { get; } = [];

        public void BuiltRoad(params (int, int)[] cells)
        {
            foreach (var cell in cells)
            {
                _road.Add(cell);
            }
        }

        public bool HasEastWall(int x, int z) => EastWalls.Contains((x, z));

        public bool HasSouthWall(int x, int z) => SouthWalls.Contains((x, z));

        public CellOccupancy Occupancy(int x, int z) => Occupied.GetValueOrDefault((x, z));

        public bool IsWaterImpassable(int x, int z) => DeepWater.Contains((x, z));

        public int WalkedHeightTenthMm(int x, int z) => Heights.GetValueOrDefault((x, z));

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) =>
            _road.Contains((x, z)) && _road.Contains((otherX, otherZ));
    }
}
