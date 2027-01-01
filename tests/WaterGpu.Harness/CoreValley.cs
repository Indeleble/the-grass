using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// A valley for the cases of the core of a GPU step (hydrology 029b): its grid, its bed, the water it starts with
/// and the parameters of its solvers. The maps are those of the probes of the twin (FilmActivationTests,
/// FaceCarryTests): 32 × 32 cells of 2 m in chunks of 8.
/// </summary>
internal sealed record CoreValley(GridShape Shape, Elevation[] Bed, WaterState Start, WaterSolverParameters Parameters)
{
    public const int UnitsPerMetre = 40_000;
    public const int Side = 32;
    public const int ChunkSide = 8;
    private const int ElevationUnitsPerMetre = 10_000;

    // Those of the tests of the twin (WaterTestValley).
    public static readonly WaterSolverParameters TwinParameters = new()
    {
        StepSeconds = 60,
        CflAlpha = new Ratio(17, 20),
        CflSurfaceFactor = new Ratio(7, 10),
        CflChannelFactor = new Ratio(8, 10),
        MinSubsteps = 2,
        ActivationPeriodSubsteps = 4,
        DiffusionTheta = new Ratio(9, 10),
        ManningRoughness = new Ratio(35, 1000),
        MinFlowDepthMetres = new Ratio(1, 10_000),
        MinChannelFaceLengthMetres = new Ratio(1, 1),
    };

    /// <summary>The most water a cell can hold and still be a film, as the twin reckons it.</summary>
    public int FilmUnits => new WaterKernelCoefficients(Parameters, 1).FilmUnits;

    public static CoreValley Of(
        Func<int, int, double> bedMetres, Func<int, int, double> depthMetres, WaterSolverParameters? parameters = null,
        int side = Side)
    {
        var shape = new GridShape(side, side, ChunkSide);
        var bed = new Elevation[shape.CellCount];
        var start = new WaterState(shape);
        for (var i = 0; i < shape.CellCount; i++)
        {
            var cell = shape.CellAt(new CellIndex(i));
            bed[i] = new Elevation((int)Math.Round(bedMetres(cell.X, cell.Z) * ElevationUnitsPerMetre));
            start.SetWater(new CellIndex(i), (int)Math.Round(depthMetres(cell.X, cell.Z) * UnitsPerMetre));
        }

        return new CoreValley(shape, bed, start, parameters ?? TwinParameters);
    }

    // P1: a dam of 2 m breaks on a 25 % slope with a step of 3 m.
    public static CoreValley DamBreak(WaterSolverParameters? parameters = null, int side = Side) =>
        Of((_, z) => (0.5 * (side - z)) + (z < side / 2 ? 3 : 0), (_, z) => z < 4 ? 2 : 0, parameters, side);

    // P5: a 2 % slope towards the east, under 1 cm of water.
    public static CoreValley DrainingSlope(WaterSolverParameters? parameters = null) =>
        Of((x, _) => 0.04 * (Side - x), (_, _) => 0.01, parameters);

    public static CellIndex[] EastColumn(GridShape shape) =>
        Enumerable.Range(0, shape.HeightCells)
            .Select(z => new CellIndex((z * shape.WidthCells) + shape.WidthCells - 1))
            .ToArray();

    public CellIndex Cell(int x, int z) => new((z * Shape.WidthCells) + x);

    public GpuWaterSolver NewGpu(bool computeEveryChunk = false) =>
        new(Shape, Bed, Parameters) { ComputeEveryChunk = computeEveryChunk };

    public CpuWaterSolver NewCpu(int partitions = 1) => new(Shape, Bed, Parameters, new PartitionRunner(partitions));

    /// <summary>The bed in units of water, as the summarizer takes it.</summary>
    public static long[] BedUnits(Elevation[] bed) =>
        bed.Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit).ToArray();

    /// <summary>The summary of the water it starts with, without ditches.</summary>
    public WaterChunkSummary StartSummary() => new(0, WaterChunkSummarizer.Summarize(Start, BedUnits(Bed)));

    /// <summary>The substeps the simulation would give a step after this state (one chunk with its deepest cell).
    /// </summary>
    public int SubstepsAfter(WaterState state)
    {
        var deepest = Water(state).Max();

        return WaterSubstepPlanner.Plan(
            new WaterChunkSummary(0, [new ChunkWater((deepest + 3) / 4, deepest, 1, new Elevation(0))]), Parameters);
    }

    /// <summary>What the inputs of a step bring: deposits, river and rain (transfers add nothing).</summary>
    public long Arrived(WaterStepInput input) =>
        input.Deposits.Concat(input.RiverInflows).Sum(deposit => (long)deposit.Units)
        + input.Rain.Sum(fall => (long)fall.UnitsPerCell * Shape.CellCount);

    public static int[] Water(WaterState state) =>
        Enumerable.Range(0, state.Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell))).ToArray();

    public static long Total(WaterState state) => Water(state).Sum(units => (long)units);

    /// <summary>
    /// A cell deeper than 5 cm is wet: the measure with which the thresholds of ADR-0001 were taken (the IoU of
    /// the extent above 5 cm of spike-agua-gpu-multirresolucion and S-7 P5). Above a film, the float of the GPU
    /// and the double of the twin part by one unit at the edge of every sheet.
    /// </summary>
    public const int WetUnits = UnitsPerMetre / 20;

    /// <summary>Intersection over union of the cells above <paramref name="wet"/> units; 1 if neither has any.
    /// </summary>
    public static double WetIoU(WaterState expected, WaterState actual, int wet)
    {
        var (a, b) = (Water(expected), Water(actual));
        var both = 0;
        var either = 0;
        for (var cell = 0; cell < a.Length; cell++)
        {
            both += a[cell] > wet && b[cell] > wet ? 1 : 0;
            either += a[cell] > wet || b[cell] > wet ? 1 : 0;
        }

        return either == 0 ? 1 : (double)both / either;
    }

    /// <summary>The remainders of a state; each has to stay below one unit of 2⁻³⁰.</summary>
    public static IEnumerable<int> Remainders(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return remainders;
    }

    /// <summary>The flow bits and remainders of the faces of the given cells.</summary>
    public static IEnumerable<(uint Flow, int Remainder)> FacesOf(WaterState state, IEnumerable<int> cells)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return cells.SelectMany(cell => new[] { cell * 2, (cell * 2) + 1 })
            .Select(face => (flows[face], remainders[face]));
    }
}
