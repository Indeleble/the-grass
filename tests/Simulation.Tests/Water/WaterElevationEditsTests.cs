using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// The elevation edits of a step (hidrologia rule 15, agua-nucleo §7): a walled depression of 6 x 6 cells with
// 1 m of water, edited through the terrain grid.
public class WaterElevationEditsTests
{
    private const int Side = 8;
    private const int Metre = 10_000;
    private const int Floor = 10 * Metre;
    private const int Rim = 15 * Metre;
    private const int Water = 40_000;

    // A rise or a fill that ends half a metre above the water.
    private const int AboveTheWater = 3 * Metre / 2;

    // A film this thin does not move: the minimum flow depth of the parameters, 0.1 mm.
    private const int Film = 4;

    private const int RestSteps = 200;

    // A corner of the depression, so that only two of its faces lead to water.
    private static readonly int Corner = At(1, 1);
    private static readonly int[] WetNeighbours = [At(2, 1), At(1, 2)];

    private static readonly GridShape Shape = new(Side, Side, Side);

    [Fact]
    public void ChangedCells_BecomeEditsWithTheEffectiveBed_InCellOrderAndOnce()
    {
        var grid = Grid();
        Raise(grid, (20, Metre));

        var edits = WaterElevationEdits.From(grid, [new(20), new(9), new(20)]);

        Assert.Equal(
            [new BedElevationEdit(new(9), new(Floor)), new BedElevationEdit(new(20), new(Floor + Metre))], edits);
    }

    // CA-19a
    [Fact]
    public void TwoOrdersOfArrival_GiveTheSameWater()
    {
        using var first = Loaded(Grid());
        using var second = Loaded(Grid());
        var grid = Grid();
        Raise(grid, (Corner, AboveTheWater), (At(4, 4), Metre / 2));

        Step(first, 1, WaterElevationEdits.From(grid, [new(Corner), new(At(4, 4))]));
        Step(second, 1, WaterElevationEdits.From(grid, [new(At(4, 4)), new(Corner)]));

        Assert.Equal(Depths(first), Depths(second));
        Assert.Equal(InitialTotal, Depths(first).Sum());
        Assert.NotEqual(Water, Depths(first)[Corner]);
    }

    // CA-19b: with still water nothing moves, so what moves in this step comes from the new bed.
    [Fact]
    public void TheStepThatBringsTheEdit_AlreadyUsesTheNewBed()
    {
        var grid = Grid();
        using var solver = Loaded(grid);
        Step(solver, 1, []);
        Assert.Equal(Water, Depths(solver)[Corner]);

        Raise(grid, (Corner, Metre / 2));
        Step(solver, 2, WaterElevationEdits.From(grid, Published(grid, 2)));

        Assert.True(Depths(solver)[Corner] < Water);
    }

    // CA-19c (a fill) and CA-19i (a wall) are the same edit of the effective bed.
    [Fact]
    public void RaisingAWetCell_KeepsItsWaterAndLeavesTheOtherSheetsAlone()
    {
        var grid = Grid();
        using var solver = Loaded(grid);
        var before = Depths(solver);
        Raise(grid, (Corner, AboveTheWater));

        // One substep: water crosses one face at most.
        Step(solver, 1, WaterElevationEdits.From(grid, Published(grid, 1)), substeps: 1);

        var after = Depths(solver);
        var gained = WetNeighbours.Sum(cell => after[cell] - before[cell]);
        Assert.Equal(before[Corner] - after[Corner], gained);
        Assert.InRange(after[Corner], Water / 2, Water - 1);
        Assert.All(
            Enumerable.Range(0, Shape.CellCount).Except(WetNeighbours.Append(Corner)),
            cell => Assert.Equal(before[cell], after[cell]));
    }

    // CA-19c and CA-19i
    [Trait("Category", "Slow")]
    [Fact]
    public void RaisedCell_DrainsThroughItsFacesUntilDryAndNoWaterIsLost()
    {
        var grid = Grid();
        using var solver = Loaded(grid);
        Raise(grid, (Corner, AboveTheWater));
        var edits = WaterElevationEdits.From(grid, Published(grid, 1));

        for (var step = 1; step <= RestSteps; step++)
        {
            Step(solver, step, step == 1 ? edits : []);
            Assert.Equal(InitialTotal, Depths(solver).Sum());
        }

        Assert.InRange(Depths(solver)[Corner], 0, Film);
    }

