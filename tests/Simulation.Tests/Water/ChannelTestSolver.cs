using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A hand-made map with channels run by the CPU twin with a number of substeps fixed by the test: the planner does
/// not see channels until obras hidráulicas 010. Levels in metres, water in units of 0.1 L.
/// </summary>
internal sealed class ChannelTestSolver : IDisposable
{
    public const int UnitsPerMetre = WaterTestValley.UnitsPerMetre;

    // 0.1 mm, the unit of elevation.
    public const int ElevationPerMetre = 10_000;

    private readonly CpuWaterSolver _solver;
    private readonly int[] _bedElevation;
    private readonly IPartitionRunner _runner;
    private long _step;

    public ChannelTestSolver(
        GridShape shape,
        Func<int, int, double> bedMetres,
        Func<int, int, double>? depthMetres = null,
        WaterSolverParameters? parameters = null,
        IPartitionRunner? runner = null,
        bool computeEveryChunk = false)
    {
        Shape = shape;
        _runner = runner ?? WaterTestValley.Runner;
        var bed = WaterTestValley.Bed(shape, bedMetres);
        _bedElevation = [.. bed.Select(elevation => elevation.Units)];
        Parameters = (parameters ?? WaterTestValley.Parameters) with
        {
            ActivationPeriodSubsteps = Math.Min(8, shape.ChunkSideCells),
        };
        _solver = new CpuWaterSolver(shape, bed, Parameters, _runner) { ComputeEveryChunk = computeEveryChunk };

        var state = new WaterState(shape);
        for (var i = 0; depthMetres is not null && i < shape.CellCount; i++)
        {
            var cell = shape.CellAt(new CellIndex(i));
            state.SetWater(new CellIndex(i), (int)Math.Round(depthMetres(cell.X, cell.Z) * UnitsPerMetre));
        }

        _solver.Load(state);
        InitialTotal = Total;
    }

    public GridShape Shape { get; }

    public WaterSolverParameters Parameters { get; }

    public long InitialTotal { get; }

    public CpuWaterSolver Solver => _solver;

    public WaterState State => _solver.ExportState();

    public long Total
    {
        get
        {
            var state = State;

            return Enumerable.Range(0, Shape.CellCount).Sum(i => (long)state.WaterAt(new CellIndex(i)));
        }
    }

    public int WaterAt(int x, int z) => State.WaterAt(Shape.IndexOf(new GridCell(x, z)));

    public FaceIndex East(int x, int z) => new(Shape.IndexOf(new GridCell(x, z)).Value * 2);

    public FaceIndex South(int x, int z) => new((Shape.IndexOf(new GridCell(x, z)).Value * 2) + 1);

    /// <summary>The elevation of a face, the lower of its two cells, in units of elevation.</summary>
    public int FaceGround(FaceIndex face)
    {
        var cell = face.Value / 2;
        var other = cell + (face.Value % 2 == 0 ? 1 : Shape.WidthCells);

        return Math.Min(_bedElevation[cell], _bedElevation[other]);
    }

    /// <summary>The channel of a face with its bed at an absolute height.</summary>
    public ChannelEdit Channel(FaceIndex face, double bedMetres, int widthCm = 50, int lengthCm = 200) =>
        new(face, new ChannelFace(
            (ushort)widthCm,
            FaceGround(face) - (int)Math.Round(bedMetres * ElevationPerMetre),
            (ushort)lengthCm,
            1_000,
            false));

    /// <summary>Water above the floor of the ditch of a cell, in metres; negative when the cell has no ditch.</summary>
    public double DitchDepth(int x, int z)
    {
        var cell = Shape.IndexOf(new GridCell(x, z));
        if (!_solver.Ditches.TryGet(cell, out var ditch))
        {
            return -1;
        }

        var bed = _bedElevation[cell.Value] * WaterKernelCoefficients.UnitsPerElevationUnit;
        var surface = DitchLevel.Surface(bed, State.WaterAt(cell), ditch);

        return (surface - ditch.Floor) / (double)UnitsPerMetre;
    }

    public WaterChunkSummary Step(int substeps, WaterStepInput? input = null, int chunks = 0)
    {
        _step++;
        _solver.BeginStep(_step, input ?? new WaterStepInput(), substeps);
        while (_solver.Advance(chunks == 0 ? substeps : chunks) > 0)
        {
        }

        // Taken so that they do not pile up in the solver.
        return _solver.WaitSummary(_step);
    }

    public void Run(int steps, int substeps, int chunks = 0)
    {
        for (var i = 0; i < steps; i++)
        {
            Step(substeps, chunks: chunks);
        }
    }

    public static WaterStepInput Edits(IEnumerable<ChannelEdit> edits) =>
        new() { ChannelEdits = [.. edits.OrderBy(edit => edit.Face.Value)] };

    /// <summary>The same water, flows and remainders, also those of the faces with channel.</summary>
    public static void AssertSameState(WaterState expected, WaterState actual)
    {
        WaterTestValley.AssertSameState(expected, actual);
        Assert.Equal(expected.ChannelCount, actual.ChannelCount);
        for (var i = 0; i < expected.ChannelCount; i++)
        {
            var face = expected.ChannelFaceAt(i);
            Assert.Equal(face, actual.ChannelFaceAt(i));
            Assert.Equal(expected.ChannelFlowAt(face), actual.ChannelFlowAt(face));
            Assert.Equal(expected.ChannelRemainderAt(face), actual.ChannelRemainderAt(face));
        }
    }

    public void Dispose()
    {
        _solver.Dispose();
        (_runner as IDisposable)?.Dispose();
    }
}
