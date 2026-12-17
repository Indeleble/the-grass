using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;
using WorldDate = TheGrass.Presentation.Text.WorldDate;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story herramientas-de-trazado 027a: what the clock on screen shows, and its texts.</summary>
public sealed class ClockReadoutTests
{
    private const int DaysPerSeason = 15;
    private const int StepsPerDay = 86_400 / StepSeconds;

    // CA-H027a-1: before any step is published, the date at step 0.
    [Fact]
    public void BeforeAnyStepIsPublished_TheDateIsTheOneAtStepZero()
    {
        var rig = new ClockRig();

        Assert.Equal(Date(1, "spring", 1, 6, 0), rig.Clock.Readout.Date);
    }

    // CA-H027a-1: midnight and the change of season.
    [Theory]
    [InlineData("23:58", 1, 1, "spring", 1, 23, 59)]
    [InlineData("23:58", 2, 1, "spring", 2, 0, 0)]
    [InlineData("0:00", (DaysPerSeason * StepsPerDay) - 1, 1, "spring", 15, 23, 59)]
    [InlineData("0:00", DaysPerSeason * StepsPerDay, 1, "summer", 1, 0, 0)]
    [InlineData("0:00", 2 * DaysPerSeason * StepsPerDay, 1, "autumn", 1, 0, 0)]
    [InlineData("0:00", 3 * DaysPerSeason * StepsPerDay, 1, "winter", 1, 0, 0)]
    [InlineData("0:00", 4 * DaysPerSeason * StepsPerDay, 2, "spring", 1, 0, 0)]
    public void TheDateIsTheOneOfTheCalendarAtTheLastStepPublished(
        string start, long step, int year, string season, int day, int hour, int minute)
    {
        var time = new ManualTime();
        var runner = new LateRunner();
        var planner = new StepPlanner(Proposed(), StepSeconds);
        planner.FinishSettling();
        var clock = new StepClock(planner, runner, time, new Calendar(StepSeconds, DaysPerSeason, SecondOfDay(start)));

        // A result for a step the clock holds no stretch for is published at once.
        runner.Finish(step);
        Assert.Equal(step, Assert.Single(clock.Frame()).Step);

        Assert.Equal(Date(year, season, day, hour, minute), clock.Readout.Date);
    }

    // CA-H027a-2: an authorized step whose stretch has not ended does not move the date.
    [Fact]
    public void AStepAuthorizedButNotPublished_DoesNotMoveTheDate()
    {
        var rig = new ClockRig();
        rig.Resume();
        rig.Frame();
        Assert.NotEmpty(rig.Runner.Run);
        Assert.Empty(rig.Published);

        Assert.Equal(Date(1, "spring", 1, 6, 0), rig.Clock.Readout.Date);

        rig.FrameAt(TimeSpan.FromSeconds(5));
        Assert.NotEmpty(rig.Published);
        var last = rig.Published[^1];
        Assert.Equal(Date(1, "spring", 1, 6 + (int)(last / 60), (int)(last % 60)), rig.Clock.Readout.Date);
    }

    // CA-H027a-3: the state shown is the one asked for, in the very frame of the key.
    [Fact]
    public void APauseAskedWithAStepInProgress_ReadsAsPausedInThatFrame()
    {
        var rig = new ClockRig();
        rig.Resume();
        rig.Frame();

        rig.Frame(new TimeInput(TimeAction.Pause));

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
        Assert.True(rig.Clock.Readout.IsPaused);
    }

