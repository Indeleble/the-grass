using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.SimCli;

/// <summary>SimCli run as a process of its own, as /soak-test runs it (story bucle-y-hash 012).</summary>
public sealed class SimCliProcessTests
{
    private const string TimingPrefix = "timing ";
    private const string HashPrefix = "hash ";
    private const string SystemPrefix = "system ";

    // A run with its river takes far longer, and what these tests look at is not the water (D104).
    private const string NoRiver = "--no-river";

    // From 6:00, the first day closes at 24:00: 18 hours in steps of 3 minutes.
    private const int LongStepsOfTheFirstDay = 360;

    // The plain runs that several tests only read: each is one process, however many of them look at it.
    private static readonly Lazy<SimCliRun> OneDayOfSeedOne = new(() => Run("--seed", "1", "--days", "1", NoRiver));
    private static readonly Lazy<SimCliRun> TwoDaysOfSeedOne = new(() => Run("--seed", "1", "--days", "2", NoRiver));
    private static readonly Lazy<SimCliRun> ThreeDaysOfSeedTwo = new(() => Run("--seed", "2", "--days", "3", NoRiver));

    // CA-B012-1
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_SameSeedInTwoProcesses_PrintsTheSameComparableLines()
    {
        var first = TwoDaysOfSeedOne.Value;
        var second = Run("--seed", "1", "--days", "2", NoRiver);

        Assert.Equal((0, string.Empty), (first.ExitCode, first.Error));
        Assert.Equal(first.Comparable, second.Comparable);
    }

    // CA-B012-1: middle and end of each day, the hash of data/ and the list of mods.
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_TwoDays_PrintsTheHashesOfNoonAndMidnightTheDataHashAndTheMods()
    {
        var run = TwoDaysOfSeedOne.Value;

        Assert.Equal(
            ["hash day=1 time=12:00 step=360", "hash day=1 time=24:00 step=1080",
             "hash day=2 time=12:00 step=1800", "hash day=2 time=24:00 step=2520"],
            run.Starting(HashPrefix).Select(WithoutTotal));
        Assert.Equal(4, run.Starting(HashPrefix).Select(Total).Distinct().Count());
        Assert.Contains($"data_hash: {DataFolderTests.LoadBaseGame().Hash}", run.Lines);
        Assert.Contains("mods: none", run.Lines);
        Assert.Contains("river: off", run.Lines);
        Assert.Empty(run.Starting(SystemPrefix));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Run_OneDay_StopsWhenTheFirstDayCloses()
    {
        var run = OneDayOfSeedOne.Value;

        Assert.Equal(2, run.Starting(HashPrefix).Count);
        Assert.StartsWith("hash day=1 time=24:00 step=1080", run.Starting(HashPrefix)[^1], StringComparison.Ordinal);
    }

    // The seed is prepared as the game prepares it (ADR-0009 D7).
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_SeedWithOuterSpacesAndDecomposedLetters_IsTheTrimmedComposedSeed()
    {
        var typed = Run("--seed", "  valé ", "--days", "1", NoRiver);
        var composed = Run("--seed", "valé", "--days", "1", NoRiver);

        Assert.Equal(composed.Comparable, typed.Comparable);
        var expected = WorldSeed.FromText("valé").Value.ToString("x16", CultureInfo.InvariantCulture);
        Assert.Contains($"seed: valé world_seed={expected}", typed.Lines);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void Run_AnotherSeed_PrintsAnotherSeedLine()
    {
        var first = OneDayOfSeedOne.Value;
        var second = ThreeDaysOfSeedTwo.Value;

        // A run that failed prints no line, and no line would differ from one.
        Assert.NotEqual(Assert.Single(first.Starting("seed: ")), Assert.Single(second.Starting("seed: ")));
    }

    // CA-B012-2. One day, as its hash of every step is what costs (D112); the plain run's noon and midnight are in it.
    // Each hash reads the whole world, so the day is run on a copy of data/ with longer steps, and so fewer of them.
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_HashEachStep_PrintsOneHashPerStep() => WithDataCopy(data =>
    {
        LengthenTheWorldStep(data);

        var run = Run("--seed", "1", "--days", "1", "--data", data, "--hash-each-step", NoRiver);
        var plain = Run("--seed", "1", "--days", "1", "--data", data, NoRiver);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Error));
        var hashes = run.Starting(HashPrefix);
        Assert.Equal(LongStepsOfTheFirstDay, hashes.Count);
        Assert.StartsWith("hash day=1 time=06:03 step=1 total=", hashes[0], StringComparison.Ordinal);
        Assert.StartsWith("hash day=1 time=24:00 step=360 total=", hashes[^1], StringComparison.Ordinal);
        Assert.Equal(2, plain.Starting(HashPrefix).Count);
        Assert.Subset(hashes.ToHashSet(), plain.Starting(HashPrefix).ToHashSet());
    });

