using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// Runs one case of the GPU water, named by '--case', prints its outcome to standard output and quits with a
/// non-zero code if it fails (hydrology 029, CA-HID029-7). It needs a window: the solver runs on the main device.
/// </summary>
public partial class GpuHarness : Node
{
    private const string CaseOption = "--case";
    private const int PassedExitCode = 0;
    private const int FailedExitCode = 1;
    private const int UnknownCaseExitCode = 2;

    public override void _Ready()
    {
        var name = CaseName(OS.GetCmdlineUserArgs());
        if (name is null || !HarnessCases.All.TryGetValue(name, out var run))
        {
            GD.Print($"harness: unknown case '{name}'; known: {string.Join(", ", HarnessCases.All.Keys)}");
            GetTree().Quit(UnknownCaseExitCode);
            return;
        }

        var failure = Outcome(run);
        GD.Print(failure is null ? $"case {name}: PASS" : $"case {name}: FAIL - {failure}");
        GetTree().Quit(failure is null ? PassedExitCode : FailedExitCode);
    }

    private static string? CaseName(IReadOnlyList<string> arguments) =>
        arguments.SkipWhile(argument => argument != CaseOption).Skip(1).FirstOrDefault();

    // Whatever a case throws is its failure, written out: the harness never ends without saying why.
#pragma warning disable CA1031 // Do not catch general exception types
    private static string? Outcome(Func<string?> run)
    {
        try
        {
            return run();
        }
        catch (Exception failure)
        {
            return $"{failure.GetType().Name}: {failure.Message}";
        }
    }
#pragma warning restore CA1031
}
