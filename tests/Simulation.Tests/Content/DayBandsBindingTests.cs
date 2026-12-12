using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Written day bands against their real schema and their cross rules (montaje story 003).</summary>
public sealed class DayBandsBindingTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-bands-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-MON003-1: the values of game/time rule 6 and of its parameter table.
    [Theory]
    [InlineData("night", "22:00", "06:00", "0.06")]
    [InlineData("dawn", "06:00", "07:30", "1")]
    [InlineData("work_morning", "07:30", "12:00", "0.6")]
    [InlineData("midday", "12:00", "13:30", "1")]
    [InlineData("work_afternoon", "13:30", "17:00", "0.6")]
    [InlineData("evening", "17:00", "22:00", "1")]
    public void BaseData_Band_HasTheConfirmedValues(string id, string start, string end, string weight)
    {
        var table = BandsOf(Load(Bands(), Schedule(), Time()));

        var band = table.Get(table.IdOf(id));

        Assert.True(WorldTimeBinding.TryParseTimeOfDay(start, out var startSecond));
        Assert.True(WorldTimeBinding.TryParseTimeOfDay(end, out var endSecond));
        Assert.Equal(new DayBand(startSecond, endSecond, Ratio.ParseDecimal(weight)), band);
    }

    // CA-MON003-2
    [Theory]
    [InlineData("0")]
    [InlineData("0.019")]
    [InlineData("1.001")]
    public void Load_WeightOutOfRange_IsRejectedByName(string weight)
    {
        var bands = Bands();
        Band(bands, "night")["weight"] = JsonNode.Parse(weight);

        AssertRejected(bands, Schedule(), Time(), "weight");
    }

    // CA-MON003-2
    [Theory]
    [InlineData("0.02")]
    [InlineData("1")]
    public void Load_WeightAtItsLimits_IsAccepted(string weight)
    {
        var bands = Bands();
        Band(bands, "night")["weight"] = JsonNode.Parse(weight);

        Assert.NotNull(Load(bands, Schedule(), Time()));
    }

    // CA-MON003-2: half an hour of world time is the shortest band.
    [Theory]
    [InlineData("07:01", false)]
    [InlineData("07:00", true)]
    public void Load_ShortBand_IsAcceptedFromHalfAnHour(string split, bool accepted)
    {
        var bands = Bands();
        Split(bands, "dawn", split, "late_dawn");

        if (accepted)
        {
            Assert.NotNull(Load(bands, Schedule(), Time()));
        }
        else
        {
            AssertRejected(bands, Schedule(), Time(), "'late_dawn'");
        }
    }

    // CA-MON003-2: an interval that starts where it ends is empty, not a whole day.
    [Fact]
    public void Load_EmptyBand_IsRejectedByName()
    {
        var bands = Bands();
        Split(bands, "dawn", "07:30", "empty");

        AssertRejected(bands, Schedule(), Time(), "'empty'");
    }

    // CA-MON003-2
    [Fact]
    public void Load_LimitThatIsNotAMultipleOfTheWorldStep_IsRejectedNamingTheBand()
    {
        var time = Time();
        time["world_step_s"] = 900;
        var bands = Bands();
        Split(bands, "evening", "19:10", "late_evening");

        AssertRejected(bands, Schedule(), time, "'evening'", "world_step_s");
    }

    // CA-MON003-2
    [Theory]
    [InlineData("21:00")]
    [InlineData("22:30")]
    public void Load_BandsThatLeaveAGapOrOverlap_AreRejectedNamingTheBand(string end)
    {
        var bands = Bands();
        Band(bands, "evening")["end_time_h"] = end;

        AssertRejected(bands, Schedule(), Time(), "'evening'");
    }

    // CA-MON003-2: the night may also be written as two bands that meet at midnight.
    [Fact]
    public void Load_BandsThatMeetAtMidnight_AreAccepted()
    {
        var bands = Bands();
        Split(bands, "night", "24:00", "small_hours");
        Band(bands, "small_hours")["start_time_h"] = "00:00";

        Assert.NotNull(Load(bands, Schedule(), Time()));
    }

    // CA-MON003-2
    [Fact]
    public void Load_NoBandOfWeightOne_IsRejected()
    {
        var bands = Bands();
        foreach (var id in new[] { "dawn", "midday", "evening" })
        {
            Band(bands, id)["weight"] = 0.9;
        }

        AssertRejected(bands, Schedule(), Time(), "weight 1");
    }

    // CA-MON003-3
    [Fact]
    public void Load_EndOfWorkOffTheBands_IsRejectedByTheDayBandsFile()
    {
        var schedule = Schedule();
        Slot(schedule, "work_afternoon")["end_time_h"] = "16:00";
        Slot(schedule, "afternoon")["start_time_h"] = "16:00";

        var errors = AssertRejected(Bands(), schedule, Time(), "'work_afternoon'");

        Assert.All(errors, error => Assert.Equal(DayBandsBinding.DataPath, error.File));
    }

    // CA-MON003-3
    [Fact]
    public void Load_StartOfSleepOffTheBands_IsRejectedNamingTheSlot()
    {
        var schedule = Schedule();
        Slot(schedule, "evening")["end_time_h"] = "21:30";
        Slot(schedule, "night")["start_time_h"] = "21:30";

        AssertRejected(Bands(), schedule, Time(), "'night'", "21:30");
    }

    // CA-MON003-3
    [Fact]
    public void Load_EndOfWorkMovedAlongWithTheBands_IsAccepted()
    {
        var schedule = Schedule();
        Slot(schedule, "work_afternoon")["end_time_h"] = "16:00";
        Slot(schedule, "afternoon")["start_time_h"] = "16:00";
        var bands = Bands();
        Band(bands, "work_afternoon")["end_time_h"] = "16:00";
        Band(bands, "evening")["start_time_h"] = "16:00";

        Assert.NotNull(Load(bands, schedule, Time()));
    }

    // CA-MON003-5: presentation data stays out of the content set and of its hash (ADR-0007, Decision 11).
    [Fact]
    public void Load_AnotherWeight_GivesTheSameContentHash()
    {
        var before = Load(Bands(), Schedule(), Time()).Content;
        var bands = Bands();
        Band(bands, "night")["weight"] = 0.5;

        var after = Load(bands, Schedule(), Time()).Content;

        Assert.Equal(before.Hash, after.Hash);
        Assert.False(after.Tables.ContainsKey(DayBandsBinding.Name));
    }

    private static IContentTable<DayBand> BandsOf(LoadedContent loaded) =>
        Assert.IsAssignableFrom<IContentTable<DayBand>>(loaded.Presentation.Tables[DayBandsBinding.Name]);

    private static JsonObject Bands() => Read(DayBandsBinding.DataPath);

    private static JsonObject Schedule() => Read(NeedsDefinitionValidator.ScheduleDataPath);

    private static JsonObject Time() => Read(WorldTimeBinding.DataPath);

    private static JsonObject Read(string relative)
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return document.Root!.AsObject();
    }

    private static JsonObject Band(JsonObject bands, string id) => Entry(bands, DayBandsBinding.Name, id);

    private static JsonObject Slot(JsonObject schedule, string id) => Entry(schedule, "slots", id);

    private static JsonObject Entry(JsonObject data, string list, string id) =>
        data[list]!.AsArray().Select(entry => entry!.AsObject()).Single(entry => (string)entry["id"]! == id);

    // Cuts a band in two at a time, so that the day stays covered.
    private static void Split(JsonObject bands, string id, string at, string secondId)
    {
        var first = Band(bands, id);
        var second = first.DeepClone().AsObject();
        second["id"] = secondId;
        second["start_time_h"] = at;
        first["end_time_h"] = at;
        bands[DayBandsBinding.Name]!.AsArray().Add((JsonNode)second);
    }

    private LoadedContent Load(JsonObject bands, JsonObject schedule, JsonObject time)
    {
        Write(DayBandsBinding.DataPath, bands);
        Write(NeedsDefinitionValidator.NeedsDataPath, Read(NeedsDefinitionValidator.NeedsDataPath));
        Write(NeedsDefinitionValidator.ScheduleDataPath, schedule);
        Write(WorldTimeBinding.DataPath, time);
        return new ContentLoader(
            _folder.FullName, [DayBandsBinding.Table], [DayBandsBinding.Validator],
            parameters: [WorldTimeBinding.Parameters, NeedsDefinitionValidator.Needs, NeedsDefinitionValidator.Schedule])
            .LoadWithMods();
    }

    private IReadOnlyList<ContentError> AssertRejected(
        JsonObject bands, JsonObject schedule, JsonObject time, params string[] mentioned)
    {
        var failure = Assert.Throws<ContentLoadException>(() => Load(bands, schedule, time));

        foreach (var text in mentioned)
        {
            Assert.Contains(failure.Errors, error => (error.Key + " " + error.Reason).Contains(text, StringComparison.Ordinal));
        }

        return failure.Errors;
    }

    // Each data file goes with its schema, as the loader finds them.
    private void Write(string relative, JsonObject data)
    {
        var schema = Path.ChangeExtension(relative, ".schema.json");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_folder.FullName, relative))!);
        File.Copy(Path.Combine(DataFolderTests.Find(), schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(Path.Combine(_folder.FullName, relative), data.ToJsonString());
    }
}
