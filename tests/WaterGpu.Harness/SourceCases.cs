using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The cases of the sources of a step (hydrology 029d). Each runs the same steps on the twin and on the GPU and
/// compares the state and what was served bit for bit. The map is a chessboard of pits between high dry walls, so
/// that no water moves (and the floats of the two solvers cannot part): a pit's surface never reaches the bed of a
/// wall, and the rain on a wall stays a film.
/// </summary>
internal static class SourceCases
{
    private const int Width = 32;

    // × 4 units per elevation unit = 2·10⁹, under int.MaxValue: the GPU loads it.
    private const int WallBed = 500_000_000;

    // Below the bed of the walls, in units of water.
    private const int MostPitWater = 1_999_999_999;

    // Below lamina_minima: the rain on the walls moves nowhere.
    private const int RainUnits = 3;
    private const int OtherRegion = 1;
    private const int PitsInTheSweep = 200;
    private const int MostRequestsOnACell = 6;
    private const int StepsOfP2 = 30;

    private static readonly Substrate Silt = new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(50, 1),
        RetentionMmPerM = new Ratio(180, 1),
        PercolationMmPerDay = new Ratio(5, 1),
        LateralMmPerDay = new Ratio(10, 1),
        FieldCapacityPct = new Ratio(60, 1),
        MaxBatterAngleDeg = 25,
    };

    private static readonly GridShape Shape = new(Width, Width, 16);
    private static readonly Elevation[] PitBed = Enumerable.Range(0, Shape.CellCount)
        .Select(cell => new Elevation(IsPit(cell) ? 0 : WallBed))
        .ToArray();

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["sources-006"] = Sources006,
        ["sources-p2"] = SourcesP2,
        ["sources-p9"] = SourcesP9,
        ["sources-order"] = SourcesOrder,
        ["sources-many-arrivals"] = SourcesManyArrivals,
        ["sources-overflow"] = SourcesOverflow,
        ["sources-other-region"] = SourcesOtherRegion,
        ["int64-emulation"] = Int64Emulation,
        ["sources-beyond-the-map"] = SourcesBeyondTheMap,
        ["channels-rejected"] = ChannelsRejected,
        ["soil-rejected"] = SoilRejected,
    };

    // Obras hidráulicas 002: until 011 the GPU has no channels, and ignoring them would lose them without a word.
    private static string? ChannelsRejected()
    {
        var channel = new ChannelFace(50, 3_000, 200, 1_000, false);
        var input = new WaterStepInput { ChannelEdits = [new(new FaceIndex(0), channel)] };
        using var gpu = NewGpu();
        try
        {
            gpu.BeginStep(1, input, 1);
        }
        catch (NotSupportedException failure) when (failure.Message.Contains("channel", StringComparison.Ordinal))
        {
            return null;
        }

        return "a channel edit: the GPU took it without saying it has no channels";
    }

    // Hydrology 032b: until 039c the GPU has no soil moisture, and ignoring its work would lose water without a word.
    private static string? SoilRejected()
    {
        var terrain = new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["silt"],
            Surface = new int[Shape.CellCount],
            ReferenceSurface = new int[Shape.CellCount],
            TopLayerSubstrate = new byte[Shape.CellCount],
            BottomSubstrate = new byte[Shape.CellCount],
            BottomTop = new int[Shape.CellCount],
            Occupancy = new byte[Shape.CellCount],
        });
        var ground = new SoilGround(new SoilLayers(terrain, [Silt], 1), ClosedFaces.Derive(terrain, [], 1), 0);
        var inputs = new Dictionary<string, WaterStepInput>
        {
            ["a ground"] = new() { SoilGround = ground },
            ["a substep"] = new() { SoilSubstep = new SoilSubstepInput(1, 1) },
            ["an addition"] = new() { SoilAdditions = [new(Pit(0, 0), 1)] },
            ["a storm"] = new() { Storm = new StormStep(1, 0, 1, IsFirstStep: true) },
            ["percolation factors"] = new() { PercolationFactorsQ16 = [1] },
        };
        using var gpu = NewGpu();
        foreach (var (name, input) in inputs)
        {
            if (Rejection(() => gpu.BeginStep(1, input, 1)) != typeof(NotSupportedException))
            {
                return $"{name}: the GPU took it without saying it has no soil moisture";
            }
        }

        return null;
    }

    // Every cell of the input is checked on receipt, as in the twin, also those the GPU uses only from 029b.
    private static string? SourcesBeyondTheMap()
    {
        var beyond = new CellIndex(Shape.CellCount);
        WaterStepInput[] inputs =
        [
            new() { Withdrawals = [new(beyond, 1, 1, 1)] },
            new() { Deposits = [new(beyond, 1)] },
            new() { RiverInflows = [new(beyond, 1)] },
            new() { Transfers = [new(beyond, Pit(0, 0), 1, 1, 1)] },
            new() { Transfers = [new(Pit(0, 0), beyond, 1, 1, 1)] },
            new() { ElevationEdits = [new(beyond, new Elevation(0))] },
            new() { Outlets = [beyond] },
        ];
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        foreach (var input in inputs)
        {
            var cpuRejection = Rejection(() => cpu.BeginStep(1, input, 1));
            var gpuRejection = Rejection(() => gpu.BeginStep(1, input, 1));
            if (cpuRejection != typeof(ArgumentOutOfRangeException) || gpuRejection != cpuRejection)
            {
                return $"a cell beyond the map: the GPU throws {gpuRejection?.Name ?? "nothing"}, "
                    + $"the twin {cpuRejection?.Name ?? "nothing"}";
            }
        }

        return null;
    }

    // CA-HID029d-1 and 2, the cases of story 006: full, dry and short cells, transfers, deposits, river and rain.
    private static string? Sources006()
    {
        var start = Start((Pit(2, 0), 5_000), (Pit(10, 2), 100), (Pit(20, 20), 80_000));
        var input = new WaterStepInput
        {
            Withdrawals =
            [
                new(Pit(2, 0), 1, 1, 1_000),
                new(Pit(10, 2), 1, 1, 70),
                new(Pit(10, 2), 1, 2, 50),
                new(Pit(4, 4), 1, 1, 40),
                new(Pit(20, 20), 2, 7, 100),
            ],
            Transfers =
            [
                new(Pit(10, 2), Pit(30, 30), 1, 3, 30),
                new(Pit(20, 20), Pit(16, 0), 1, 1, 2_000),
            ],
            Deposits = [new(Pit(16, 0), 500), new(Pit(0, 16), 7)],
            RiverInflows = [new(Pit(0, 0), 1_234)],
            Rain = [new(0, RainUnits)],
        };

        return Compare(start, input);
    }

    // P2: a chain A → B → C between far chunks, withdrawals on a dry and a wet cell and a deposit on a dry corner,
    // for 30 steps.
    private static string? SourcesP2()
    {
        var (a, b, c) = (Pit(0, 0), Pit(16, 16), Pit(31, 31));
        var start = Start((a, 100_000), (Pit(20, 20), 50_000));
        var input = new WaterStepInput
        {
            Withdrawals = [new(Pit(4, 4), 1, 1, 10), new(Pit(20, 20), 1, 1, 900)],
            Transfers = [new(a, b, 1, 1, 700), new(b, c, 1, 1, 500)],
            Deposits = [new(Pit(30, 0), 25)],
        };

        return Compare(start, Enumerable.Repeat(input, StepsOfP2).ToArray());
    }

    // P9: five requests of int.MaxValue on one cell, so that what is requested goes beyond 2³².
    private static string? SourcesP9()
    {
        const int Water = 2_000_000;
        const int EachShare = Water / 5;
        var cell = Pit(2, 0);
        var input = new WaterStepInput
        {
            Withdrawals = Enumerable.Range(1, 5)
                .Select(requester => new WaterWithdrawal(cell, 1, requester, int.MaxValue))
                .ToArray(),
        };

        using var gpu = NewGpu();
        gpu.Load(Start((cell, Water)));
        gpu.BeginStep(1, input, 1);
        var served = gpu.ReadServed().Withdrawals;

        return served.Any(units => units != EachShare)
            ? $"P9 served {string.Join(", ", served)}; {EachShare} each was expected"
            : Compare(Start((cell, Water)), input);
    }

    // CA-HID029d-4: a cell that is the source of one transfer and the destination of another. It gives what it had
    // when the step started; what arrives stays.
    private static string? SourcesOrder()
    {
        var (a, b, c) = (Pit(2, 0), Pit(4, 0), Pit(6, 0));
        var start = Start((a, 1_000), (c, 600));
        var input = new WaterStepInput
        {
            Transfers = [new(a, b, 1, 1, 5_000), new(c, a, 1, 1, 600)],
            Deposits = [new(a, 9)],
            Rain = [new(0, RainUnits)],
        };

        return Compare(start, input);
    }

    // CA-HID029d-5: three transfers, a deposit and a river inflow on one cell, which also gives water.
    private static string? SourcesManyArrivals()
    {
        var target = Pit(10, 10);
        var start = Start((Pit(0, 0), 1_000), (Pit(2, 0), 1_000), (Pit(4, 0), 1_000), (target, 5));
        var input = new WaterStepInput
        {
            Withdrawals = [new(target, 1, 1, 10)],
            Transfers =
            [
                new(Pit(0, 0), target, 1, 1, 100),
                new(Pit(2, 0), target, 1, 1, 200),
                new(Pit(4, 0), target, 1, 1, 300),
                new(Pit(4, 0), Pit(30, 30), 1, 2, 50),
            ],
            Deposits = [new(target, 50)],
            RiverInflows = [new(target, 70)],
        };

        return Compare(start, input);
    }

    // CA-HID029d-6: the inputs of a cell beyond int32 are flagged, not wrapped. The twin refuses the same step
    // before it starts (hydrology 041).
    private static string? SourcesOverflow()
    {
        var cell = Pit(2, 0);
        var input = new WaterStepInput { Deposits = [new(cell, int.MaxValue)] };

        using var cpu = NewCpu();
        cpu.Load(Start((cell, 1)));
        if (Rejection(() => cpu.BeginStep(1, input, 1)) != typeof(ArgumentException))
        {
            return "the twin does not overflow on this step: the case proves nothing";
        }

        using var gpu = NewGpu();
        gpu.Load(Start((cell, 1)));
        gpu.BeginStep(1, input, 1);

        return gpu.ReadServed().Overflows == 0 ? "an int32 overflow of the inputs was not flagged" : null;
    }

    // CA-HID029d-7: the rain of another region is rejected on receipt, as in the twin.
    private static string? SourcesOtherRegion()
    {
        var input = new WaterStepInput { Rain = [new(OtherRegion, RainUnits)] };
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        var cpuRejection = Rejection(() => cpu.BeginStep(1, input, 1));
        var gpuRejection = Rejection(() => gpu.BeginStep(1, input, 1));

        return gpuRejection == typeof(NotSupportedException) && cpuRejection == gpuRejection
            ? null
            : $"the GPU throws {gpuRejection?.Name ?? "nothing"}, the twin {cpuRejection?.Name ?? "nothing"}";
    }

    // D41: the 64-bit product and division of the share, swept over the frontiers of P9 (int.MaxValue, nothing
    // requested, requests beyond 2³²) against the long of the twin.
    private static string? Int64Emulation()
    {
        uint[] frontiers = [0, 1, 2, int.MaxValue, int.MaxValue - 1, 1u << 30, (1u << 30) + 1];
        var bits = 88_172_645u;
        uint Next()
        {
            bits ^= bits << 13;
            bits ^= bits >> 17;
            bits ^= bits << 5;
            return bits;
        }

        // Half of the picks are frontiers, the other half anything up to the limit.
        int Pick(uint limit) =>
            (int)(((Next() & 1) == 0 ? frontiers[Next() % frontiers.Length] : Next()) % (limit + 1));

        var pits = Enumerable.Range(0, Shape.CellCount).Where(IsPit).Take(PitsInTheSweep).ToArray();
        var water = pits.Select(cell => (new CellIndex(cell), Pick(MostPitWater))).ToArray();
        var withdrawals = new List<WaterWithdrawal>();
        foreach (var cell in pits)
        {
            var count = 1 + (int)(Next() % MostRequestsOnACell);
            for (var requester = 0; requester < count; requester++)
            {
                withdrawals.Add(new WaterWithdrawal(new CellIndex(cell), 1, requester, Pick(int.MaxValue)));
            }
        }

        return Compare(Start(water), new WaterStepInput { Withdrawals = withdrawals });
    }

    // The same steps on both solvers; after each, what was served, the state and the balance.
    private static string? Compare(WaterState start, params WaterStepInput[] steps)
    {
        using var cpu = NewCpu();
        using var gpu = NewGpu();
        cpu.Load(start);
        gpu.Load(start);
        var total = Total(start);
        for (var step = 1; step <= steps.Length; step++)
        {
            var input = steps[step - 1];
            cpu.BeginStep(step, input, 1);
            cpu.Advance(1);
            var expected = cpu.WaitSummary(step);
            gpu.BeginStep(step, input, 1);
            gpu.Advance(1);
            var served = gpu.ReadServed();
            var exported = gpu.ExportState();
            total += Arrived(input) - served.Withdrawals.Sum(units => (long)units);

            var failure = Served(expected.ServedWithdrawals, served.Withdrawals, "withdrawal", step)
                ?? Served(expected.ServedTransfers, served.Transfers, "transfer", step)
                ?? HarnessCases.Difference(cpu.ExportState(), exported, $"step {step}")
                ?? (Total(exported) == total ? null : $"step {step}: {Total(exported)} units; {total} expected")
                ?? (served.Overflows == 0 ? null : $"step {step}: {served.Overflows} overflows flagged");
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
    }

    private static long Arrived(WaterStepInput input) =>
        input.Deposits.Concat(input.RiverInflows).Sum(deposit => (long)deposit.Units)
        + input.Rain.Sum(fall => (long)fall.UnitsPerCell * Shape.CellCount);

    private static string? Served(IReadOnlyList<int> expected, int[] actual, string what, int step)
    {
        if (expected.Count != actual.Length)
        {
            return $"step {step}: {actual.Length} {what}s served, {expected.Count} expected";
        }

        var first = Enumerable.Range(0, actual.Length).FirstOrDefault(i => expected[i] != actual[i], -1);

        return first < 0 ? null : $"step {step}: {what} {first} served {actual[first]}, expected {expected[first]}";
    }

    private static long Total(WaterState state) =>
        Enumerable.Range(0, state.Shape.CellCount).Sum(cell => (long)state.WaterAt(new CellIndex(cell)));

    private static WaterState Start(params (CellIndex Cell, int Water)[] water)
    {
        var state = new WaterState(Shape);
        foreach (var (cell, units) in water)
        {
            state.SetWater(cell, units);
        }

        return state;
    }

    private static bool IsPit(int cell) => ((cell % Width) + (cell / Width)) % 2 == 0;

    private static CellIndex Pit(int column, int row)
    {
        var cell = (row * Width) + column;

        return IsPit(cell) ? new CellIndex(cell) : throw new ArgumentException($"({column}, {row}) is a wall.");
    }

    private static GpuWaterSolver NewGpu() => new(Shape, PitBed, HarnessCases.Parameters);

    private static CpuWaterSolver NewCpu() => new(Shape, PitBed, HarnessCases.Parameters, new PartitionRunner(1));

    private static Type? Rejection(Action run)
    {
        try
        {
            run();
            return null;
        }
        catch (Exception failure)
            when (failure is NotSupportedException or ArgumentException)
        {
            return failure.GetType();
        }
    }
}
