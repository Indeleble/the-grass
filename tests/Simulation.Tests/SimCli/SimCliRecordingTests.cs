using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Content;
using TheGrass.Content.Saves;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.SimCli;

/// <summary>SimCli playing a recorded game again (story montaje 045).</summary>
public sealed class SimCliRecordingTests : IDisposable
{
    private const string Seed = "recorded";
    private const string OtherData = "other";

    // Without the river, as in the other tests of the process: with it a day of the twin takes minutes.
    private const string NoRiver = "--no-river";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-simcli-recording-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H045M-1 and 3: an order of the first day, one the game turned down in another way, one without its
    // result, as of a game that broke, and one of a later day.
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_ARecording_PlaysItsOrdersInTheirStepAndSaysWhichDiffer()
    {
        var hash = BaseGameContent.Load(DataFolderTests.Find()).Hash;
        var path = Record(hash, (10, Applied), (20, new OrderResult(false, new ReasonCode(99), 0)), (30, OrderResult.Unknown), (2_000, Applied));

        var run = Run("--recording", path, "--days", "1", NoRiver);
        var plain = Run("--seed", Seed, "--days", "1", NoRiver);

        Assert.Equal(0, run.ExitCode);
        Assert.StartsWith($"seed: {Seed} ", run.Lines[0], StringComparison.Ordinal);
        Assert.Contains("replay: orders=3 left=1 without_result=1 differences=1", run.Lines);
        Assert.StartsWith(
            "replay_difference: step=20 sequence=2 recorded=rejected:99 replayed=applied:",
            Assert.Single(run.Starting("replay_difference: ")),
            StringComparison.Ordinal);
        Assert.DoesNotContain("warning", run.Error, StringComparison.Ordinal);
        Assert.NotEqual(plain.Starting("hash "), run.Starting("hash "));
        Assert.Empty(plain.Starting("replay"));
    }

    // CA-H045M-2, 4 and 5
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_ARecordingOfOtherDataCutShort_WarnsAndPrintsTheSameTwice()
    {
        var path = Record(OtherData, (10, Applied));
        using (var file = new FileStream(path, FileMode.Append))
        {
            file.Write([100, 0, 0, 0, 1]);
        }

        var first = Run("--recording", path, "--days", "1", NoRiver);
        var second = Run("--recording", path, "--days", "1", NoRiver);

        Assert.Equal(0, first.ExitCode);
        Assert.Contains($"warning: the recording is of data {OtherData}", first.Error, StringComparison.Ordinal);
        Assert.Contains("cut short", first.Error, StringComparison.Ordinal);
        Assert.Contains("replay: orders=1 left=0 without_result=0 differences=0", first.Lines);
        Assert.Equal(WithoutTiming(first), WithoutTiming(second));
    }

    // CA-H045M-5
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_ARecordingThatCannotBePlayed_NamesTheArgumentOrTheFileAndFails()
    {
        var noRecording = Path.Combine(_folder.FullName, "none.tgrec");
        File.WriteAllText(noRecording, "something else");
        var missing = Path.Combine(_folder.FullName, "missing.tgrec");

        Assert.All(
            new (string Named, string[] Arguments)[]
            {
                ("'--seed'", ["--recording", missing, "--seed", "1", "--days", "1"]),
                ("'--recording'", ["--days", "1", "--recording"]),
                (missing, ["--recording", missing, "--days", "1"]),
                (noRecording, ["--recording", noRecording, "--days", "1"]),
            },
            wrong =>
            {
                var run = Run(wrong.Arguments);
                Assert.NotEqual(0, run.ExitCode);
                Assert.Contains(wrong.Named, run.Error, StringComparison.Ordinal);
                Assert.Empty(run.Lines);
            });
    }

    private static OrderResult Applied => new(true, ReasonCode.None, 0);

    // The orders of a game as its session would have handed them over.
    private string Record(string dataHash, params (long Step, OrderResult Result)[] orders)
    {
        var codecs = new CommandCodecs(GameSession.Build(Session.SessionFixture.Request()).CommandTypes);
        NeedsCommandCodecs.AddTo(codecs);
        using var writer = GameRecordingWriter.Create(
            _folder.FullName, "game", new GameRecordingHeader(Seed, dataHash, "test", []), kept: 1);
        var workday = new SetWorkdayCommand(1, 8 * 3_600, 16 * 3_600);
        foreach (var (order, index) in orders.Select((order, index) => (order, index)))
        {
            var bytes = new CanonicalWriter();
            codecs.WriteOrderLog([new LoggedOrder<SetWorkdayCommand>(order.Step, index + 1, workday, order.Result)], bytes);
            writer.Write(bytes.WrittenBytes.ToArray());
        }

        return writer.Path;
    }

    private static IEnumerable<string> WithoutTiming(SimCliRun run) =>
        run.Lines.Where(line => !line.StartsWith("timing ", StringComparison.Ordinal));

    // The test project's reference to SimCli builds it first: it is run from its own output folder.
    private static SimCliRun Run(params string[] arguments)
    {
        var root = Directory.GetParent(DataFolderTests.Find())!.FullName;
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        start.ArgumentList.Add(Path.Combine(root, "tools", "SimCli", "bin", configuration, "net8.0", "TheGrass.SimCli.dll"));
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r'));
        return new SimCliRun(process.ExitCode, [.. lines], error.GetAwaiter().GetResult());
    }

    private sealed record SimCliRun(int ExitCode, IReadOnlyList<string> Lines, string Error)
    {
        public IReadOnlyList<string> Starting(string prefix) =>
            [.. Lines.Where(line => line.StartsWith(prefix, StringComparison.Ordinal))];
    }
}
