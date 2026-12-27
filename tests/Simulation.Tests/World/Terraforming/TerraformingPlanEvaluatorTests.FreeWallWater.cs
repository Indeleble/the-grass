using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 088d: the dam of the evaluator in a channel the water cannot go round, so that it
// fills up to the crown and spills over it.
public sealed partial class TerraformingPlanEvaluatorTests
{
    private const int DamColumn = 30;
    private const int BasinStart = 20;
    private const int HalfChannel = 2;
    private const int DamHeight = Metre;
    private const int WaterPerUnit = WaterTestValley.UnitsPerMetre / Metre;

    // CA-01b of hydrology, the level of a sheet: 3 mm.
    private const int LevelTolerance = 3 * Metre / 1_000;

    // A rise of 25 mm a step all over the basin, 40 steps up to the crown: poured at one end, it would slosh over the
    // wall before the basin is full.
    private const int PouredPerCell = 1_000;
    private const int PourSteps = 70;

    // Straight across, and on a diagonal.
    [Theory]
    [InlineData(0)]
    [InlineData(HalfChannel)]
    public void AFreeWallAcrossANarrowValley_HoldsTheWaterUpToItsCrownAndSpillsTheRest(int lean)
    {
        var world = new World(NarrowValley);
        var from = Centre(DamColumn - lean, Row - HalfChannel);
        var to = Centre(DamColumn + lean, Row + HalfChannel);
        var wall = Assert.Single(world.PlannedWallsOf(FreeWall(DamHeight, Stroke(from, to))));
        var crown = wall.FlatCrown!.Value.Units;
        Raise(world.Terrain, wall);
        using var valley = new WaterTestValley(
            Side, Side, (x, z) => (double)world.Terrain.Effective(Cell(x, z)).Units / Metre, (_, _) => 0);
        var basin = Channel(BasinStart, DamColumn - lean - 1).Except(wall.Cells).ToList();
        var pour = new WaterStepInput
        {
            RiverInflows = [.. basin.OrderBy(cell => cell.Value).Select(cell => new WaterDeposit(cell, PouredPerCell))],
        };
        var pastTheWall = Channel(DamColumn + HalfChannel + 1, Side - 1).ToList();
        var levels = new List<int>();

        for (var step = 0; step < PourSteps; step++)
        {
            valley.Run(1, _ => pour);
            var water = valley.Water();
            levels.Add(basin.Max(cell => world.Terrain.Surface(cell).Units + (water[cell.Value] / WaterPerUnit)));
            var isPast = pastTheWall.Any(cell => water[cell.Value] > 0);

            Assert.False(isPast && levels.Max() < crown - LevelTolerance, $"step {step}: the water gets past at {levels[^1]}, under {crown}");
        }

        // It would stand a metre higher if nothing went over the crown.
        Assert.InRange(levels[^1], crown - LevelTolerance, crown + (DamHeight / 10));
        Assert.InRange(levels[^1] - levels[^20], -LevelTolerance, LevelTolerance);
        Assert.Contains(pastTheWall, cell => valley.Water()[cell.Value] > 0);
    }

    // A channel between hills far over the crown, with a drop past the wall that takes what spills.
    private static int NarrowValley(int x, int z) => x < BasinStart || Math.Abs(z - Row) > HalfChannel
        ? Ground + (4 * Metre)
        : x > DamColumn + HalfChannel ? Ground - (3 * Metre) : Ground;

    private static IEnumerable<CellIndex> Channel(int fromX, int toX) =>
        from z in Enumerable.Range(Row - HalfChannel, (2 * HalfChannel) + 1)
        from x in Enumerable.Range(fromX, toX - fromX + 1)
        select Cell(x, z);

    // What a finished wall does to the ground the water sees (ApplySegmentHandler).
    private static void Raise(TerrainGrid terrain, PlannedWall wall) =>
        new TerrainEditor(terrain).Apply(TerrainEdit.ObstacleRise(
            wall.Sections.Select(section => new CellThickness(section.Cell, section.Crown.Units - section.Base.Units))
                .ToArray()));
}
