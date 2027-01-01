using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The ditch of each cell and the chunks marked by them (obras hidráulicas 007; ADR-0020 D1 and D3), read on the
/// twin that keeps them up to date.
/// </summary>
public sealed class DitchCellsTests
{
    private const int Side = 16;
    private const int BedUnits = 100_000;
    private const long WaterPerElevationUnit = 4;

    // 0.5 m wide, 2 m long and 0.3 m deep.
    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);
    private static readonly GridShape Shape = new(Side, Side, 4);

    [Fact]
    public void StraightChain_GivesOneSquareMetreInTheMiddleCell()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5)), Put(East(5, 5)));

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var ditch));
        Assert.Equal(10_000, ditch.AreaCm2);
        Assert.Equal((BedUnits - 3_000) * WaterPerElevationUnit, ditch.Floor);
    }

    [Fact]
    public void EndCell_HasTheWholeOfItsOnlyFace()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5), Ditch with { LengthCm = 141 }));

        Assert.True(solver.Ditches.TryGet(Cell(3, 5), out var end));
        Assert.Equal(50 * 141, end.AreaCm2);
    }

    [Fact]
    public void Floor_IsTheLowestBedOfTheFaces_EachBelowTheLowerOfItsCells()
    {
        var bed = FlatBed();
        bed[Cell(3, 5).Value] = new Elevation(BedUnits - 500);
        using var solver = NewSolver(bed);

        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5), Ditch with { BedUnits = 3_200 }));

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var ditch));
        Assert.Equal((BedUnits - 3_500) * WaterPerElevationUnit, ditch.Floor);
    }

    // In the hollow of a mouth the bed of the face is above the cell: the ditch holds nothing there.
    [Fact]
    public void Floor_IsNeverAboveTheCell()
    {
        var bed = FlatBed();
        bed[Cell(3, 5).Value] = new Elevation(BedUnits - 10_000);
        using var solver = NewSolver(bed);

        Step(solver, 1, Put(East(3, 5), Ditch with { BedUnits = -7_000 }));

        Assert.True(solver.Ditches.TryGet(Cell(3, 5), out var hollow));
        var cellBed = (BedUnits - 10_000) * WaterPerElevationUnit;
        Assert.Equal(cellBed, hollow.Floor);

        // 0.5 m of water over the cell.
        Assert.Equal(
            cellBed + (ChannelTestSolver.UnitsPerMetre / 2),
            DitchLevel.Surface(cellBed, ChannelTestSolver.UnitsPerMetre / 2, hollow));
    }

    // [PREGUNTA: aplicada la recomendada de ADR-0020 D1: sin medir con agua (OH11)].
    [Fact]
    public void Junction_UsesTheSameFormula()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5)), Put(South(4, 5)));

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var ditch));
        Assert.Equal(15_000, ditch.AreaCm2);
    }

    // Obras hidráulicas 055: long faces of a weaving stroke cover more than there is in plan. 3 of 1 × 3 m are 4.5 m²,
    // half of what they cover; the cell has 4.
    [Theory]
    [InlineData(200, 30_000)]
    [InlineData(266, 39_900)]
    [InlineData(267, 40_000)]
    [InlineData(300, 40_000)]
    [InlineData(511, 40_000)]
    public void Junction_IsNeverLargerThanItsCell(int lengthCm, long areaCm2)
    {
        var face = Ditch with { WidthCm = 100, LengthCm = (ushort)lengthCm };
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5), face), Put(East(4, 5), face), Put(South(4, 5), face));

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var ditch));
        Assert.Equal(areaCm2, ditch.AreaCm2);
    }

    [Fact]
    public void EndCell_IsNeverLargerThanItsCell()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5), Ditch with { WidthCm = 100, LengthCm = 500 }));

        Assert.True(solver.Ditches.TryGet(Cell(3, 5), out var end));
        Assert.Equal(40_000, end.AreaCm2);
    }

    // Obras hidráulicas 054: the faces among which the water of the ditch is shared.
    [Fact]
    public void Carriers_AreTheFacesThatWaterCanTake()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5)), Put(South(4, 4)), Put(South(4, 5)));

        Assert.Equal((1, 4), (CarriersOf(solver, 3, 5), CarriersOf(solver, 4, 5)));
    }

    [Fact]
    public void AnOpenEnd_IsACarrier_AndAShutGateIsNotUntilItOpens()
    {
        using var solver = NewSolver();

        Step(
            solver, 1, Put(East(3, 5), Ditch with { OpeningPermille = 0 }), Put(East(4, 5)),
            Put(South(4, 5), Ditch with { IsOpenEnd = true }));
        Assert.Equal((0, 2), (CarriersOf(solver, 3, 5), CarriersOf(solver, 4, 5)));

        Step(solver, 2, Put(East(3, 5)));
        Assert.Equal((1, 3), (CarriersOf(solver, 3, 5), CarriersOf(solver, 4, 5)));
    }

    [Fact]
    public void AFaceOnTheBorder_IsNoCarrier()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(Side - 2, 5)), Put(East(Side - 1, 5)));

        Assert.Equal(1, CarriersOf(solver, Side - 1, 5));
    }

    private static int CarriersOf(CpuWaterSolver solver, int x, int z)
    {
        Assert.True(solver.Ditches.TryGet(Cell(x, z), out var ditch));

        return ditch.Carriers;
    }

    [Fact]
    public void FaceOnTheBorder_CountsForItsOnlyCell()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(Side - 1, 5)));

        Assert.True(solver.Ditches.TryGet(Cell(Side - 1, 5), out var ditch));
        Assert.Equal(10_000, ditch.AreaCm2);
        Assert.False(solver.Ditches.TryGet(Cell(0, 6), out _));
    }

    // Obras hidráulicas 046: the open faces of an end take water out, they are no more ditch.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void OpenFacesOfAnEnd_AddNothingToItsSurfaceInPlan(int open)
    {
        using var solver = NewSolver();
        var sides = new[] { East(5, 5), South(5, 4), South(5, 5) }.Take(open)
            .Select(face => Put(face, Ditch with { IsOpenEnd = true }));

        Step(solver, 1, [Put(East(4, 5)), .. sides]);

        Assert.True(solver.Ditches.TryGet(Cell(5, 5), out var end));
        Assert.Equal(10_000, end.AreaCm2);
        Assert.Equal((BedUnits - 3_000) * WaterPerElevationUnit, end.Floor);
    }

    [Fact]
    public void ACellWithOnlyOpenFaces_HasASurfaceAndNoDitchBelowIt()
    {
        var bed = FlatBed();
        bed[Cell(6, 5).Value] = new Elevation(BedUnits - 10_000);
        using var solver = NewSolver(bed);
        var open = Ditch with { BedUnits = -7_000, IsOpenEnd = true };

        Step(solver, 1, Put(East(4, 5)), Put(East(5, 5), open));

        Assert.True(solver.Ditches.TryGet(Cell(6, 5), out var beyond));
        Assert.Equal(10_000, beyond.AreaCm2);
        Assert.Equal((BedUnits - 10_000) * WaterPerElevationUnit, beyond.Floor);
    }

    // OH10: the trench stays with the gate shut.
    [Fact]
    public void ShutGate_KeepsTheNominalWidth()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(3, 5), Ditch with { OpeningPermille = 0 }));

        Assert.True(solver.Ditches.TryGet(Cell(3, 5), out var ditch));
        Assert.Equal(10_000, ditch.AreaCm2);
    }

    [Fact]
    public void ChangeAndRemoval_UpdateTheTouchedCells()
    {
        using var solver = NewSolver();
        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5)));

        Step(solver, 2, Put(East(3, 5), Ditch with { WidthCm = 100 }), ChannelEdit.Removal(East(4, 5)));

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var ditch));
        Assert.Equal(20_000, ditch.AreaCm2);
        Assert.False(solver.Ditches.TryGet(Cell(5, 5), out _));
    }

    [Fact]
    public void ElevationEdit_MovesTheFloorsOfTheFacesOfTheCell()
    {
        using var solver = NewSolver();
        Step(solver, 1, Put(East(3, 5)), Put(East(4, 5)));

        solver.BeginStep(
            2,
            new WaterStepInput { ElevationEdits = [new(Cell(3, 5), new Elevation(BedUnits - 1_000))] },
            1);
        solver.Advance(1);

        Assert.True(solver.Ditches.TryGet(Cell(4, 5), out var neighbour));
        Assert.Equal((BedUnits - 4_000) * WaterPerElevationUnit, neighbour.Floor);
    }

    [Fact]
    public void Load_ForgetsTheDitchesAndTheMarks()
    {
        using var solver = NewSolver();
        Step(solver, 1, Put(East(3, 5)));

        solver.Load(new WaterState(Shape));

        Assert.False(solver.Ditches.TryGet(Cell(3, 5), out _));
        Assert.Empty(Marked(solver));
    }

    [Fact]
    public void NoChannels_NoChunkIsMarked()
    {
        using var solver = NewSolver();
        Assert.Empty(Marked(solver));

        Step(solver, 1, Put(East(3, 5)));
        Step(solver, 2, ChannelEdit.Removal(East(3, 5)));

        Assert.Empty(Marked(solver));
    }

    // The face takes the cells of x = 9 and 10 of chunk 2 of the first row, which starts at x = 8: chunk 1 ends at
    // x = 7, two cells from the first, and chunk 3 starts at x = 12, two cells from the second.
    [Fact]
    public void Chunk_IsMarkedByADitchTwoCellsAway_AndNotThree()
    {
        using var solver = NewSolver();

        Step(solver, 1, Put(East(9, 1)));
        Assert.Equal([1, 2, 3], Marked(solver).Where(chunk => chunk < Shape.ChunksX));

        Step(solver, 2, ChannelEdit.Removal(East(9, 1)), Put(East(10, 1)));
        Assert.Equal([2, 3], Marked(solver).Where(chunk => chunk < Shape.ChunksX));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Incremental_IsTheSameAsDerivedAtOnce(int seed)
    {
        var random = new Random(seed);
        var table = new SortedDictionary<int, ChannelFace>();
        using var incremental = NewSolver();
        for (var step = 1; step <= 200; step++)
        {
            // A small square, so that faces share cells and many edits hit a face that already has a row.
            var cell = Cell(random.Next(4, 10), random.Next(4, 10));
            var face = random.Next(2) == 0 ? Shape.EastFace(cell) : Shape.SouthFace(cell);
            if (table.ContainsKey(face.Value) && random.Next(2) == 0)
            {
                table.Remove(face.Value);
                Step(incremental, step, ChannelEdit.Removal(face));
            }
            else
            {
                var channel = Ditch with
                {
                    WidthCm = (ushort)(random.Next(1, 3) * 50),
                    BedUnits = random.Next(2_000, 4_000),
                    LengthCm = (ushort)random.Next(150, 283),
                };
                table[face.Value] = channel;
                Step(incremental, step, Put(face, channel));
            }
        }

        using var atOnce = NewSolver();
        Step(atOnce, 1, [.. table.Select(row => Put(new FaceIndex(row.Key), row.Value))]);

        Assert.NotEmpty(Ditches(atOnce));
        Assert.Equal(Ditches(atOnce), Ditches(incremental));
        Assert.Equal(Marked(atOnce), Marked(incremental));
    }

    private static List<(int Cell, DitchCell Ditch)> Ditches(CpuWaterSolver solver)
    {
        var found = new List<(int, DitchCell)>();
        for (var cell = 0; cell < Shape.CellCount; cell++)
        {
            if (solver.Ditches.TryGet(new CellIndex(cell), out var ditch))
            {
                found.Add((cell, ditch));
            }
        }

        return found;
    }

    private static int[] Marked(CpuWaterSolver solver) =>
        [.. Enumerable.Range(0, Shape.ChunkCount).Where(solver.Ditches.IsMarked)];

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static FaceIndex East(int x, int z) => Shape.EastFace(Cell(x, z));

    private static FaceIndex South(int x, int z) => Shape.SouthFace(Cell(x, z));

    private static ChannelEdit Put(FaceIndex face) => new(face, Ditch);

    private static ChannelEdit Put(FaceIndex face, ChannelFace channel) => new(face, channel);

    private static Elevation[] FlatBed()
    {
        var bed = new Elevation[Shape.CellCount];
        Array.Fill(bed, new Elevation(BedUnits));

        return bed;
    }

    private static CpuWaterSolver NewSolver(Elevation[]? bed = null)
    {
        var solver = new CpuWaterSolver(Shape, bed ?? FlatBed(), WaterTestValley.Parameters, WaterTestValley.Runner);
        solver.Load(new WaterState(Shape));

        return solver;
    }

    private static void Step(CpuWaterSolver solver, long step, params ChannelEdit[] edits)
    {
        Array.Sort(edits, (left, right) => left.Face.Value.CompareTo(right.Face.Value));
        solver.BeginStep(step, new WaterStepInput { ChannelEdits = edits }, 1);
        solver.Advance(1);
    }
}