    // CA-19h: a fill over wet cells, a cut under the sheet and a wall in wet cells, all in one step.
    [Fact]
    public void NoEdit_IsRejectedForTheWaterThereIs()
    {
        var grid = Grid();
        using var solver = Loaded(grid);
        CellIndex[] changed = [new(At(2, 2)), new(At(4, 4)), new(At(6, 6))];
        Raise(grid, (At(2, 2), AboveTheWater), (At(6, 6), 3 * Metre));
        var edits = WaterElevationEdits.From(grid, changed)
            .Select(edit => edit.Cell.Value == At(4, 4) ? edit with { Bed = new(Floor - Metre) } : edit)
            .ToArray();

        Step(solver, 1, edits);

        var after = Depths(solver);
        Assert.Equal(InitialTotal, after.Sum());
        Assert.True(after[At(4, 4)] > Water);
        Assert.True(after[At(2, 2)] < Water);
    }

    [Fact]
    public void EditBeyondTheMap_IsRejected()
    {
        using var solver = Loaded(Grid());
        var input = new WaterStepInput { ElevationEdits = [new(new(Shape.CellCount), new(Floor))] };

        Assert.Throws<ArgumentOutOfRangeException>(() => solver.BeginStep(1, input, 1));
    }

    private static int InitialTotal => (Side - 2) * (Side - 2) * Water;

    private static int At(int x, int z) => (z * Side) + x;

    private static bool IsRim(int cell) => cell % Side is 0 or Side - 1 || cell / Side is 0 or Side - 1;

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Shape.CellCount).ToArray();

    private static TerrainGrid Grid()
    {
        var surface = Enumerable.Range(0, Shape.CellCount).Select(cell => IsRim(cell) ? Rim : Floor).ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["substrate.earth"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = Filled((byte)0),
            BottomSubstrate = Filled((byte)0),
            BottomTop = Filled(Floor - (3 * Metre)),
            Occupancy = Filled((byte)0),
        });
    }

    private static void Raise(TerrainGrid grid, params (int Cell, int Units)[] rises)
    {
        var editor = new TerrainEditor(grid);
        var edit = TerrainEdit.ObstacleRise(
            rises.Select(rise => new CellThickness(new CellIndex(rise.Cell), rise.Units)).ToArray());

        Assert.True(editor.CanApply(edit, out _));
        Assert.Empty(editor.Apply(edit));
    }

    private static CellIndex[] Published(TerrainGrid grid, long step)
    {
        var context = default(StepContext) with { Step = step };
        grid.ChangeRecorder.Run(in context);

        return grid.ChangeRecorder.Changes.ChangedCells.ToArray();
    }

    private static CpuWaterSolver Loaded(TerrainGrid grid)
    {
        var bed = Enumerable.Range(0, Shape.CellCount).Select(cell => grid.Effective(new CellIndex(cell))).ToArray();
        var solver = new CpuWaterSolver(Shape, bed, WaterTestValley.Parameters, WaterTestValley.Runner);
        var state = new WaterState(Shape);
        foreach (var cell in Enumerable.Range(0, Shape.CellCount).Where(cell => !IsRim(cell)))
        {
            state.SetWater(new CellIndex(cell), Water);
        }

        solver.Load(state);

        return solver;
    }

    // 200 substeps of 0.3 s are stable for the 1 m of this depression.
    private static void Step(
        CpuWaterSolver solver, long step, System.Collections.Generic.IReadOnlyList<BedElevationEdit> edits,
        int substeps = 200)
    {
        solver.BeginStep(step, new WaterStepInput { ElevationEdits = edits }, substeps);
        solver.Advance(substeps);
    }

    private static int[] Depths(CpuWaterSolver solver)
    {
        var state = solver.ExportState();

        return Enumerable.Range(0, Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell))).ToArray();
    }
}
