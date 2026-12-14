using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Game;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 015: the time data of the presentation, loaded and validated at start-up.</summary>
public sealed class TimeSettingsBootstrapTests : IDisposable
{
    private const string TableName = "time_presentation";
    private const string PresentationFile = "game/time/presentation.jsonc";

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-time-");

    public void Dispose() => _copy.Delete(recursive: true);

    // CA-H015-1: the values of «Parámetros» of the specification.
    [Fact]
    public void TheRealData_GivesTheParametersOfTheSpecification()
    {
        var settings = TimeSettingsBootstrap.Settings(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

        Assert.Equal(new Ratio(600, 1), settings.DayRealSeconds);
        Assert.Equal(new Ratio(1, 1), settings.SlotMinRealSeconds);
        Assert.Equal(new Ratio(1, 1), settings.MaxStepRealSeconds);
        Assert.Equal([new(1, 10), new(1, 4), new(1, 1), new(5, 1), new(50, 1)], settings.Speeds);
        Assert.True(settings.AutoPauseByDefault);
        Assert.Equal(2, settings.AutoPauseCooldownDays);
        Assert.Equal(500, settings.ResumeGuardMs);
        Assert.Equal(new Ratio(2, 1), settings.GuardNoticeSeconds);
        Assert.Equal(new Ratio(3, 1), settings.RealSpeedWindowSeconds);
        Assert.Equal(new Ratio(9, 10), settings.RealSpeedShowFraction);
        Assert.Equal(new Ratio(19, 20), settings.RealSpeedHideFraction);
        Assert.Equal(new Ratio(1, 50), settings.BalanceToleranceFraction);
    }

    // CA-H015-2: the slots are the day bands of data/, not a second copy of them.
    [Fact]
    public void TheSlots_AreTheDayBands()
    {
        var settings = TimeSettingsBootstrap.Settings(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

        Assert.Equal(6, settings.Slots.Count);
        Assert.Contains(new DaySlot(22 * 3_600, 6 * 3_600, new Ratio(6, 100)), settings.Slots);
    }

    // CA-H015-1: presentation data, out of the content set and of its hash.
    [Fact]
    public void ThePresentationTable_StaysOutOfTheContentSetAndOfItsHash()
    {
        var real = BaseGameContent.LoadWithPresentation(RepositoryData.Find());
        Rewrite("\"day_real_s\": 600", "\"day_real_s\": 300");

        var changed = BaseGameContent.LoadWithPresentation(_copy.FullName);

        Assert.False(real.Content.Tables.ContainsKey(TableName));
        Assert.True(real.Presentation.Tables.ContainsKey(TableName));
        Assert.Equal(real.Content.Hash, changed.Content.Hash);
        Assert.Equal(new Ratio(300, 1), TimeSettingsBootstrap.Settings(changed).DayRealSeconds);
    }

    // CA-H015-3: every error in one pass, each naming its file and its parameter.
    [Fact]
    public void InvalidValues_FailTheStartUpNamingEveryParameter()
    {
        Rewrite("\"day_real_s\": 600", "\"day_real_s\": 950");
        Rewrite("\"real_speed_hide_frac\": 0.95", "\"real_speed_hide_frac\": 0.91");
        var loaded = BaseGameContent.LoadWithPresentation(_copy.FullName);

        var failure = Assert.Throws<ContentLoadException>(() => TimeSettingsBootstrap.Settings(loaded));

        Assert.All(failure.Errors, error => Assert.Equal(PresentationFile, error.File));
        Assert.Equal(["day_real_s", "real_speed_hide_frac"], failure.Errors.Select(error => error.Key).Order(StringComparer.Ordinal));
    }

    // CA-H015-3: read exactly from the text, so a fourth decimal is seen and refused.
    [Fact]
    public void AFourthDecimal_IsRefused()
    {
        Rewrite("\"guard_notice_s\": 2", "\"guard_notice_s\": 2.0005");
        var loaded = BaseGameContent.LoadWithPresentation(_copy.FullName);

        var failure = Assert.Throws<ContentLoadException>(() => TimeSettingsBootstrap.Settings(loaded));

        var error = Assert.Single(failure.Errors);
        Assert.Equal("guard_notice_s", error.Key);
        Assert.Contains("decimals", error.Reason, StringComparison.Ordinal);
    }

    // CA-H015-4: a fault of the bands names the file they are in.
    [Fact]
    public void AFaultOfTheBands_NamesTheirFile()
    {
        Rewrite("\"day_real_s\": 600", "\"day_real_s\": 60");
        Rewrite("\"slot_min_real_s\": 1", "\"slot_min_real_s\": 5");
        var loaded = BaseGameContent.LoadWithPresentation(_copy.FullName);

        var failure = Assert.Throws<ContentLoadException>(() => TimeSettingsBootstrap.Settings(loaded));

        Assert.Contains(failure.Errors, error => error.File == DayBandsBinding.DataPath && error.Key == DayBandsBinding.Name);
    }

    private void Rewrite(string from, string to)
    {
        if (!_copy.EnumerateFileSystemInfos().Any())
        {
            DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        }

        var path = Path.Combine(_copy.FullName, PresentationFile);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }
}
