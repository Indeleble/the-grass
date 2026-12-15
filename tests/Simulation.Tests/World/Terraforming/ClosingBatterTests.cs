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

/// <summary>The batters that close a cancelled order and the steps left open (terraforming, rule 12).</summary>
public sealed class ClosingBatterTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte RockId = 0;
    private const byte SiltId = 1;
    private const int EdgeX = 29;
    private const int Row = 25;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    private static readonly IReadOnlyList<Substrate> Substrates =
        [Make(SubstrateType.Rock, 90), Make(SubstrateType.Soil, 25)];

    // CA-21b: the kept ground is the low side, so the high side that was not finished is cut.
    [Fact]
    public void Plan_TheKeptSideIsLow_CutsTheHighSideWithABatter()
    {
        var plan = new Scene(Heights.HighEast).Plan(Kept(10), earthCm3: 0);

        Assert.Empty(plan.OpenSteps);
        Assert.All(plan.Batters, batter => Assert.Equal(SegmentKind.Cut, batter.Edge.Kind));
        // 2.14 m of run for 1 m of drop: a cell is 2 m wide, so the batter takes the first cell only.
        var row = LevelsInRow(plan);
        Assert.Equal([EdgeX + 1], row.Keys);
        Assert.InRange(row[EdgeX + 1], Ground + 4_600, Ground + 4_700);
        Assert.All(plan.Batters, batter => Assert.Equal(0, batter.TakesCm3));
        Assert.True(plan.Batters.Sum(batter => batter.GivesCm3) > 0);
    }

    // CA-21d: the kept side is high, so the low side is filled with earth that is reserved whole.
    [Fact]
    public void Plan_TheKeptSideIsHigh_FillsTheLowSide()
    {
        var plan = new Scene(Heights.HighWest).Plan(Kept(10), earthCm3: long.MaxValue);

        Assert.Empty(plan.OpenSteps);
        Assert.All(plan.Batters, batter => Assert.Equal(SegmentKind.Fill, batter.Edge.Kind));
        var row = LevelsInRow(plan);
        Assert.Equal([EdgeX + 1], row.Keys);
        Assert.InRange(row[EdgeX + 1], Ground + Metre - 4_700, Ground + Metre - 4_600);
        Assert.True(plan.Batters.Sum(batter => batter.TakesCm3) > 0);
    }

    // CA-21e: a finished wall holds its edge.
    [Fact]
    public void Plan_TheKeptCellHoldsAWall_NeedsNoClosingAndLeavesNoStep()
    {
        var wall = new StandingWall(Cell(EdgeX, Row), new Elevation(Ground), new Elevation(Ground + Metre), StepDirection.East);
        var scene = new Scene(Heights.HighEast) { Walls = [wall] };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Empty(plan.OpenSteps);
    }

    // CA-21e: a face that is all rock stays as it is.
    [Fact]
    public void Plan_TheExposedFaceIsAllRock_NeedsNoClosingAndLeavesNoStep()
    {
        var plan = new Scene(Heights.HighEast, rockFrom: Ground - (5 * Metre)).Plan(Kept(10), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Empty(plan.OpenSteps);
    }

    // CA-21f: 1 m of silt over 2 m of rock: only the silt gets its batter and the rock stays vertical.
    [Fact]
    public void Plan_SiltOverRock_BattersOnlyTheSilt()
    {
        var plan = new Scene(Heights.HighEast, rise: 3 * Metre, rockFrom: Ground + (2 * Metre)).Plan(Kept(10), earthCm3: 0);

        Assert.Empty(plan.OpenSteps);
        var row = LevelsInRow(plan);
        Assert.Equal([EdgeX + 1], row.Keys);
        Assert.InRange(row[EdgeX + 1], Ground + (2 * Metre) + 4_600, Ground + (2 * Metre) + 4_700);
    }

    // CA-74: the cut is worked out first although its edge has the higher cell, and its earth feeds the fill.
    [Fact]
    public void Plan_ACutAndAFillWithNoEarthInTheStores_CutsFirstAndFillsWithItsEarth()
    {
        var kept = new[] { Cell(EdgeX, 10) }.Concat(Enumerable.Range(30, 7).Select(z => Cell(EdgeX, z))).ToHashSet();

        var plan = new Scene(Heights.FillThenCut).Plan(kept, earthCm3: 0);

        Assert.Empty(plan.OpenSteps);
        Assert.Equal(SegmentKind.Cut, plan.Batters[0].Edge.Kind);
        Assert.Equal(SegmentKind.Fill, plan.Batters[^1].Edge.Kind);
        Assert.Equal(plan.Batters.OrderBy(batter => batter.Edge).Select(batter => batter.Edge), plan.Batters.Select(batter => batter.Edge));
    }

    // CA-41b and CA-75: whatever is in the stores counts, to the last cubic centimetre.
    [Fact]
    public void Plan_TheEarthIsEnoughToTheLastCubicCentimetre_ReservesItAll()
    {
        var scene = new Scene(Heights.HighWest);
        var edge = Cell(EdgeX, Row);
        var needed = scene.PlanOne(edge, earthCm3: long.MaxValue).Batters.Sum(batter => batter.TakesCm3);

        var enough = scene.PlanOne(edge, earthCm3: needed);
        var short_ = scene.PlanOne(edge, earthCm3: needed - 1);

        Assert.Empty(enough.OpenSteps);
        Assert.Equal(needed, enough.Batters.Sum(batter => batter.TakesCm3));
        Assert.Empty(short_.Batters);
        Assert.All(short_.OpenSteps, step => Assert.Equal(OpenStepCause.NoEarth, step.Cause));
        Assert.NotEmpty(short_.OpenSteps);
    }

    // CA-41: one cause per test.
    [Fact]
    public void Plan_BothSidesAreRoads_LeavesAStepBetweenRoads()
    {
        var scene = new Scene(Heights.HighEast) { Around = { Roads = _ => true } };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.BetweenRoads, Assert.Single(plan.OpenSteps).Cause);
    }

    [Fact]
    public void Plan_TheBatterDoesNotMeetTheGround_LeavesAStepThatDoesNotLand()
    {
        var plan = new Scene(Heights.Steep).PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.NotLanding, Assert.Single(plan.OpenSteps).Cause);
    }

    [Fact]
    public void Plan_TheBatterTreadsOnSomething_LeavesAStepThatTreads()
    {
        var scene = new Scene(Heights.HighEast) { Around = { Occupied = cell => cell == Cell(EdgeX + 1, Row) } };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.Treads, Assert.Single(plan.OpenSteps).Cause);
    }

    [Fact]
    public void Plan_TheBatterUndermineAWall_LeavesAStepThatLosesSupport()
    {
        var wall = new StandingWall(Cell(EdgeX + 2, Row), new Elevation(Ground + Metre), new Elevation(Ground + Metre + 5_000), StepDirection.East);
        var scene = new Scene(Heights.HighEast) { Walls = [wall] };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.LosesSupport, Assert.Single(plan.OpenSteps).Cause);
    }

    // CA-93i (the calculation): water on a cell the cut would dig.
    [Fact]
    public void Plan_ACellTheCutWouldDigIsUnderWater_LeavesAStepUnderWater()
    {
        var scene = new Scene(Heights.HighEast) { Around = { Water = cell => cell == Cell(EdgeX + 1, Row) } };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: 0);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.UnderWater, Assert.Single(plan.OpenSteps).Cause);
    }

    // CA-93i: a fill goes over water, as filling is allowed in it.
    [Fact]
    public void Plan_AFillOverWater_IsPlanned()
    {
        var scene = new Scene(Heights.HighWest) { Around = { Water = _ => true } };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: long.MaxValue);

        Assert.Empty(plan.OpenSteps);
        Assert.NotEmpty(plan.Batters);
    }

    // CA-94h (the calculation): a stockpile with water under the batter.
    [Fact]
    public void Plan_AWetStockpileUnderTheBatter_LeavesAStepUnderWater()
    {
        var scene = new Scene(Heights.HighWest) { Around = { WetStockpile = cell => cell == Cell(EdgeX + 1, Row) } };

        var plan = scene.PlanOne(Cell(EdgeX, Row), earthCm3: long.MaxValue);

        Assert.Empty(plan.Batters);
        Assert.Equal(OpenStepCause.UnderWater, Assert.Single(plan.OpenSteps).Cause);
    }

    // D122: a cell two borders share goes to one that is closed, so a rejected border takes none from the other.
    [Fact]
    public void Plan_ABorderIsRejected_TheOtherOneKeepsTheCellsTheyShare()
    {
        var (first, second) = (Cell(EdgeX, Row), Cell(EdgeX, Row + 1));
        var alone = new Scene(Heights.HighEast).PlanOne(second, earthCm3: 0);
        var treadOnTheFirstOnly = Cell(EdgeX + 1, Row - 1);
        var scene = new Scene(Heights.HighEast) { Around = { Occupied = cell => cell == treadOnTheFirstOnly } };

        var plan = scene.Plan([first, second], earthCm3: 0);

        Assert.Equal(OpenStepCause.Treads, Assert.Single(plan.OpenSteps).Cause);
        Assert.Equal(
            alone.Batters.SelectMany(batter => batter.Cells).Select(cell => cell.Cell),
            plan.Batters.SelectMany(batter => batter.Cells).Select(cell => cell.Cell));
    }

    // CA-76c: 25.00 degrees is no vertical drop; 25.01 is.
    [Theory]
    [InlineData(25.00, false)]
    [InlineData(25.01, true)]
    public void HasVerticalDrop_ComparesTheSlopeWithTheSteepestEarth(double slopeDeg, bool expected)
    {
        var rise = ColumnGround.RisePerM(slopeDeg) * 1.0;

        Assert.Equal(expected, OpenSteps.HasVerticalDrop(rise, runM: 1.0, limitDeg: 25.00));
    }

    private static HashSet<CellIndex> Kept(int rows) =>
        [.. Enumerable.Range(Row - (rows / 2), rows).Select(z => Cell(EdgeX, z))];

    // The level each cell of the row ends at, by x.
    private static Dictionary<int, int> LevelsInRow(ClosingPlan plan) => plan.Batters
        .SelectMany(batter => batter.Cells)
        .Where(cell => Shape.CellAt(cell.Cell).Z == Row)
        .ToDictionary(cell => Shape.CellAt(cell.Cell).X, cell => cell.Target.Units);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Substrate Make(SubstrateType type, int angle) => new()
    {
        Type = type,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = angle,
    };

    private enum Heights
    {
        HighEast,
        HighWest,
        FillThenCut,
        Steep,
    }

    private sealed class Around : IClosingSurroundings
    {
        public Func<CellIndex, bool> Roads { get; set; } = _ => false;

        public Func<CellIndex, bool> Occupied { get; set; } = _ => false;

        public Func<CellIndex, bool> Water { get; set; } = _ => false;

        public Func<CellIndex, bool> WetStockpile { get; set; } = _ => false;

        public bool IsRoad(CellIndex cell) => Roads(cell);

        public bool IsOccupied(CellIndex cell) => Occupied(cell);

        public bool IsUnderWater(CellIndex cell) => Water(cell);

        public bool HasWetStockpile(CellIndex cell) => WetStockpile(cell);

        public bool CanEmptyUnder(IReadOnlySet<CellIndex> cells) => true;
    }

    private sealed class Scene
    {
        private readonly TerrainGrid _terrain;

        public Scene(Heights heights, int rise = Metre, int? rockFrom = null) =>
            _terrain = TerrainOf(heights, rise, rockFrom);

        public Around Around { get; } = new();

        public StandingWall[] Walls { get; init; } = [];

        // The cells that are not kept are the order's, on the other side of the edge.
        public ClosingPlan Plan(HashSet<CellIndex> kept, long earthCm3)
        {
            var unfinished = Enumerable.Range(0, Side * Side)
                .Select(at => new CellIndex(at))
                .Where(cell => !kept.Contains(cell) && Shape.CellAt(cell).X > EdgeX)
                .ToHashSet();
            var request = new ClosingRequest(kept, unfinished, new StandingWalls(Shape, Walls), earthCm3);

            return new ClosingBatters(_terrain, Substrates, TerraformingSamples.Parameters, Around).Plan(request);
        }

        public ClosingPlan PlanOne(CellIndex kept, long earthCm3) => Plan([kept], earthCm3);

        private static TerrainGrid TerrainOf(Heights heights, int rise, int? rockFrom)
        {
            var count = Side * Side;
            var surface = new int[count];
            var topLayer = Enumerable.Repeat(SiltId, count).ToArray();
            var bottom = Enumerable.Repeat(SiltId, count).ToArray();
            var bottomTop = Enumerable.Repeat(Ground - (10 * Metre), count).ToArray();
            for (var at = 0; at < count; at++)
            {
                var (x, z) = (at % Side, at / Side);
                surface[at] = Ground + HeightOf(heights, x, z, rise);
                if (rockFrom is { } from && x > EdgeX)
                {
                    bottom[at] = RockId;
                    bottomTop[at] = from;
                    topLayer[at] = rockFrom >= surface[at] - Metre && rockFrom < surface[at] ? SiltId : RockId;
                }
            }

            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["rock", "silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = topLayer,
                BottomSubstrate = bottom,
                BottomTop = bottomTop,
                Occupancy = new byte[count],
            });
        }

        private static int HeightOf(Heights heights, int x, int z, int rise) => heights switch
        {
            Heights.HighEast => x > EdgeX ? rise : 0,
            Heights.HighWest => x > EdgeX ? 0 : Metre,
            Heights.FillThenCut => z < 20 ? (x > EdgeX ? 0 : Metre) : (x > EdgeX ? Metre : 0),
            _ => x > EdgeX ? (x - EdgeX) * Metre : 0,
        };
    }
}
