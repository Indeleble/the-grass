using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The cases of the core of a GPU step against the twin (hydrology 029b). The dynamics may differ within the
/// thresholds of ADR-0001 (intersection over union of the cells above a film); the integer sums may not: the
/// balance of every GPU step is checked to the unit.
/// </summary>
internal static class CoreCases
{
    // The thresholds of ADR-0001 per case (CA-HID029b-1).
    private const double HydrographIoU = 0.997;
    private const double ObstacleIoU = 0.99;

    private const int StepsOfTheDam = 24;
    private const int StepsOfTheRain = 60;
    private const int StepsOfTheRiver = 80;
    private const int ObstacleRaised = 30;
    private const int ObstacleRemoved = 50;
    // 1 cm a step.
    private const int RainUnits = 400;
    private const int RainingSteps = 20;
    private const int RiverPeakUnits = 40_000;
    private const int RiverPeakStep = 20;
    private const int StepsOfTheBalance = 100_000;
    private const int StepsBetweenChecks = 1_000;
    private const int RemainderScale = WaterKernelCoefficients.RemainderScale;
    private const double BankMetres = 0.5;
    private const int BankFilmUnits = 10;
    // The winding river: the wall holds the burst that falls on its first cell, and the last steps are compared.
    private const int WindingCells = 50;
    private const int WindingOrigin = 3;
    private const int WalledCells = 12;
    private const double WallMetres = 20;
    private const double FallPerCellMetres = 0.0013;
    private const int WindingInflowUnits = 54_000;
    private const int StepsOfTheWinding = 120;
    private const int StepsOfTheBasin = 200;
    private const double LowLipMetres = 0.5;
    private const int StepsOfThePool = 120;
    private const double PoolMetres = 8;
    // The amplitude spike S-7f allows a deep pool: 5 mm.
    private const int CalmUnits = CoreValley.UnitsPerMetre / 200;
    private const int WindingSettled = 100;
    // With the frontiers, within the 2048 faces of the map of the probe.
    private const int CarrySweep = 2_000;

    // The river comes in on the three west cells of the bottom of the channel, and on more as the map is wider.
    private const int InletRows = 3;

    // On the map of 32 cells a side one cell is more than the 0.3 % that ADR-0001 allows: there the solvers are
    // compared cell by cell, and their extent on a map wide enough for it to mean something.
    private const int WideSide = 256;
    // The valley is symmetric, so cells cross the 5 cm two at a time: two of them stay within 0.3 % from 667 on.
    private const int WidestAtLeast = 667;
    private const int TwinPartitions = 8;

