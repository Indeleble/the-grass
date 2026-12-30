using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A small hand-made map run by the CPU twin, with the substeps of each step taken from the planner and the
/// summary of the step before. Levels and depths are in metres; water in units of 0.1 L (0.025 mm of depth).
/// </summary>
internal sealed class WaterTestValley : IDisposable
{
    public const int UnitsPerMetre = 40_000;

    // One per solver, as a runner takes one section at a time; with one thread it starts none, so it is not
    // disposed.
    public static PartitionRunner Runner => new(1);

    public static readonly WaterSolverParameters Parameters = new()
    {
        StepSeconds = 60,
        CflAlpha = new Ratio(17, 20),
        CflSurfaceFactor = new Ratio(7, 10),
        CflChannelFactor = new Ratio(8, 10),
        MinSubsteps = 2,
        // The test maps have chunks of one cell, and the period cannot be longer than a chunk.
        ActivationPeriodSubsteps = 1,
        DiffusionTheta = new Ratio(9, 10),
        ManningRoughness = new Ratio(35, 1000),
        MinFlowDepthMetres = new Ratio(1, 10_000),
        MinChannelFaceLengthMetres = new Ratio(1, 1),
    };

    private readonly CpuWaterSolver _solver;
    private readonly GridShape _shape;
    private readonly WaterSolverParameters _parameters;
    private WaterChunkSummary _summary;
    private long _step;

    public WaterTestValley(
        int width,
        int height,
        Func<int, int, double> bedMetres,
        Func<int, int, double> depthMetres,
        WaterSolverParameters? parameters = null)
    {
        // The largest chunk up to the one of data/ that fits the map: chunks of one cell are far slower.
        var chunkSide = 16;
        while (width % chunkSide != 0 || height % chunkSide != 0)
        {
            chunkSide /= 2;
        }

        _shape = new GridShape(width, height, chunkSide);
        _parameters = (parameters ?? Parameters) with { ActivationPeriodSubsteps = Math.Min(8, chunkSide) };
        _solver = new CpuWaterSolver(_shape, Bed(_shape, bedMetres), _parameters, Runner);

        var state = new WaterState(_shape);
        var chunks = new ChunkWater[_shape.CellCount];
        for (var i = 0; i < _shape.CellCount; i++)
        {
            var cell = _shape.CellAt(new CellIndex(i));
            var units = (int)Math.Round(depthMetres(cell.X, cell.Z) * UnitsPerMetre);
            state.SetWater(new CellIndex(i), units);
            chunks[i] = new ChunkWater((units + 3) / 4, units, units > 0 ? 1 : 0, new Elevation(0));
        }

        _solver.Load(state);
        _summary = new WaterChunkSummary(0, chunks);
        InitialTotal = Total;
    }

    public long InitialTotal { get; }

    public long Total => Water().Sum(units => (long)units);

    public static Elevation[] Bed(GridShape shape, Func<int, int, double> bedMetres) =>
        Enumerable.Range(0, shape.CellCount)
            .Select(i => shape.CellAt(new CellIndex(i)))
            .Select(cell => new Elevation((int)Math.Round(bedMetres(cell.X, cell.Z) * 10_000)))
            .ToArray();

    /// <summary>The same water, flows and remainders, cell by cell and face by face.</summary>
    public static void AssertSameState(WaterState expected, WaterState actual)
    {
        for (var i = 0; i < expected.Shape.CellCount; i++)
        {
            Assert.Equal(expected.WaterAt(new CellIndex(i)), actual.WaterAt(new CellIndex(i)));
        }

        for (var i = 0; i < expected.Shape.FaceCount; i++)
        {
            Assert.Equal(expected.FlowAt(new FaceIndex(i)), actual.FlowAt(new FaceIndex(i)));
            Assert.Equal(expected.RemainderAt(new FaceIndex(i)), actual.RemainderAt(new FaceIndex(i)));
        }
    }

    public void Run(int steps) => Run(steps, _ => new WaterStepInput());

    public void Run(int steps, Func<long, WaterStepInput> inputOfStep)
    {
        for (var i = 0; i < steps; i++)
        {
            var substeps = WaterSubstepPlanner.Plan(_summary, _parameters);
            _step++;
            _solver.BeginStep(_step, inputOfStep(_step), substeps);
            _solver.Advance(substeps);
            _summary = _solver.WaitSummary(_step);
        }
    }

    /// <summary>The summary of the last step run.</summary>
    public WaterChunkSummary LastSummary => _summary;

    public WaterState State => _solver.ExportState();

    public int[] Water()
    {
        var state = _solver.ExportState();

        return Enumerable.Range(0, _shape.CellCount).Select(i => state.WaterAt(new CellIndex(i))).ToArray();
    }

    public int WaterAt(int x, int z) => Water()[(z * _shape.WidthCells) + x];

    public int[] Remainders()
    {
        var state = _solver.ExportState();

        return Enumerable.Range(0, _shape.FaceCount).Select(i => state.RemainderAt(new FaceIndex(i))).ToArray();
    }

    public void Dispose() => _solver.Dispose();
}
