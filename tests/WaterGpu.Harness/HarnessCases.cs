using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>The cases of the harness; each returns null if it passes, or why it fails.</summary>
internal static class HarnessCases
{
    private const int BedUnits = 1_000;
    private const int ExportSamples = 3;

    private static readonly GridShape Shape = new(32, 32, 16);
    private static readonly GridShape OtherShape = new(16, 16, 16);

    // Not read by this half of the solver; they only have to be valid.
    internal static readonly WaterSolverParameters Parameters = new()
    {
        StepSeconds = 60,
        CflAlpha = new Ratio(85, 100),
        CflSurfaceFactor = new Ratio(7, 10),
        CflChannelFactor = new Ratio(8, 10),
        MinSubsteps = 1,
        ActivationPeriodSubsteps = 4,
        DiffusionTheta = new Ratio(9, 10),
        ManningRoughness = new Ratio(3, 100),
        MinFlowDepthMetres = new Ratio(1, 1000),
        MinChannelFaceLengthMetres = new Ratio(1, 1),
    };

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["load-export"] = LoadExport,
        ["export-cpu-load-gpu"] = ExportCpuLoadGpu,
        ["export-gpu-load-cpu"] = ExportGpuLoadCpu,
        ["bed-overflow"] = BedOverflow,
        ["no-compute"] = NoCompute,
    };

    // CA-HID029-1 and 3: what goes up comes down bit for bit, the awkward floats included.
    private static string? LoadExport()
    {
        using var gpu = NewGpu(Shape);
        var state = SampleState(Shape);
        gpu.Load(state);

        return Difference(state, gpu.ExportState(), "load then export on the GPU");
    }

    // CA-HID029-2: saved by the twin, loaded on the GPU.
    private static string? ExportCpuLoadGpu()
    {
        using var cpu = NewCpu(Shape);
        using var gpu = NewGpu(Shape);
        cpu.Load(SampleState(Shape));
        var exported = cpu.ExportState();
        gpu.Load(exported);

        return Difference(exported, gpu.ExportState(), "exported by the twin, loaded on the GPU");
    }

    // CA-HID029-2: saved by the GPU, loaded on the twin.
    private static string? ExportGpuLoadCpu()
    {
        using var gpu = NewGpu(Shape);
        using var cpu = NewCpu(Shape);
        gpu.Load(SampleState(Shape));
        var exported = gpu.ExportState();
        cpu.Load(exported);

        return Difference(exported, cpu.ExportState(), "exported by the GPU, loaded on the twin");
    }

    // CA-HID029-4: bed × 4 + water has to fit 32 bits, the edge included; a rejected load changes nothing.
    private static string? BedOverflow()
    {
        using var gpu = NewGpu(Shape);
        var surfaceRoom = int.MaxValue - (BedUnits * (int)WaterKernelCoefficients.UnitsPerElevationUnit);
        var fits = SampleState(Shape);
        fits.SetWater(new CellIndex(5), surfaceRoom);
        gpu.Load(fits);

        var overflows = SampleState(Shape);
        overflows.SetWater(new CellIndex(7), surfaceRoom + 1);
        var gpuRejection = Rejection(() => gpu.Load(overflows));
        using var cpu = NewCpu(Shape);
        var cpuRejection = Rejection(() => cpu.Load(new WaterState(OtherShape)));

        return gpuRejection is null ? "a surface beyond 32 bits was loaded"
            : gpuRejection != cpuRejection ? $"the GPU throws {gpuRejection.Name}, the twin {cpuRejection?.Name}"
            : Difference(fits, gpu.ExportState(), "after a rejected load");
    }

    // CA-HID029-5: run with '--rendering-method gl_compatibility', a renderer without compute.
    private static string? NoCompute()
    {
        if (RenderingServer.GetRenderingDevice() is not null)
        {
            return "this renderer has compute: run the case with --rendering-method gl_compatibility";
        }

        try
        {
            using var gpu = NewGpu(Shape);
            return "the solver started without compute";
        }
        catch (NotSupportedException failure)
        {
            GD.Print($"diagnostic: {failure.Message}");
            return failure.Message.Contains("compute", StringComparison.Ordinal)
                ? null
                : "the diagnostic does not say that compute is missing";
        }
    }

    private static GpuWaterSolver NewGpu(GridShape shape) => new(shape, FlatBed(shape), Parameters);

    private static CpuWaterSolver NewCpu(GridShape shape) =>
        new(shape, FlatBed(shape), Parameters, new PartitionRunner(1));

    private static Elevation[] FlatBed(GridShape shape) =>
        Enumerable.Repeat(new Elevation(BedUnits), shape.CellCount).ToArray();

    private static Type? Rejection(Action load)
    {
        try
        {
            load();
            return null;
        }
        catch (ArgumentException failure)
        {
            return failure.GetType();
        }
    }

    // Values of every kind: signed zero, subnormals, the largest finite floats and remainders of both signs.
    private static WaterState SampleState(GridShape shape)
    {
        var water = new int[shape.CellCount];
        var flowBits = new uint[shape.FaceCount];
        var remainders = new int[shape.FaceCount];
        uint[] awkward = [0x8000_0000, 0x0000_0001, 0x807F_FFFF, 0x7F7F_FFFF, 0xFF7F_FFFF, 0x3F80_0000];
        var bits = 2_463_534_242u;
        for (var face = 0; face < flowBits.Length; face++)
        {
            // xorshift: any sequence of bits will do, as long as it is finite.
            bits ^= bits << 13;
            bits ^= bits >> 17;
            bits ^= bits << 5;
            flowBits[face] = face < awkward.Length ? awkward[face] : bits & 0xBFFF_FFFF;
            remainders[face] = (int)bits >> 1;
        }

        for (var cell = 0; cell < water.Length; cell++)
        {
            water[cell] = (int)((cell * 7_919L) % 100_000);
        }

        var state = new WaterState(shape);
        state.LoadFrom(water, flowBits, remainders);

        return state;
    }

    internal static string? Difference(WaterState expected, WaterState actual, string what)
    {
        var (water, flows, remainders) = Bits(expected);
        var (actualWater, actualFlows, actualRemainders) = Bits(actual);

        return FirstDifference(water, actualWater, "water", what)
            ?? FirstDifference(flows, actualFlows, "flow bits", what)
            ?? FirstDifference(remainders, actualRemainders, "remainder", what);
    }

    private static (int[] Water, uint[] Flows, int[] Remainders) Bits(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return (water, flows, remainders);
    }

    private static string? FirstDifference<T>(T[] expected, T[] actual, string field, string what)
        where T : IEquatable<T>
    {
        for (var i = 0; i < expected.Length; i++)
        {
            if (!expected[i].Equals(actual[i]))
            {
                return $"{what}: {field} {i} is {actual[i]}, expected {expected[i]} "
                    + $"(first {ExportSamples} expected: {string.Join(", ", expected.Take(ExportSamples))})";
            }
        }

        return null;
    }
}
