using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// D90 (montaje 018): the optimizations of the twin change how long it takes, never a bit of its state. The hash was
/// taken from the twin before any of them, and again when story hidrologia 059 changed the θ diffusion; a river, a
/// deep pool, films and an outlet go through every branch of the face (film, carry, cap, the cube root above its limit).
/// </summary>
public class CpuWaterSolverGoldenTests
{
    private const int Metre = WaterTestValley.UnitsPerMetre;
    private const int Width = 96;
    private const int Height = 64;
    private const ulong ExpectedHash = 0x900D_95BD_96EC_260AUL;

    private static readonly WaterSolverParameters Parameters =
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = 8 };

    [Fact]
    public void ARiverAndADeepPool_KeepTheStateOfTheTwinBeforeItWasOptimized()
    {
        Assert.Equal(ExpectedHash, RunValley(new PartitionRunner(1)));
    }

    [Fact]
    public void ARiverAndADeepPool_WithFourThreads_KeepTheSameState()
    {
        using var runner = new PartitionRunner(4);

        Assert.Equal(ExpectedHash, RunValley(runner));
    }

    private static ulong RunValley(IPartitionRunner runner)
    {
        var shape = new GridShape(Width, Height, 16);
        using var solver = new CpuWaterSolver(shape, WaterTestValley.Bed(shape, Bed), Parameters, runner);
        solver.Load(Pool(shape));

        for (var step = 1; step <= 10; step++)
        {
            solver.BeginStep(step, River(shape), substeps: 30 + (step % 3));
            while (solver.Advance(7) > 0)
            {
            }
        }

        return Hash(solver.ExportState());
    }

    // A channel down the middle that falls towards the east, rough banks and a hollow away from it.
    private static double Bed(int x, int z)
    {
        var channel = z is >= 28 and < 36 ? 0 : 1.5 + (((x * 7) + (z * 5)) % 4 * 0.05);

        return 20 + ((Width - x) * 0.01) + channel;
    }

    // A cell ten metres deep, past the limit of the cube root, and a film that never moves.
    private static WaterState Pool(GridShape shape)
    {
        var state = new WaterState(shape);
        state.SetWater(shape.IndexOf(new GridCell(70, 10)), 10 * Metre);
        state.SetWater(shape.IndexOf(new GridCell(71, 10)), 3 * Metre);
        state.SetWater(shape.IndexOf(new GridCell(10, 50)), 1);

        return state;
    }

    private static WaterStepInput River(GridShape shape)
    {
        var inflows = new List<WaterDeposit>();
        var outlets = new List<CellIndex>();
        for (var z = 28; z < 36; z++)
        {
            inflows.Add(new WaterDeposit(shape.IndexOf(new GridCell(0, z)), 2 * Metre));
        }

        for (var z = 28; z < 36; z++)
        {
            outlets.Add(shape.IndexOf(new GridCell(Width - 1, z)));
        }

        // Inflows and outlets are each in cell order, as the input asks.
        return new WaterStepInput { RiverInflows = inflows, Outlets = outlets };
    }

    // FNV-1a over the water, the bits of every flow and every remainder.
    private static ulong Hash(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        var hash = 14695981039346656037UL;
        foreach (var value in water)
        {
            hash = Mix(hash, (uint)value);
        }

        foreach (var value in flows)
        {
            hash = Mix(hash, value);
        }

        foreach (var value in remainders)
        {
            hash = Mix(hash, (uint)value);
        }

        return hash;
    }

    private static ulong Mix(ulong hash, uint value) => (hash ^ value) * 1099511628211UL;
}