    // Cell by cell: 0.25 mm where the substeps are enough for the water that comes. The first rain on dry ground is
    // planned with 23 substeps for a sheet that ends 20 cm deep: the water sloshes on both solvers and a rounding of
    // one unit grows.
    private const int CloseUnits = CoreValley.UnitsPerMetre / 4_000;
    // So it is run with the substeps it needs, twice the planned ones, and it meets CloseUnits too.
    private const int FirstRainStep = 2;
    private const int LastStepBeforeFilms = 23;
    // The last films, as measured: 74 units on twin-006, where the twin against itself gives up to 90, and 36 on
    // twin-013.
    private const int RainFilmUnits = 100;
    private const int RiverFilmUnits = 50;
    // Cell by cell on the wide river while its extent is judged at 0.997: 11 units measured at steps 22 and 23.
    private const int WideRiverUnits = CoreValley.UnitsPerMetre / 2_000;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["twin-004"] = Twin004,
        ["twin-006"] = Twin006,
        ["twin-013"] = Twin013,
        ["outflow-013"] = Outflow013,
        ["balance-p1"] = BalanceP1,
        ["carry-frontiers"] = CarryFrontiers,
        ["coefficients-change"] = CoefficientsChange,
        ["bank-not-climbed"] = BankNotClimbed,
        ["twin-winding"] = TwinWinding,
        ["full-basin"] = FullBasin,
        ["deep-pool-calm"] = DeepPoolCalm,
    };

    // What a step has to meet: the extent above 5 cm, the units of every cell, or neither (written down only); and how
    // many times the planned substeps it is run with.
    private readonly record struct Limits(double? IoU = null, int? CellUnits = null, int SubstepFactor = 1);

    private static WaterStepInput Calm(long step) => new();

    // CA-HID029b-1 with the maps of story 004: a dam that breaks down a step, and an uneven sheet on flat ground.
    private static string? Twin004() =>
        AgainstTheTwin(CoreValley.DamBreak(), StepsOfTheDam, Calm, _ => new Limits(HydrographIoU), "dam break")
        ?? AgainstTheTwin(
            CoreValley.Of((_, _) => 1, (x, z) => (x + z) % 3 == 0 ? 0.05 : 0.01), StepsOfTheDam, Calm,
            _ => new Limits(HydrographIoU), "uneven sheet");

    // CA-HID029b-1 with the sources of story 006 on the channel of the river, without the river: rain that gathers
    // deeper than 5 cm, withdrawals, a transfer and a deposit.
    private static string? Twin006() =>
        RainAndSources(
            River(), step => new Limits(
                CellUnits: step <= LastStepBeforeFilms ? CloseUnits : RainFilmUnits,
                SubstepFactor: step == FirstRainStep ? 2 : 1),
            "rain and sources")
        ?? RainAndSources(River(WideSide), _ => new Limits(HydrographIoU), "rain and sources, wide", WidestAtLeast);

    private static string? RainAndSources(
        CoreValley valley, Func<long, Limits> limitsOf, string label, int widestAtLeast = 0)
    {
        var outlets = CoreValley.EastColumn(valley.Shape);
        WaterStepInput InputOf(long step) => new()
        {
            Withdrawals = [new(valley.Cell(20, 5), 1, 2, 3_000), new(valley.Cell(10, 10), 1, 1, 500)],
            Transfers = [new(valley.Cell(12, 12), valley.Cell(4, 28), 1, 1, 800)],
            Deposits = [new(valley.Cell(2, 2), 1_500)],
            Rain = step <= RainingSteps ? [new(0, RainUnits)] : [],
            Outlets = outlets,
        };

        return AgainstTheTwin(valley, StepsOfTheRain, InputOf, limitsOf, label, widestAtLeast);
    }

    // CA-HID029b-1 with the river of story 013: a hydrograph down a channel, out through the east column, with a
    // wall across the channel for a while. The transient after the wall goes is written down, with no threshold.
    private static string? Twin013() =>
        Hydrograph(
            River(), step => new Limits(CellUnits: step <= ObstacleRemoved ? CloseUnits : RiverFilmUnits), "river")
        ?? Hydrograph(
            River(WideSide),
            step => step < ObstacleRaised
                ? new Limits(HydrographIoU, WideRiverUnits)
                : new Limits(step < ObstacleRemoved ? ObstacleIoU : null),
            "river, wide", WidestAtLeast);

    private static string? Hydrograph(
        CoreValley valley, Func<long, Limits> limitsOf, string label, int widestAtLeast = 0) =>
        AgainstTheTwin(
            valley, StepsOfTheRiver, step => RiverStep(valley, step, withObstacle: true), limitsOf, label, widestAtLeast);

    // CA-HID029b-7: on every GPU step of the river, the balance holds to the unit with the outflow taken off.
    private static string? Outflow013()
    {
        var valley = River();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var total = CoreValley.Total(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        var outflow = 0L;
        for (var step = 1; step <= StepsOfTheRiver; step++)
        {
            var input = RiverStep(valley, step, withObstacle: false);
            gpu.BeginStep(step, input, substeps);
            gpu.Advance(substeps);
            var left = gpu.ReadOutflow();
            outflow += left;
            var exported = gpu.ExportState();
            total += valley.Arrived(input) - left;
            if (CoreValley.Total(exported) != total)
            {
                return $"step {step}: {CoreValley.Total(exported)} units; {total} expected with {left} out";
            }

            substeps = valley.SubstepsAfter(exported);
        }

        GD.Print($"outflow-013: {outflow} units left through the outlets");

        return outflow > 0 ? null : "no water left the map: the case proves nothing";
    }

    // CA-HID029b-4 (and CA-HID043-3 on the GPU): after 10⁵ steps of P1 the water is exact and every remainder is
    // below one unit.
    private static string? BalanceP1()
    {
        var valley = CoreValley.DamBreak(CoreValley.TwinParameters with { StepSeconds = 2 }, side: 16);
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var initial = CoreValley.Total(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        for (var step = 1; step <= StepsOfTheBalance; step++)
        {
            gpu.BeginStep(step, new WaterStepInput(), substeps);
            gpu.Advance(substeps);
            if (step % StepsBetweenChecks != 0)
            {
                continue;
            }

            var state = gpu.ExportState();
            if (CoreValley.Total(state) != initial)
            {
                return $"step {step}: {CoreValley.Total(state)} units; {initial} expected";
            }

            if (CoreValley.Remainders(state).Any(left => Math.Abs(left) >= RemainderScale))
            {
                return $"step {step}: a remainder of one unit or more";
            }
        }

        GD.Print($"balance-p1: {StepsOfTheBalance} steps of {substeps} substeps, {initial} units kept");

        return CoreValley.Remainders(gpu.ExportState()).Any(left => left != 0)
            ? null
            : "no remainder was left: the case proves nothing";
    }

    // CA-HID029b-5: the carry of the GPU gives the same (units, remainder) as FaceCarry.Apply of the twin, on the
    // frontiers of CA-HID043-2 (the movements are those of FaceCarryTests that a float holds) and on a sweep.
    private static string? CarryFrontiers()
    {
        var apply = typeof(WaterState).Assembly.GetType("TheGrass.Simulation.Water.FaceCarry")
            ?.GetMethod("Apply", BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException("The twin has no FaceCarry.Apply.");
        var cases = CarryCases().ToArray();
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        var (units, remainders) = gpu.ProbeCarry(
            cases.Select(c => c.Movement).ToArray(), cases.Select(c => c.Remainder).ToArray(),
            cases.Select(c => c.Cap).ToArray());
        for (var i = 0; i < cases.Length; i++)
        {
            var (movement, remainder, cap) = cases[i];
            var expected = ((int, int))apply.Invoke(null, [(double)movement, remainder, cap])!;
            if (expected != (units[i], remainders[i]))
            {
                return $"carry of {movement} with {remainder} under {cap}: the GPU gives ({units[i]}, "
                    + $"{remainders[i]}), the twin {expected}";
            }
        }

        return null;
    }

    private static IEnumerable<(float Movement, int Remainder, int Cap)> CarryCases()
    {
        const int Quarter = RemainderScale / 4;
        const int Half = RemainderScale / 2;
        const int NoCap = int.MaxValue;
        (float, int, int)[] frontiers =
        [
            (2.5f, 0, NoCap), (0.25f, 0, NoCap), (-2.25f, 0, NoCap), (-0.5f, 0, NoCap),
            (1.5f, 3 * Quarter, NoCap), (-1.5f, -3 * Quarter, NoCap), (0.5f, Half, NoCap),
            (1.75f, RemainderScale - 1, NoCap), (1.25f, -Half, NoCap), (-1.25f, Half, NoCap),
            (0.75f, -Quarter, NoCap), (3f, 5, NoCap), (-3f, -5, NoCap), (0f, Quarter, NoCap),
            (10.5f, 0, 4), (-10.5f, 0, 4), (4.5f, 3 * Quarter, 4), (3.5f, 3 * Quarter, 4),
            (0.99999994f, RemainderScale - 1, NoCap), (-0.99999994f, -(RemainderScale - 1), NoCap),
            (7.9999995f, RemainderScale - 1, NoCap), (-0f, 0, NoCap), (0f, 0, 0),
        ];
        foreach (var frontier in frontiers)
        {
            yield return frontier;
        }

        var bits = 2_463_534_242u;
        uint Next()
        {
            bits ^= bits << 13;
            bits ^= bits >> 17;
            bits ^= bits << 5;
            return bits;
        }

        for (var i = 0; i < CarrySweep; i++)
        {
            var movement = ((int)Next() % 100_000) / 97f;
            var remainder = (int)(Next() % ((2u * RemainderScale) - 1)) - (RemainderScale - 1);
            var cap = (int)(Next() % 2_000);
            yield return (movement, remainder, cap);
        }
    }

    // CA-HID029b-11: with another lamina_minima and another roughness, the GPU still follows the twin.
    private static string? CoefficientsChange()
    {
        var parameters = CoreValley.TwinParameters with
        {
            MinFlowDepthMetres = new Ratio(2, 10_000),
            ManningRoughness = new Ratio(5, 100),
        };

        return AgainstTheTwin(
                CoreValley.DamBreak(parameters), StepsOfTheDam, Calm, _ => new Limits(HydrographIoU), "coefficients")
            ?? ActivationCases.FilmsStayStill(parameters);
    }

    // CA-H059-5, the case of WindingChannelTests on the GPU: the push of a channel 0.4 m deep does not lift its water
    // onto a wet bank higher than its surface.
    private static string? BankNotClimbed()
    {
        const float push = 0.18f;
        var valley = CoreValley.Of(
            (x, z) => z == 0 && x < 2 ? 0 : BankMetres, (x, z) => z == 0 && x < 2 ? 0.4 : 0,
            CoreValley.TwinParameters with { StepSeconds = 1 }, CoreValley.ChunkSide);
        var bank = valley.Cell(2, 0);
        valley.Start.SetWater(bank, BankFilmUnits);
        valley.Start.SetFlow(new FaceIndex(0), push);
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        gpu.BeginStep(1, new WaterStepInput(), 2);
        gpu.Advance(2);
        var water = gpu.ExportState().WaterAt(bank);

        return water <= BankFilmUnits ? null : $"{water} units on the bank, that had {BankFilmUnits}";
    }

    // CA-H059-5: a river that turns at every cell, once settled, is the same on both solvers.
    private static string? TwinWinding()
    {
        static (int X, int Z) At(int along) => (WindingOrigin + ((along + 1) / 2), WindingOrigin + (along / 2));
        var channel = Enumerable.Range(0, WindingCells).Select(At).ToHashSet();
        var valley = CoreValley.Of(
            (x, z) =>
            {
                var along = Math.Clamp(x + z - (2 * WindingOrigin), 0, WindingCells - 1);
                var bank = along < WalledCells ? WallMetres : BankMetres;
                return 1 - (along * FallPerCellMetres) + (channel.Contains((x, z)) ? 0 : bank);
            },
            (_, _) => 0);
        var (first, last) = (At(0), At(WindingCells - 1));
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(valley.Cell(first.X, first.Z), WindingInflowUnits)],
            Outlets = [valley.Cell(last.X, last.Z)],
        };

        return AgainstTheTwin(
            valley, StepsOfTheWinding, _ => input,
            step => new Limits(step < WindingSettled ? null : HydrographIoU), "winding river");
    }

    // CA-H059-4, FullBasin_… of the twin on the GPU: a pool of three cells spills down to its low lip, not below it.
    private static string? FullBasin()
    {
        static bool InBasin(int x, int z) => z == 0 && x is > 4 and < 8;
        var valley = CoreValley.Of(
            (x, z) => z > 0 ? WallMetres : x == 4 ? LowLipMetres : x == 8 ? 2 * LowLipMetres : InBasin(x, z) ? 0 : -2,
            (x, z) => InBasin(x, z) ? 0.8 : 0);
        using var gpu = valley.NewGpu();
        var water = CoreValley.Water(RunCalm(valley, gpu, StepsOfTheBasin));
        var kept = water[5] + water[6] + water[7];
        const int Capacity = (int)(3 * LowLipMetres * CoreValley.UnitsPerMetre);

        return kept is >= Capacity and <= Capacity + (3 * CoreValley.UnitsPerMetre / 100)
            ? null
            : $"the basin keeps {kept} units; it holds {Capacity}";
    }

    // CA-H059-4: a pool 8 m deep that starts uneven comes to rest on the GPU too (the pools of spike S-7f).
    private static string? DeepPoolCalm()
    {
        var valley = CoreValley.Of((_, _) => 0, (x, z) => PoolMetres + (((x * 5) + (z * 3)) % 7 * 0.01));
        using var gpu = valley.NewGpu();
        var water = CoreValley.Water(RunCalm(valley, gpu, StepsOfThePool));
        var amplitude = water.Max() - water.Min();
        GD.Print($"deep-pool-calm: {amplitude} units between its highest and its lowest cell");

        return amplitude <= CalmUnits ? null : $"{amplitude} units of amplitude, more than {CalmUnits}";
    }

    private static WaterState RunCalm(CoreValley valley, GpuWaterSolver gpu, int steps)
    {
        gpu.Load(valley.Start);
        var state = valley.Start;
        for (var step = 1; step <= steps; step++)
        {
            var substeps = valley.SubstepsAfter(state);
            gpu.BeginStep(step, new WaterStepInput(), substeps);
            gpu.Advance(substeps);
            state = gpu.ExportState();
        }

        return state;
    }

    private static int LargestCellGap(WaterState twin, WaterState gpu) =>
        CoreValley.Water(twin).Zip(CoreValley.Water(gpu), (a, b) => Math.Abs(a - b)).Max();

    // How far apart the two solvers are, to tell the noise of the float at the edge of the films from a fault.
    private static string Divergence(WaterState twin, WaterState gpu)
    {
        var (a, b) = (CoreValley.Water(twin), CoreValley.Water(gpu));
        const int Wet = CoreValley.WetUnits;
        var apart = Enumerable.Range(0, a.Length).Where(cell => a[cell] > Wet != b[cell] > Wet).ToArray();
        var l1 = Enumerable.Range(0, a.Length).Sum(cell => (long)Math.Abs(a[cell] - b[cell]));

        return $"{apart.Length} cells wet in one only (twin/GPU: "
            + string.Join(", ", apart.Take(6).Select(cell => $"{a[cell]}/{b[cell]}"))
            + $"), L1 {l1} of {a.Sum(units => (long)units)} units, deepest {a.Max()}";
    }

    private static CoreValley River(int side = CoreValley.Side) =>
        CoreValley.Of((x, z) => (0.02 * (side - x)) + (0.1 * Math.Abs(z - (side / 2))), (_, _) => 0, side: side);

    // In proportion to the map, and an odd number of rows, so that they stay centred on the channel.
    private static IEnumerable<int> InletsOf(GridShape shape)
    {
        var rows = (InletRows * shape.HeightCells / CoreValley.Side) | 1;

        return Enumerable.Range((shape.HeightCells / 2) - (rows / 2), rows);
    }

    // A triangular hydrograph on the west border; the wall raises the column in the middle of the map by a metre.
    private static WaterStepInput RiverStep(CoreValley valley, long step, bool withObstacle)
    {
        var units = (int)(RiverPeakUnits * Math.Max(0, 1 - (Math.Abs(step - RiverPeakStep) / (double)RiverPeakStep)));
        var edits = !withObstacle ? [] : step == ObstacleRaised ? Wall(valley, raised: true)
            : step == ObstacleRemoved ? Wall(valley, raised: false) : Array.Empty<BedElevationEdit>();

        return new WaterStepInput
        {
            RiverInflows = units == 0 ? [] : [.. InletsOf(valley.Shape).Select(z => new WaterDeposit(valley.Cell(0, z), units))],
            Outlets = CoreValley.EastColumn(valley.Shape),
            ElevationEdits = edits,
        };
    }

    private static BedElevationEdit[] Wall(CoreValley valley, bool raised)
    {
        const int Metre = 10_000;
        return Enumerable.Range(0, valley.Shape.HeightCells)
            .Select(z => valley.Cell(valley.Shape.WidthCells / 2, z))
            .Select(cell => new BedElevationEdit(cell, new Elevation(valley.Bed[cell.Value].Units + (raised ? Metre : 0))))
            .ToArray();
    }

    // The same steps on both solvers, with the substeps the twin plans; after each, the balance of the GPU to the
    // unit and the limits of the step against the twin. At its widest, the water has to cover widestAtLeast cells.
    private static string? AgainstTheTwin(
        CoreValley valley, int steps, Func<long, WaterStepInput> inputOf, Func<long, Limits> limitsOf, string label,
        int widestAtLeast = 0)
    {
        using var cpu = valley.NewCpu(TwinPartitions);
        using var gpu = valley.NewGpu();
        cpu.Load(valley.Start);
        gpu.Load(valley.Start);
        var total = CoreValley.Total(valley.Start);
        var substeps = valley.SubstepsAfter(valley.Start);
        var worst = 1.0;
        var worstUnchecked = 1.0;
        var worstAboveFilms = 1.0;
        var widest = 0;
        var largestCellGap = 0;

        // Against all the water that has been on the map: what is left at the end of a recession is too little.
        var largestVolumeGap = 0.0;
        var entered = total;
        for (var step = 1; step <= steps; step++)
        {
            var input = inputOf(step);
            var limits = limitsOf(step);
            var run = substeps * limits.SubstepFactor;
            cpu.BeginStep(step, input, run);
            cpu.Advance(run);
            var summary = cpu.WaitSummary(step);
            gpu.BeginStep(step, input, run);
            gpu.Advance(run);
            var exported = gpu.ExportState();
            total += valley.Arrived(input) - gpu.ReadServed().Withdrawals.Sum(units => (long)units) - gpu.ReadOutflow();
            if (CoreValley.Total(exported) != total)
            {
                return $"{label}, step {step}: {CoreValley.Total(exported)} units on the GPU; {total} expected";
            }

            var twin = cpu.ExportState();
            entered += valley.Arrived(input);
            var iou = CoreValley.WetIoU(twin, exported, CoreValley.WetUnits);
            worstAboveFilms = Math.Min(worstAboveFilms, CoreValley.WetIoU(twin, exported, valley.FilmUnits));
            largestVolumeGap = Math.Max(
                largestVolumeGap, Math.Abs(CoreValley.Total(twin) - total) / (double)Math.Max(1, entered));
            var cellGap = LargestCellGap(twin, exported);
            largestCellGap = Math.Max(largestCellGap, cellGap);
            widest = Math.Max(widest, CoreValley.Water(twin).Count(units => units > CoreValley.WetUnits));
            if (iou < limits.IoU || cellGap > limits.CellUnits)
            {
                return $"{label}, step {step}: IoU {iou:F5} and {cellGap} units apart in a cell, against {limits}; "
                    + Divergence(twin, exported);
            }

            worst = limits.IoU is null ? worst : Math.Min(worst, iou);
            worstUnchecked = limits.IoU is null ? Math.Min(worstUnchecked, iou) : worstUnchecked;

            substeps = WaterSubstepPlanner.Plan(summary, valley.Parameters);
        }

        GD.Print($"{label}: lowest IoU above 5 cm {worst:F5} under a threshold, {worstUnchecked:F5} written down "
            + $"only; data: lowest IoU above the films {worstAboveFilms:F5}, largest volume gap {largestVolumeGap:E2} of "
            + $"the water that entered, largest gap in a cell {largestCellGap} units, up to {widest} wet cells");

        return widest >= widestAtLeast ? null : $"{label}: only {widest} wet cells; {widestAtLeast} needed";
    }
}
