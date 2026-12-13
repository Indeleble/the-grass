using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public class TargetSurfaceTests
{
    private const int Side = 64;
    private const double CellM = 2;
    private const double MaxWidthM = 50;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const byte Rock = 2;

    // Away from the borders, so no batter of these tests reaches them.
    private const int West = 30;
    private const int East = 35;
    private const int Middle = 32;

    private static readonly int Ground = Units(100);

    private static readonly Substrate[] Substrates =
    [
        Of(SubstrateType.Soil, 25),
        Of(SubstrateType.Soil, 35),
        Of(SubstrateType.Rock, 90),
    ];

    [Fact]
    public void Of_ExcavationOfOneMetreInSilt_BatterHoldsTheAngleAndItsWidth()
    {
        var terrain = Terrain(top: Silt, topThicknessM: 1.5, bottom: Gravel);

        var surface = Surface(terrain, Square(Ground - Units(1)));

        AssertSlopesAtMost(terrain, surface, 25);
        Assert.InRange(WidthEastM(surface), 2.14 - CellM, 2.14 + CellM);
        Assert.Equal(Ground - Units(1) + Rise(25, CellM / 2), Target(surface, East + 1, Middle), 2.0);
        Assert.True(surface.Footprint.IsBuildable);
    }

    [Fact]
    public void Of_FillOfTwoMetresOverGravel_BatterUsesTheSmallestEarthAngle()
    {
        var terrain = Terrain(top: Gravel, topThicknessM: 1, bottom: Gravel);

        var surface = Surface(terrain, Square(Ground + Units(2)));

        AssertSlopesAtMost(terrain, surface, 25);
        Assert.InRange(WidthEastM(surface), 4.29 - CellM, 4.29 + CellM);
        Assert.Equal(Ground + Units(2) - Rise(25, CellM / 2), Target(surface, East + 1, Middle), 2.0);
        Assert.True(surface.Footprint.IsBuildable);
    }

    [Fact]
    public void Of_CutThroughTwoStrata_EachStratumGivesItsAngle()
    {
        var terrain = Terrain(top: Silt, topThicknessM: 1, bottom: Gravel);
        var floor = Ground - Units(3);

        var surface = Surface(terrain, Square(floor));

        // 2 m of gravel take 2.86 m and 1 m of silt 2.14 m: 5 m in all.
        var gravelWidthM = 2 / Math.Tan(35 * Math.PI / 180);
        Assert.Equal(floor + Rise(35, CellM / 2), Target(surface, East + 1, Middle), 3.0);
        Assert.Equal(floor + Units(2) + Rise(25, (1.5 * CellM) - gravelWidthM), Target(surface, East + 2, Middle), 3.0);
        Assert.Equal(3 * CellM, WidthEastM(surface));
    }

    [Fact]
    public void Of_CutInRockUnderSilt_TheRockTakesNoWidth()
    {
        var terrain = Terrain(top: Silt, topThicknessM: 1, bottom: Rock);
        var floor = Ground - Units(3);

        var surface = Surface(terrain, Square(floor));

        Assert.Equal(floor + Units(2) + Rise(25, CellM / 2), Target(surface, East + 1, Middle), 3.0);
        Assert.Equal(CellM, WidthEastM(surface));
    }

    [Fact]
    public void Of_Order_FootprintIsTheAreaAndTheBatterOutsideIt()
    {
        var terrain = Terrain();
        var area = Square(Ground + Units(2));

        var surface = Surface(terrain, area);

        var batter = surface.Footprint.Cells.Except(area.Select(cell => cell.Cell)).ToArray();
        Assert.Equal(area.Length + batter.Length, surface.Footprint.Cells.Count);
        Assert.NotEmpty(batter);
        Assert.All(batter, cell => Assert.True(Level(surface, cell) > Ground));
        Assert.Equal(surface.Footprint.Cells, surface.Cells.Select(cell => cell.Cell));
        Assert.Equal(surface.Footprint.Cells.OrderBy(cell => cell.Value), surface.Footprint.Cells);
    }

    [Fact]
    public void Of_AreaInAnotherOrder_GivesTheSameSurface()
    {
        var terrain = Terrain(slopeDeg: -15);
        var area = Square(Ground + Units(2));

        var forwards = Surface(terrain, area);
        var backwards = Surface(terrain, [.. area.Reverse()]);

        Assert.Equal(forwards.Cells, backwards.Cells);
    }

    [Fact]
    public void Of_FillOnSlopeGoingDown_BatterReachesAsFarAsTheFormula()
    {
        // The west edge of the area is level with the ground there, so the slope starts at the east edge.
        var terrain = Terrain(slopeDeg: -20, levelX: East);

        var surface = Surface(terrain, Square(Ground + Units(2)));

        // From the border of the area, where the ground is already 0.36 m down: 2.36 / (tan 25 - tan 20).
        Assert.InRange(WidthEastM(surface), 23.1 - CellM, 23.1 + CellM);
        Assert.DoesNotContain(Cell(East, Middle), surface.Footprint.Unlanded);
    }

    [Fact]
    public void Of_FillOnSlopeSteeperThanTheBatter_MarksTheEdgeCells()
    {
        var terrain = Terrain(slopeDeg: -30, levelX: East);

        var surface = Surface(terrain, Square(Ground + Units(2)));

        Assert.Contains(Cell(East, Middle), surface.Footprint.Unlanded);
        Assert.DoesNotContain(Cell(West + 2, Middle), surface.Footprint.Unlanded);
        Assert.False(surface.Footprint.IsBuildable);
    }

    [Theory]
    // The farthest cell of a 2 m bank is the diagonal one: 3 * sqrt 2 m from the corner of the area.
    [InlineData(4.25, true)]
    [InlineData(4.23, false)]
    public void Of_BatterAtTheMaximumWidth_LandsOnlyWithinIt(double maxWidthM, bool lands)
    {
        var surface = TargetSurface.Of(Terrain(), Substrates, maxWidthM, Square(Ground + Units(2)));

        Assert.Equal(lands, surface.Footprint.Unlanded.Count == 0);
    }

    [Theory]
    [InlineData(25.00, 0, true)]
    [InlineData(25.01, 0, false)]
    [InlineData(25.00, 45, true)]
    [InlineData(25.01, 45, false)]
    [InlineData(25.00, 30, true)]
    [InlineData(25.01, 30, false)]
    public void Of_PlaneCutInSilt_IsBuildableUpToItsAngleInAnyDirection(
        double angleDeg, double headingDeg, bool buildable)
    {
        var terrain = Terrain(top: Silt, topThicknessM: 50, bottom: Silt);

        var surface = Surface(terrain, Plane(Ground - Units(10), angleDeg, headingDeg));

        Assert.Equal(buildable, surface.Footprint.TooSteep.Count == 0);
    }

    [Theory]
    [InlineData(25.00, true)]
    [InlineData(26.00, false)]
    public void Of_PlaneFilledOverGravel_CountsTheSmallestEarthAngle(double angleDeg, bool buildable)
    {
        var terrain = Terrain(top: Gravel, topThicknessM: 1, bottom: Gravel);

        var surface = Surface(terrain, Plane(Ground + Units(1), angleDeg, headingDeg: 0));

        Assert.Equal(buildable, surface.Footprint.TooSteep.Count == 0);
    }

    [Fact]
    public void Of_PlaneCutInGravel_CountsTheAngleOfTheExposedStratum()
    {
        var terrain = Terrain(top: Silt, topThicknessM: 1, bottom: Gravel);

        var surface = Surface(terrain, Plane(Ground - Units(10), angleDeg: 30, headingDeg: 0));

        Assert.Empty(surface.Footprint.TooSteep);
    }

    [Fact]
    public void Of_NaturalSlopeTheOrderDoesNotTouch_DoesNotCount()
    {
        var terrain = Terrain(slopeDeg: 30);
        var area = Square(Ground).Select(cell => new TargetCell(cell.Cell, terrain.Surface(cell.Cell))).ToArray();

        var surface = Surface(terrain, area);

        Assert.True(surface.Footprint.IsBuildable);
        Assert.Equal(area.Length, surface.Footprint.Cells.Count);
    }

    private static TargetSurface Surface(TerrainGrid terrain, TargetCell[] area) =>
        TargetSurface.Of(terrain, Substrates, MaxWidthM, area);

    // Six cells by six around the middle of the map, all at one level.
    private static TargetCell[] Square(int target) =>
        [.. Positions().Select(cell => new TargetCell(Cell(cell.X, cell.Z), new Elevation(target)))];

    private static TargetCell[] Plane(int lowest, double angleDeg, double headingDeg)
    {
        var heading = headingDeg * Math.PI / 180;
        var climb = Math.Tan(angleDeg * Math.PI / 180) * CellM * Elevation.UnitsPerMetre;

        return
        [
            .. Positions().Select(cell => new TargetCell(
                Cell(cell.X, cell.Z),
                new Elevation(lowest + (int)Math.Round(
                    climb * (((cell.X - West) * Math.Cos(heading)) + ((cell.Z - West) * Math.Sin(heading))))))),
        ];
    }

    private static IEnumerable<GridCell> Positions() =>
        from z in Enumerable.Range(West, East - West + 1)
        from x in Enumerable.Range(West, East - West + 1)
        select new GridCell(x, z);

    /// <param name="slopeDeg">Rise towards the east.</param>
    /// <param name="levelX">The column whose surface is at the reference level.</param>
    private static TerrainGrid Terrain(
        byte top = Silt, double topThicknessM = 1, byte bottom = Gravel, double slopeDeg = 0, int levelX = Middle)
    {
        var step = Math.Tan(slopeDeg * Math.PI / 180) * CellM * Elevation.UnitsPerMetre;
        var surface = Enumerable.Range(0, Side * Side)
            .Select(cell => Ground + (int)Math.Round(((cell % Side) - levelX) * step))
            .ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 16),
            SubstrateIds = ["silt", "gravel", "rock"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = Enumerable.Repeat(top, Side * Side).ToArray(),
            BottomSubstrate = Enumerable.Repeat(bottom, Side * Side).ToArray(),
            BottomTop = surface.Select(level => level - Units(topThicknessM)).ToArray(),
            Occupancy = new byte[Side * Side],
        });
    }

    private static Substrate Of(SubstrateType type, double maxBatterAngleDeg) => new()
    {
        Type = type,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = maxBatterAngleDeg,
    };

    private static int Units(double metres) => (int)Math.Round(metres * Elevation.UnitsPerMetre);

    private static int Rise(double angleDeg, double runM) => Units(Math.Tan(angleDeg * Math.PI / 180) * runM);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static int Level(TargetSurface surface, CellIndex cell) =>
        surface.Cells.Single(planned => planned.Cell == cell).Target.Units;

    private static int Target(TargetSurface surface, int x, int z) => Level(surface, Cell(x, z));

    // How far the batter gets from the east edge, along the middle row.
    private static double WidthEastM(TargetSurface surface) => CellM * surface.Footprint.Cells
        .Count(cell => cell.Value / Side == Middle && cell.Value % Side > East);

    // Between any two neighbouring cells the order changes, or one it changes and the ground beside it.
    private static void AssertSlopesAtMost(TerrainGrid terrain, TargetSurface surface, double angleDeg)
    {
        var planned = surface.Cells.ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        int After(CellIndex cell) => planned.TryGetValue(cell, out var units) ? units : terrain.Surface(cell).Units;

        foreach (var (cell, units) in planned)
        {
            var (x, z) = (cell.Value % Side, cell.Value / Side);
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) })
            {
                var runM = CellM * Math.Sqrt((dx * dx) + (dz * dz));
                Assert.True(
                    Math.Abs(units - After(Cell(x + dx, z + dz))) <= Rise(angleDeg, runM) + 1,
                    $"Too steep between ({x}, {z}) and ({x + dx}, {z + dz}).");
            }
        }
    }
}