    // CA-B012-2
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_PerSystem_PrintsTheHashOfEachSystemAfterEachHash()
    {
        var run = Run("--seed", "1", "--days", "1", "--per-system", NoRiver);

        var systems = run.Starting(SystemPrefix).Select(line => line.Split(' ')[1]).ToArray();
        var first = systems[..(systems.Length / 2)];
        Assert.Equal(first, systems[first.Length..]);
        Assert.Equal(first.Order(StringComparer.Ordinal), first);
        Assert.Contains("loop.clock", first);
        Assert.Contains("commands", first);
    }

    // CA-MON010b-3 and 6
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_ThreeDays_HashesTheSameWithOneSeedAndOtherwiseWithAnother()
    {
        var first = Run("--seed", "1", "--days", "3", NoRiver);
        var again = Run("--seed", "1", "--days", "3", NoRiver);
        var other = ThreeDaysOfSeedTwo.Value;

        Assert.Equal((0, string.Empty), (first.ExitCode, first.Error));
        Assert.Equal(first.Starting(HashPrefix), again.Starting(HashPrefix));
        Assert.Equal((0, string.Empty), (other.ExitCode, other.Error));
        Assert.NotEqual(first.Starting(HashPrefix).Select(Total), other.Starting(HashPrefix).Select(Total));
    }

    // CA-MON010b-4, 5 and 7
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_OneDay_WritesTheAbsentSystemsOfTheRootAndThatNothingFailed()
    {
        var content = DataFolderTests.LoadBaseGame();
        var size = ((IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name]).Get(0).River.MapSizeM;
        var core = ((IContentTable<WaterCoreParameters>)content.Tables[WaterCoreBinding.Name]).Get(0);
        var session = SessionCreation.Create(new NewGameRequest(content, "1", size, core.ReadDelaySteps) { River = false }).Session!;

        var run = OneDayOfSeedOne.Value;

        Assert.Contains($"absent_systems: {string.Join(", ", session.AbsentSystems)}", run.Lines);
        Assert.Contains("mod_failure: none", run.Lines);
        Assert.Contains("conservation_violation: none", run.Lines);
    }

    // CA-B012-2: with no system yet there is nothing to reject and no alert to print.
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_WithNoCommandRejected_PrintsThatThereAreNone()
    {
        var run = OneDayOfSeedOne.Value;

        Assert.Contains("rejections: none", run.Lines);
    }

    // Performance: total and per step, apart from the lines that are compared.
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_AnyRun_PrintsTheTimeInTimingLines()
    {
        var run = OneDayOfSeedOne.Value;

        var timing = Assert.Single(run.Lines, line => line.StartsWith(TimingPrefix, StringComparison.Ordinal));
        Assert.Contains("total_ms=", timing, StringComparison.Ordinal);
        Assert.Contains("per_step_us=", timing, StringComparison.Ordinal);
    }

