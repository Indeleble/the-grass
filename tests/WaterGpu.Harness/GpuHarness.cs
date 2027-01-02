using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// Runs one case of the GPU water, named by '--case', prints its outcome to standard output and quits with a
/// non-zero code if it fails (hydrology 029, CA-HID029-7). It needs a window: the solver runs on the main device.
/// The cases of a game (hydrology 029e) run on a worker while the frames go by, as the simulation thread would.
/// </summary>
public partial class GpuHarness : Node
{
    private const string CaseOption = "--case";
    private const int PassedExitCode = 0;
    private const int FailedExitCode = 1;
    private const int UnknownCaseExitCode = 2;

    private static readonly Dictionary<string, Func<string?>> Cases =
        HarnessCases.All.Concat(SourceCases.All).Concat(CoreCases.All).Concat(ActivationCases.All)
            .Concat(ReadbackCases.All).Concat(ExitCases.All).Concat(SurfaceCases.All).Concat(BeginFailureCases.All)
            .Concat(ContractCases.All).Concat(ChannelCases.All).Concat(ChannelWaterCases.All)
            .Concat(ChannelRecordCases.All).Concat(ChannelSubstepCases.All).Concat(ValleyCostCases.All)
            .Concat(SurfaceDitchCases.All)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

    // Run on a worker while the frames go by, as the simulation thread would.
    private static readonly Dictionary<string, Func<string?>> Threaded =
        GameCases.Threaded.Concat(SurfaceCases.Threaded).Concat(SplitCases.Threaded)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

    private readonly Queue<string> _pending = new();
    private (string Name, Task<string?> Outcome)? _running;
    private bool _failed;

    // '--case a,b,c' runs several cases in one launch; the code is non-zero if any of them fails.
    public override void _Ready()
    {
        var names = CaseNames(OS.GetCmdlineUserArgs());
        var unknown = names.FirstOrDefault(name => !Cases.ContainsKey(name) && !Threaded.ContainsKey(name));
        if (names.Length == 0 || unknown is not null)
        {
            var known = Cases.Keys.Concat(Threaded.Keys);
            GD.Print($"harness: unknown case '{unknown}'; known: {string.Join(", ", known)}");
            SetProcess(false);
            GetTree().Quit(UnknownCaseExitCode);
            return;
        }

        foreach (var name in names)
        {
            _pending.Enqueue(name);
        }
    }

    public override void _Process(double delta)
    {
        if (_running is { } running)
        {
            if (!running.Outcome.IsCompleted)
            {
                return;
            }

            Report(running.Name, running.Outcome.Result);
            _running = null;
        }

        while (_pending.TryDequeue(out var name))
        {
            if (Threaded.TryGetValue(name, out var threaded))
            {
                _running = (name, Task.Run(() => Outcome(threaded)));
                return;
            }

            Report(name, Outcome(Cases[name]));
        }

        SetProcess(false);
        GetTree().Quit(_failed ? FailedExitCode : PassedExitCode);
    }

    private void Report(string name, string? failure)
    {
        _failed |= failure is not null;
        GD.Print(failure is null ? $"case {name}: PASS" : $"case {name}: FAIL - {failure}");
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
