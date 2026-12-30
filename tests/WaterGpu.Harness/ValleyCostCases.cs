using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// What the water costs on the GPU on the valley of a new game, with and without a ditch of 1 m full (obras
/// hidráulicas 012a). A datum: it fails only if the case does not measure what it says.
/// </summary>
internal static class ValleyCostCases
{
    private const string Seed = "1";

    // Frames of a world step at 1x and 60 frames a second: 600 real seconds for the 1,440 steps of a day.
    private const double FramesPerStep = 25;

    private const int DitchFaces = 100;
    private const int DitchFaceCm = 177;
    private const int DitchWidthCm = 50;
    private const int DitchDepthTenths = 10_000;
    private const int WarmUp = 3;
    private const int Measured = 10;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["channel-valley-cost"] = Cost,
    };

    private static string? Cost()
    {
        var valley = NewValley();
        Measure(valley, []);
        var (channels, full) = Ditch(valley);
        var deepest = Measure(valley with { Start = full }, channels);

        return deepest >= DitchDepthTenths * 9 / 10
            ? null
            : $"the ditch was never near full: {deepest} tenths of mm over its floor at most";
    }

    // Returns the deepest water over the floor of a ditch seen in any step.
    private static int Measure(CoreValley valley, ChannelEdit[] channels)
    {
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var bed = valley.Bed
            .Select(elevation => (long)elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit)
            .ToArray();
        var summary = new WaterChunkSummary(0, WaterChunkSummarizer.Summarize(valley.Start, bed));
        var shortest = channels.Length == 0 ? 0 : DitchFaceCm;
        var substeps = WaterSubstepPlanner.Plan(summary, valley.Parameters);
        var times = new List<double>();
        var (deepest, deepestInDitch) = (0, 0);
        for (var step = 1; step <= WarmUp + Measured; step++)
        {
            gpu.BeginStep(
                step, step == 1 ? new WaterStepInput { ChannelEdits = channels } : new WaterStepInput(), substeps);
            gpu.ReadOutflow();
            var watch = Stopwatch.StartNew();
            gpu.Advance(substeps);
            gpu.ReadOutflow();
            if (step > WarmUp)
            {
                times.Add(watch.Elapsed.TotalMilliseconds);
            }

            var after = gpu.WaitSummary(step);
            var chunks = Enumerable.Range(0, after.ChunkCount).Select(i => after.At(new TerrainChunk(i))).ToArray();
            deepest = Math.Max(deepest, chunks.Max(chunk => chunk.MaxDepthTenthsOfMillimetre));
            deepestInDitch = Math.Max(deepestInDitch, chunks.Max(chunk => chunk.MaxChannelDepthTenthsOfMillimetre));
            var planned = WaterSubstepPlanner.Plan(after, valley.Parameters, shortest);
            substeps = step <= WarmUp ? planned : substeps;
        }

        times.Sort();
        var median = times[times.Count / 2];
        var wet = CoreValley.Water(gpu.ExportState()).Count(units => units > 0);
        GD.Print($"channel-valley-cost: {channels.Length} faces with channel, {wet} wet cells of "
            + $"{valley.Shape.CellCount}, N = {substeps}, {median:F1} ms per step, {median / substeps:F3} ms per "
            + $"substep, {median / FramesPerStep:F2} ms per frame at 1x (least {times[0] / FramesPerStep:F2}); deepest cell "
            + $"{deepest} tenths of mm, deepest ditch {deepestInDitch}");

        return channels.Length == 0 ? int.MaxValue : deepestInDitch;
    }

    // Faces to the east along a row of dry ground in the middle of the map, with its cells full to the brim.
    private static (ChannelEdit[] Channels, WaterState Full) Ditch(CoreValley valley)
    {
        var shape = valley.Shape;
        var full = new WaterState(shape);
        var water = CoreValley.Water(valley.Start);
        var row = Enumerable.Range(shape.HeightCells / 2, shape.HeightCells / 2)
            .First(z => Enumerable.Range(0, DitchFaces + 1).All(i => water[(z * shape.WidthCells) + i] == 0));
        var channels = Enumerable.Range(0, DitchFaces)
            .Select(i => new ChannelEdit(
                new FaceIndex(valley.Cell(i, row).Value * 2),
                new ChannelFace(DitchWidthCm, DitchDepthTenths, DitchFaceCm, 1_000, false)))
            .ToArray();
        for (var cell = 0; cell < shape.CellCount; cell++)
        {
            full.SetWater(new CellIndex(cell), water[cell]);
        }

        // 1 m of water over 0.5 × 1.77 m of a cell of 4 m²: 0.22 m over the whole cell.
        var units = DitchFaceCm * DitchWidthCm * CoreValley.UnitsPerMetre / 40_000;
        for (var i = 0; i <= DitchFaces; i++)
        {
            full.SetWater(valley.Cell(i, row), units);
        }

        return (channels, full);
    }

    private static CoreValley NewValley()
    {
        var data = ProjectSettings.GlobalizePath("res://") + "../../data";
        var content = BaseGameContent.Load(data);
        CapturingSolver? captured = null;
        var request = BaseGameContent.NewGame(content, Seed) with
        {
            WaterSolver = (shape, bed, parameters) =>
                captured = new CapturingSolver(SessionPortsSolver(shape, bed, parameters), shape, bed, parameters),
        };
        var session = SessionCreation.Create(request).Session
            ?? throw new InvalidOperationException("The new game was not created.");
        GC.KeepAlive(session);

        return new CoreValley(
            captured!.Shape, [.. captured.Bed], captured.Loaded!, captured.Parameters);
    }

    private static IWaterSolver SessionPortsSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        new SessionPorts().WaterSolver(shape, bed, parameters);

    private sealed class CapturingSolver(
        IWaterSolver solver, GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters)
        : IWaterSolver
    {
        public GridShape Shape => shape;

        public Elevation[] Bed { get; } = [.. bed];

        public WaterSolverParameters Parameters => parameters;

        public WaterState? Loaded { get; private set; }

        public void Load(WaterState state)
        {
            Loaded = state;
            solver.Load(state);
        }

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
            solver.BeginStep(worldStep, input, substeps);

        public int Advance(int maxSubsteps) => solver.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            solver.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => solver.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => solver.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet) => solver.TryTakeSheet(out sheet);

        public WaterSheet WaitSheet(long worldStep) => solver.WaitSheet(worldStep);

        public WaterState ExportState() => solver.ExportState();

        public void Dispose() => solver.Dispose();
    }
}
