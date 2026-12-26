using System;
using System.Collections.Generic;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// What the GPU solver and the twin refuse alike instead of dropping it without a word (hydrology 053).
/// </summary>
internal static class ContractCases
{
    private const int Substeps = 3;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["sheet-of-a-past-step"] = SheetOfAPastStep,
        ["load-mid-step"] = LoadMidStep,
        ["load-after-failure-mid-step"] = LoadAfterFailureMidStep,
    };

    // CA-H053-1.
    private static string? SheetOfAPastStep()
    {
        var valley = CoreValley.DamBreak();
        using var cpu = valley.NewCpu();
        using var gpu = valley.NewGpu();

        return SheetsOfAPastStep("the twin", cpu, valley) ?? SheetsOfAPastStep("the GPU", gpu, valley);
    }

    private static string? SheetsOfAPastStep(string name, IWaterSolver solver, CoreValley valley)
    {
        solver.Load(valley.Start);
        for (var step = 1; step <= 2; step++)
        {
            solver.BeginStep(step, new WaterStepInput(), Substeps);
            solver.Advance(Substeps);
        }

        if (!Refused(() => solver.RequestSheet(1)))
        {
            return $"{name} took the sheet of a past step, with the last step ended";
        }

        solver.BeginStep(3, new WaterStepInput(), Substeps);
        solver.Advance(1);
        if (!Refused(() => solver.RequestSheet(2)))
        {
            return $"{name} took the sheet of a past step, half way through the next";
        }

        solver.RequestSheet(4);
        solver.RequestSheet(3);
        solver.Advance(Substeps);
        if (solver.WaitSheet(3).Step != 3)
        {
            return $"{name} gave the sheet of another step";
        }

        solver.Load(valley.Start);
        if (Refused(() => solver.RequestSheet(1)))
        {
            return $"{name} refused an earlier step after a load";
        }

        // Step 3 had begun before the load: the one asked for now has not.
        solver.RequestSheet(3);
        solver.BeginStep(3, new WaterStepInput(), Substeps);
        solver.Advance(Substeps);
        var sheet = solver.WaitSheet(3);

        return sheet.Water.Span.SequenceEqual(CoreValley.Water(solver.ExportState()))
            ? null
            : $"{name} gave the loaded water as the sheet of a step not yet begun";
    }

    // CA-H053-2: refused and nothing changed, on each against itself without the load.
    private static string? LoadMidStep()
    {
        var valley = CoreValley.DamBreak();
        using var cpu = valley.NewCpu();
        using var untouchedCpu = valley.NewCpu();
        using var gpu = valley.NewGpu();
        using var untouchedGpu = valley.NewGpu();

        return LoadsMidStep("the twin", cpu, untouchedCpu, valley)
            ?? LoadsMidStep("the GPU", gpu, untouchedGpu, valley);
    }

    private static string? LoadsMidStep(string name, IWaterSolver solver, IWaterSolver untouched, CoreValley valley)
    {
        foreach (var each in new[] { solver, untouched })
        {
            each.Load(valley.Start);
            each.BeginStep(1, new WaterStepInput(), Substeps);
            each.Advance(1);
        }

        if (!Refused(() => solver.Load(new WaterState(valley.Shape))))
        {
            return $"{name} took a load half way through a step";
        }

        solver.Advance(Substeps);
        untouched.Advance(Substeps);

        return HarnessCases.Difference(untouched.ExportState(), solver.ExportState(), $"{name}, after a refused load");
    }

    // CA-H053-2: a failed solver takes a load although substeps are still to run, its way back. The summary of step
    // 1 says it is invalid and is only read half way through step 2.
    private static string? LoadAfterFailureMidStep()
    {
        var valley = CoreValley.DamBreak();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var overflowing = new WaterStepInput { Deposits = [new(valley.Cell(2, 2), int.MaxValue)] };
        gpu.BeginStep(1, overflowing, Substeps);
        gpu.Advance(Substeps);
        gpu.BeginStep(2, new WaterStepInput(), Substeps);
        gpu.Advance(1);
        if (!Refused(() => gpu.WaitSummary(1)))
        {
            return "the invalid summary of step 1 was accepted: the case proves nothing";
        }

        gpu.Load(valley.Start);
        gpu.BeginStep(3, new WaterStepInput(), Substeps);
        gpu.Advance(Substeps);
        gpu.WaitSummary(3);

        return null;
    }

    private static bool Refused(Action run)
    {
        try
        {
            run();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
