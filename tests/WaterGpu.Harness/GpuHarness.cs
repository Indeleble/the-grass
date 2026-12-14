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

    private static readonly Dictionary<string, Func<string?>> Cases =
        HarnessCases.All.Concat(SourceCases.All).Concat(CoreCases.All).Concat(ActivationCases.All)
            .Concat(ReadbackCases.All)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

    // '--case a,b,c' runs several cases in one launch; the code is non-zero if any of them fails.
    public override void _Ready()
    {
        var names = CaseNames(OS.GetCmdlineUserArgs());
        var unknown = names.FirstOrDefault(name => !Cases.ContainsKey(name));
        if (names.Length == 0 || unknown is not null)
        {
            GD.Print($"harness: unknown case '{unknown}'; known: {string.Join(", ", Cases.Keys)}");
            GetTree().Quit(UnknownCaseExitCode);
            return;
        }

        var failed = false;
        foreach (var name in names)
        {
            var failure = Outcome(Cases[name]);
            failed |= failure is not null;
            GD.Print(failure is null ? $"case {name}: PASS" : $"case {name}: FAIL - {failure}");
        }

        GetTree().Quit(failed ? FailedExitCode : PassedExitCode);
    }

    private static string[] CaseNames(IReadOnlyList<string> arguments) =>
        arguments.SkipWhile(argument => argument != CaseOption).Skip(1).FirstOrDefault()?.Split(',') ?? [];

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
