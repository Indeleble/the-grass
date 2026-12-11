using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Partida;

public class FinishedGameStateTests
{
    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);

    // A day in the third season of the second year.
    private static readonly WorldDate Extinction = Calendar.DateAt(1_440 * 91);

    internal static GameSummary Sample() => new()
    {
        Seed = "Río Seco 7",
        MapSizeM = 4_000,
        ExtinctionDate = Extinction,
        DaysLived = 92,
        PeakPopulation = 31,
        Born = 22,
        Dead = 34,
        LastSettlerName = "Itzel",
        LastSettlerAgeYears = 61,
    };

    [Fact]
    public void NoSummaryUntilTheGameIsFinished()
    {
        var machine = InProgress();

        Assert.Null(machine.Summary);
        Assert.Null(default(GameSummary));
        Assert.Throws<ArgumentNullException>(() => machine.TryFinish(default!));
        Assert.Equal(GameStatus.InProgress, machine.Status);
    }

    [Fact]
    public void TryFinish_KeepsTheSameSummaryInstance()
    {
        var machine = InProgress();
        var summary = Sample();

        Assert.True(machine.TryFinish(summary));

        Assert.Equal(GameStatus.Finished, machine.Status);
        Assert.Same(summary, machine.Summary);
        Assert.False(machine.TryFinish(Sample() with { }));
        Assert.Same(summary, machine.Summary);
    }

    [Fact]
    public void TryChangeTo_CannotFinishWithoutASummary()
    {
        var machine = InProgress();

        Assert.False(machine.TryChangeTo(GameStatus.Finished));

        Assert.Equal(GameStatus.InProgress, machine.Status);
    }

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.Creating)]
    public void LeavingFinished_DropsTheSummary(GameStatus next)
    {
        var machine = Finished(Sample());

        Assert.True(machine.TryChangeTo(next));

        Assert.Null(machine.Summary);
    }

    [Fact]
    public void ExportAndImport_GivesAFinishedGameWithTheSameSummary()
    {
        var summary = Sample();
        var target = new GameStateMachine();

        SavableStateRoundTrip.Check(
            Finished(summary), target, machine => Assert.True(machine.TryChangeTo(GameStatus.NoGame)));

        Assert.Equal(GameStatus.Finished, target.Status);
        Assert.Equal(summary, target.Summary);
        Assert.Equal(Extinction, target.Summary!.ExtinctionDate);
    }

    [Fact]
    public void Summary_EntersTheHash()
    {
        var sample = Sample();
        var changed = new[]
        {
            sample with { Seed = "other" },
            sample with { MapSizeM = 5_000 },
            sample with { ExtinctionDate = Calendar.DateAt(0) },
            sample with { DaysLived = 93 },
            sample with { PeakPopulation = 32 },
            sample with { Born = 23 },
            sample with { Dead = 35 },
            sample with { LastSettlerName = "Nahui" },
            sample with { LastSettlerAgeYears = 62 },
        };

        var hashes = changed.Append(sample)
            .Select(summary => Convert.ToHexString(SavableStateRoundTrip.Hashed(Finished(summary))))
            .ToList();

        Assert.Equal(hashes.Count, hashes.Distinct().Count());
        Assert.Equal(
            SavableStateRoundTrip.Hashed(Finished(sample)), SavableStateRoundTrip.Hashed(Finished(Sample())));
    }

    [Fact]
    public void Summary_HasNoScoreAndOnlyTheAgreedFacts()
    {
        var facts = typeof(GameSummary).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal);

        Assert.Equal(
            ["Born", "DaysLived", "Dead", "ExtinctionDate", "LastSettlerAgeYears", "LastSettlerName", "MapSizeM",
                "PeakPopulation", "Seed"],
            facts);
    }

    [Fact]
    public void Summary_AcceptsZeroCounts()
    {
        var summary = Sample() with
        {
            DaysLived = 0,
            PeakPopulation = 0,
            Born = 0,
            Dead = 0,
            LastSettlerAgeYears = 0,
        };

        Assert.True(InProgress().TryFinish(summary));
    }

    [Fact]
    public void Summary_RejectsNegativeCountsAndEmptyNames()
    {
        var sample = Sample();
        Action[] invalid =
        [
            () => _ = sample with { MapSizeM = 0 },
            () => _ = sample with { DaysLived = -1 },
            () => _ = sample with { PeakPopulation = -1 },
            () => _ = sample with { Born = -1 },
            () => _ = sample with { Dead = -1 },
            () => _ = sample with { LastSettlerAgeYears = -1 },
            () => _ = sample with { Seed = " " },
            () => _ = sample with { LastSettlerName = "" },
        ];

        Assert.All(invalid, build => Assert.ThrowsAny<ArgumentException>(build));
    }

    [Theory]
    [InlineData(nameof(Saved.MapSizeM))]
    [InlineData(nameof(Saved.Year))]
    [InlineData(nameof(Saved.Season))]
    [InlineData(nameof(Saved.Day))]
    [InlineData(nameof(Saved.SecondOfDay))]
    [InlineData(nameof(Saved.DaysLived))]
    [InlineData(nameof(Saved.PeakPopulation))]
    [InlineData(nameof(Saved.Born))]
    [InlineData(nameof(Saved.Dead))]
    [InlineData(nameof(Saved.LastName))]
    [InlineData(nameof(Saved.LastAge))]
    public void ImportState_ACorruptSummary_ThrowsAndChangesNothing(string field)
    {
        var saved = field switch
        {
            nameof(Saved.MapSizeM) => new Saved { MapSizeM = -1 },
            nameof(Saved.Year) => new Saved { Year = 0 },
            nameof(Saved.Season) => new Saved { Season = 4 },
            nameof(Saved.Day) => new Saved { Day = 0 },
            nameof(Saved.SecondOfDay) => new Saved { SecondOfDay = 86_400 },
            nameof(Saved.DaysLived) => new Saved { DaysLived = -1 },
            nameof(Saved.PeakPopulation) => new Saved { PeakPopulation = -1 },
            nameof(Saved.Born) => new Saved { Born = -1 },
            nameof(Saved.Dead) => new Saved { Dead = -1 },
            nameof(Saved.LastName) => new Saved { LastName = "" },
            _ => new Saved { LastAge = -1 },
        };

        AssertRejected(saved);
    }

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.Creating)]
    [InlineData(GameStatus.InProgress)]
    public void ImportState_ASummaryOutsideAFinishedGame_Throws(GameStatus status) =>
        AssertRejected(new Saved { Status = (byte)status });

    [Fact]
    public void ImportState_AFinishedGameWithoutSummary_Throws() =>
        AssertRejected(new Saved { HasSummary = false });

    [Fact]
    public void ImportState_TheUncorruptedBytes_AreRead()
    {
        var machine = new GameStateMachine();

        SavableStateRoundTrip.Load(machine, new Saved().Bytes(), machine.StateVersion);

        Assert.Equal("Itzel", machine.Summary!.LastSettlerName);
        Assert.Equal(2, machine.Summary.ExtinctionDate.Year);
    }

    private static void AssertRejected(Saved saved)
    {
        var machine = InProgress();

        Assert.Throws<InvalidDataException>(() => machine.ImportState(
            new CanonicalReader(saved.Bytes()), machine.StateVersion, null!));

        Assert.Equal(GameStatus.InProgress, machine.Status);
        Assert.Null(machine.Summary);
    }

    private static GameStateMachine InProgress()
    {
        var machine = new GameStateMachine();
        Assert.True(machine.TryChangeTo(GameStatus.Creating));
        Assert.True(machine.TryChangeTo(GameStatus.InProgress));
        return machine;
    }

    private static GameStateMachine Finished(GameSummary summary)
    {
        var machine = InProgress();
        Assert.True(machine.TryFinish(summary));
        return machine;
    }

    // The saved layout, written by hand to be able to corrupt one field at a time.
    private sealed record Saved
    {
        public byte Status { get; init; } = (byte)GameStatus.Finished;

        public bool HasSummary { get; init; } = true;

        public int MapSizeM { get; init; } = 4_000;

        public long Year { get; init; } = 2;

        public byte Season { get; init; } = 2;

        public int Day { get; init; } = 3;

        public int SecondOfDay { get; init; } = 3_600;

        public long DaysLived { get; init; } = 92;

        public int PeakPopulation { get; init; } = 31;

        public int Born { get; init; } = 22;

        public int Dead { get; init; } = 34;

        public string LastName { get; init; } = "Itzel";

        public int LastAge { get; init; } = 61;

        public byte[] Bytes() => SavableStateRoundTrip.Written(writer =>
        {
            writer.Write(Status);
            writer.Write(HasSummary);
            if (!HasSummary)
            {
                return;
            }

            writer.Write("seed");
            writer.Write(MapSizeM);
            writer.Write(Year);
            writer.Write(Season);
            writer.Write(Day);
            writer.Write(SecondOfDay);
            writer.Write(DaysLived);
            writer.Write(PeakPopulation);
            writer.Write(Born);
            writer.Write(Dead);
            writer.Write(LastName);
            writer.Write(LastAge);
        });
    }
}
