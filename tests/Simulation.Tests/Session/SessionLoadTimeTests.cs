using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The step of the world and the calendar of a save rule over those of data/ (ADR-0012 D3).</summary>
public sealed class SessionLoadTimeTests
{
    private const int HalfDay = 720;
    private const int SecondsPerHour = 3_600;

    // CA-MON028-1.
    [Fact]
    public void Load_WithAnotherWorldStepInData_GoesOnWithTheSavedOne() =>
        GoesOnAsIfNeverSaved(time => time with { WorldStepSeconds = time.WorldStepSeconds * 2 });

    // CA-MON028-2.
    // The saved game has seasons of one day, so that one ends while it is being compared.
    [Fact]
    public void Load_WithAnotherSeasonLengthInData_GoesOnWithTheSavedOne() =>
        GoesOnAsIfNeverSaved(time => time, time => time with { DaysPerSeason = 1 });

    [Fact]
    public void Load_WithAnotherStartHourInData_GoesOnWithTheSavedOne() =>
        GoesOnAsIfNeverSaved(time => time with { StartSecondOfDay = time.StartSecondOfDay + SecondsPerHour });

    // TD-446: whoever writes the next header or paces the steps must not take the one of data/.
    [Fact]
    public void Load_WithAnotherWorldStepInData_GivesTheStepOfTheSave()
    {
        var saved = GameSession.Build(SessionFixture.Request());

        var load = Load(
            SessionContinuityTests.SaveFile(saved),
            WithTime(time => time with { WorldStepSeconds = time.WorldStepSeconds * 2 }));

        Assert.Equal(saved.WorldStepSeconds, load.Session!.WorldStepSeconds);
    }

    // CA-MON028-3: a clock that cannot be read is refused before the world is mounted on it.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, -1)]
    public void Load_OfAClockWithAnImpossibleCalendar_IsRefused(int daysPerSeason, int startSecondOfDay)
    {
        var writer = new CanonicalWriter();
        writer.Write(0L);
        writer.Write(1);
        writer.Write(daysPerSeason);
        writer.Write(startSecondOfDay);

        var load = Load(WithClock(Saved(), 2, writer.WrittenBytes.ToArray()), SessionFixture.Content);

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Equal("loop.clock", load.Result.Section);
        Assert.Contains("calendar", load.Result.Detail);
        Assert.Null(load.Session);
    }

    [Fact]
    public void Load_OfAClockOfTheOldVersion_IsRefused()
    {
        var writer = new CanonicalWriter();
        writer.Write(0L);
        writer.Write(1);

        var load = Load(WithClock(Saved(), 1, writer.WrittenBytes.ToArray()), SessionFixture.Content);

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Equal("loop.clock", load.Result.Section);
    }

    // guardado-y-carga 018: the wait of the water must be shorter than a day of the calendar of the save.
    [Theory]
    [InlineData(1_440)]
    [InlineData(5_000)]
    public void Load_OfASaveWithADelayOfADayOrMore_IsRefused(int delaySteps)
    {
        var save = SessionContinuityTests.SaveFile(
            GameSession.Build(SessionFixture.Request()),
            header => header with { WaterDelaySteps = delaySteps });

        var load = Load(save, SessionFixture.Content);

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Null(load.Session);
    }

    private static void GoesOnAsIfNeverSaved(
        Func<WorldTimeParameters, WorldTimeParameters> inData,
        Func<WorldTimeParameters, WorldTimeParameters>? ofTheSave = null)
    {
        var continuous = GameSession.Build(
            SessionFixture.Request() with { Content = WithTime(ofTheSave ?? (time => time)) });
        SessionFixture.CreateSettlers(continuous, 2);
        SessionFixture.Run(continuous, HalfDay);

        var load = Load(SessionContinuityTests.SaveFile(continuous), WithTime(inData));
        Assert.Null(load.Result.Detail);
        var loaded = load.Session!;

        Assert.Equal(DateOfTheDelivery(continuous), DateOfTheDelivery(loaded));
        SessionFixture.Run(continuous, 2 * HalfDay);
        SessionFixture.Run(loaded, 2 * HalfDay);
        Assert.Equal(DateOfTheDelivery(continuous), DateOfTheDelivery(loaded));
        Assert.Equal(continuous.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    private static PublishedDate DateOfTheDelivery(GameSession session)
    {
        while (session.View.TryTakeNext(out var earlier))
        {
            session.View.Release(earlier);
        }

        session.Deliver();
        Assert.True(session.View.TryTakeNext(out var publication));
        var date = publication.Date;
        session.View.Release(publication);
        return date;
    }

    private static ContentSet WithTime(Func<WorldTimeParameters, WorldTimeParameters> change)
    {
        var tables = SessionFixture.Content.Tables.ToDictionary(table => table.Key, table => table.Value);
        var (name, value) = tables.Single(table => table.Value is IContentTable<WorldTimeParameters>);
        var time = (IContentTable<WorldTimeParameters>)value;
        tables[name] = new ContentTable<WorldTimeParameters>(
            [new ContentEntry<WorldTimeParameters>(time.TextIdOf(0), change(time.Get(0)), "base")]);
        return ContentSet.Create(tables);
    }

    private static byte[] Saved() => SessionContinuityTests.SaveFile(GameSession.Build(SessionFixture.Request()));

    private static byte[] WithClock(byte[] save, int stateVersion, byte[] state)
    {
        var read = SaveFileReader.Read(new MemoryStream(save));
        var file = new MemoryStream();
        SaveFileWriter.Write(file, new SaveFileContent
        {
            Header = read.Header,
            Metadata = read.Metadata,
            StateSections =
            [
                .. read.StateSections.Select(section => section.SystemId == "loop.clock"
                    ? new StateSection(section.SystemId, stateVersion, state)
                    : section),
            ],
            Hash = read.Hash,
        });
        return file.ToArray();
    }

    private static SessionLoadResult Load(byte[] save, ContentSet content) =>
        SessionLoad.Load(
            new MemoryStream(save),
            _ => SessionFixture.Request() with { Content = content },
            new ContentAliasTable([]),
            new EntersWithChangedData());

    // These tests load on purpose with another data/, so the player answers yes to entering.
    private sealed class EntersWithChangedData : ILoadDecisions
    {
        public bool EnterWithModDifferences(ModSetReport report) => false;

        public bool EnterWithChangedData(string savedHash, string currentHash) => true;
    }
}