    // CA-B012-3
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("--seed", "--days", "1")]
    [InlineData("--days", "--seed", "1")]
    [InlineData("--days", "--seed", "1", "--days", "0")]
    [InlineData("--days", "--seed", "1", "--days", "-1")]
    [InlineData("--days", "--seed", "1", "--days", "1.5")]
    [InlineData("--days", "--seed", "1", "--days", "two")]
    [InlineData("--days", "--seed", "1", "--days", "2147483648")]
    [InlineData("--days", "--seed", "1", "--days")]
    [InlineData("--seed", "--days", "1", "--seed")]
    [InlineData("--seed", "--days", "1", "--seed", "   ")]
    [InlineData("--speed", "--seed", "1", "--days", "1", "--speed")]
    [InlineData("extra", "--seed", "1", "--days", "1", "extra")]
    [InlineData("--seed", "--seed", "1", "--seed", "2", "--days", "1")]
    [InlineData("--per-system", "--seed", "1", "--days", "1", "--per-system", "--per-system")]
    [InlineData("--data", "--seed", "1", "--days", "1", "--data")]
    public void Run_BadArguments_NamesTheArgumentAndFails(string named, params string[] arguments)
    {
        var run = Run(arguments);

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains($"'{named}'", run.Error, StringComparison.Ordinal);
        Assert.Empty(run.Lines);
    }

    // CA-B012-3
    [Trait("Category", "Slow")]
    [Fact]
    public void Run_DataThatIsNotValid_ListsEveryErrorAndFails() => WithDataCopy(data =>
    {
        File.WriteAllText(Path.Combine(data, "game", "time", "time.jsonc"), "{");
        File.WriteAllText(Path.Combine(data, "water", "core", "core.jsonc"), "[");

        var run = Run("--seed", "1", "--days", "1", "--data", data);

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains("game/time/time.jsonc", run.Error, StringComparison.Ordinal);
        Assert.Contains("water/core/core.jsonc", run.Error, StringComparison.Ordinal);
        Assert.Empty(run.Lines);
    });

    // CA-MON004-4: the list is one, so SimCli rejects what the game rejects, and with the same words.
    [Fact]
    public void Run_ScheduleOffTheDayBands_FailsWithTheErrorOfTheBaseGameList() => WithDataCopy(data =>
    {
        var schedule = Path.Combine(data, NeedsDefinitionValidator.ScheduleDataPath);
        File.WriteAllText(schedule, File.ReadAllText(schedule).Replace("17:00", "16:00", StringComparison.Ordinal));

        var expected = Assert.Throws<ContentLoadException>(() => BaseGameContent.Load(data));
        var run = Run("--seed", "1", "--days", "1", "--data", data);

        Assert.All(expected.Errors, error => Assert.Equal(DayBandsBinding.DataPath, error.File));
        Assert.Equal(
            expected.Errors.Select(error => $"error: {error}"),
            run.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')));
        Assert.NotEqual(0, run.ExitCode);
    });

    [Fact]
    public void Run_Help_PrintsEveryOptionAndSucceeds()
    {
        var run = Run("--help");

        Assert.Equal(0, run.ExitCode);
        var help = string.Join('\n', run.Lines);
        Assert.All(
            ["--seed", "--days", "--data", "--hash-each-step", "--per-system", NoRiver],
            option => Assert.Contains(option, help, StringComparison.Ordinal));
    }

    private static string WithoutTotal(string hashLine) =>
        hashLine[..hashLine.IndexOf(" total=", StringComparison.Ordinal)];

    private static string Total(string hashLine) =>
        hashLine[hashLine.IndexOf(" total=", StringComparison.Ordinal)..];

    private static void WithDataCopy(Action<string> test)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-simcli-");
        try
        {
            DataCopy.Of(DataFolderTests.Find(), folder.FullName);
            test(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // 180 s is the longest step that every duration and time of day of the base data is still a multiple of.
    private static void LengthenTheWorldStep(string data)
    {
        var time = Path.Combine(data, "game", "time", "time.jsonc");
        var text = File.ReadAllText(time);
        File.WriteAllText(time, text.Replace("\"world_step_s\": 60,", "\"world_step_s\": 180,", StringComparison.Ordinal));
    }

    // The test project's reference to SimCli builds it first: it is run from its own output folder.
    private static SimCliRun Run(params string[] arguments)
    {
        var root = Directory.GetParent(DataFolderTests.Find())!.FullName;
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var program = Path.Combine(root, "tools", "SimCli", "bin", configuration, "net8.0", "TheGrass.SimCli.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        start.ArgumentList.Add(program);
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
        public IReadOnlyList<string> Comparable =>
            [.. Lines.Where(line => !line.StartsWith(TimingPrefix, StringComparison.Ordinal))];

        public IReadOnlyList<string> Starting(string prefix) =>
            [.. Lines.Where(line => line.StartsWith(prefix, StringComparison.Ordinal))];
    }
}