    [Fact]
    public void AnAutomaticPause_ReadsAsPaused()
    {
        var rig = new ClockRig();
        rig.Runner.Alerts[1] = ["x"];
        rig.Resume();
        for (var frame = 0; frame < 600 && rig.Planner.Effective.Run != TimeRunState.AutoPaused; frame++)
        {
            rig.Frame();
        }

        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);
        Assert.True(rig.Clock.Readout.IsPaused);
    }

    [Fact]
    public void BeforeTheGameIsResumed_ItReadsAsPaused() => Assert.True(new ClockRig().Clock.Readout.IsPaused);

    [Theory]
    [InlineData(0, "0.1")]
    [InlineData(1, "0.25")]
    [InlineData(OneTimes, "1")]
    [InlineData(FiveTimes, "5")]
    [InlineData(FiftyTimes, "50")]
    public void Running_ReadsTheSpeedChosen(int speed, string expected)
    {
        var rig = new ClockRig();

        rig.Resume(speed);

        Assert.False(rig.Clock.Readout.IsPaused);
        Assert.Equal(Number(expected), rig.Clock.Readout.Speed);
    }

    [Fact]
    public void ASpeedChosenWithAStepInProgress_IsReadInThatFrame()
    {
        var rig = new ClockRig();
        rig.Resume();
        rig.Frame();

        rig.Frame(new TimeInput(TimeAction.ChooseSpeed, FiveTimes));

        Assert.Equal(Number("5"), rig.Clock.Readout.Speed);
    }

    // CA-H027a-3, through the clock of the game, which takes what was asked in its next frame.
    [Fact]
    public void TheGameClock_GivesTheReadoutOfItsLastFrame()
    {
        var planner = new StepPlanner(Proposed(), StepSeconds);
        planner.FinishSettling();
        var steps = new StepClock(planner, new FakeRunner(), new ManualTime(), new Calendar(StepSeconds, DaysPerSeason, 6 * 3_600));
        using var clock = new GameClock(steps, new Lifetime(), () => { });

        clock.ChooseSpeed(FiveTimes);
        clock.Frame();

        Assert.Equal(new ClockReadout(Date(1, "spring", 1, 6, 0), false, Number("5")), clock.Readout);
    }

    // CA-H027a-5: equal while minute, state and speed stay; reading allocates nothing.
    [Fact]
    public void TwoReadingsWithoutAChange_AreEqual()
    {
        var rig = new ClockRig();
        rig.Resume();
        var first = rig.Clock.Readout;

        rig.Frame();

        Assert.Equal(first, rig.Clock.Readout);
    }

    [Fact]
    public void Reading_AllocatesNothing()
    {
        var rig = new ClockRig();
        rig.Resume();
        _ = rig.Clock.Readout;

        var before = GC.GetAllocatedBytesForCurrentThread();
        var readout = rig.Clock.Readout;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.False(readout.IsPaused);
        Assert.Equal(0, allocated);
    }

    // CA-H027a-4: with the real PO files; a missing key shows '[[key]]' and leaves a diagnostic.
    [Theory]
    [InlineData("en", "spring", "Day 12, Spring · 14:05")]
    [InlineData("en", "summer", "Day 12, Summer · 14:05")]
    [InlineData("en", "autumn", "Day 12, Autumn · 14:05")]
    [InlineData("en", "winter", "Day 12, Winter · 14:05")]
    [InlineData("es", "spring", "Día 12, Primavera · 14:05")]
    [InlineData("es", "summer", "Día 12, Verano · 14:05")]
    [InlineData("es", "autumn", "Día 12, Otoño · 14:05")]
    [InlineData("es", "winter", "Día 12, Invierno · 14:05")]
    public void TheDateText_ComesFromThePoFilesOfTheLanguage(string language, string season, string expected)
    {
        var catalogue = RealCatalogue(language);
        var readout = new ClockReadout(Date(1, season, 12, 14, 5), false, Number("1"));

        Assert.Equal(expected, readout.DateText(new WorldDateFormatter(catalogue)));
        Assert.Empty(catalogue.Diagnostics);
    }

    [Theory]
    [InlineData("en", true, "1", "Paused")]
    [InlineData("es", true, "1", "En pausa")]
    [InlineData("en", false, "0.1", "0.1x")]
    [InlineData("en", false, "0.25", "0.25x")]
    // Spanish declares the decimal point too (idioma-y-textos, rule 9).
    [InlineData("es", false, "0.1", "0.1x")]
    [InlineData("es", false, "0.25", "0.25x")]
    [InlineData("en", false, "1", "1x")]
    [InlineData("es", false, "5", "5x")]
    [InlineData("es", false, "50", "50x")]
    public void TheStateText_ComesFromThePoFilesOfTheLanguage(string language, bool paused, string speed, string expected)
    {
        var catalogue = RealCatalogue(language);
        var readout = new ClockReadout(Date(1, "spring", 1, 6, 0), paused, Number(speed));

        Assert.Equal(expected, readout.StateText(catalogue));
        Assert.Empty(catalogue.Diagnostics);
    }

    // The separator is the one the language declares: neither the code nor the pattern fixes it.
    [Fact]
    public void TheSpeedText_UsesTheDecimalSeparatorOfTheLanguage()
    {
        var translated = LocaleData.Base().Translated;
        var metadata = new LanguageMetadataValidator(LocaleData.Origin).Validate(translated);
        var catalogue = new TextCatalogue(
            translated,
            [.. metadata.Languages.Select(language => language with { DecimalSeparator = ',', GroupSeparator = '.' })]);
        catalogue.SelectLanguage("es");

        Assert.Equal("0,25x", new ClockReadout(Date(1, "spring", 1, 6, 0), false, Number("0.25")).StateText(catalogue));
    }

    [Theory]
    [InlineData("en", "Day 12, Spring", "Year 3")]
    [InlineData("es", "Día 12, Primavera", "Año 3")]
    public void TheOtherKeysOfTheCalendarFormatter_AreInThePoFiles(string language, string shortDate, string year)
    {
        var catalogue = RealCatalogue(language);
        var formatter = new WorldDateFormatter(catalogue);
        var date = Date(3, "spring", 12, 14, 5);

        Assert.Equal(shortDate, formatter.ShortDate(date));
        Assert.Equal(year, formatter.Year(date));
        Assert.Empty(catalogue.Diagnostics);
    }

    private static WorldDate Date(int year, string season, int day, int hour, int minute) =>
        new(year, new SeasonId(season), day, hour, minute);

    private static TextCatalogue RealCatalogue(string language)
    {
        var translated = LocaleData.Base().Translated;
        var metadata = new LanguageMetadataValidator(LocaleData.Origin).Validate(translated);
        var catalogue = new TextCatalogue(translated, [.. metadata.Languages]);
        catalogue.SelectLanguage(language);
        return catalogue;
    }

    private sealed class Lifetime : IDisposable
    {
        public void Dispose()
        {
        }
    }

    /// <summary>A runner that hands over the result of a step it was never asked for.</summary>
    private sealed class LateRunner : ISimulationRunner
    {
        private readonly Queue<StepResult> _results = [];

        public void Finish(long step) => _results.Enqueue(new(step, false, false, null));

        public void Authorize(long upToStep)
        {
        }

        public void RevokeNotStarted()
        {
        }

        public bool TryTakeResult(out StepResult result) => _results.TryDequeue(out result);

        public ulong HashState() => 0;

        public T RunBetweenSteps<T>(Func<T> action) => action();
    }
}
