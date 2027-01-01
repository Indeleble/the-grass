using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>The needs data against its schema and its rules (story necesidades-001: CA-01, CA-26, CA-28, CA-98).</summary>
public sealed class NeedsDefinitionTests : IDisposable
{
    private const int SecondsPerHour = 3600;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-needs-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_Needs_AreFourWithALevelAndTheShelterCondition()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName).Needs;

        Assert.Equal(["water", "food", "rest", "warmth", "shelter"], needs.Select(need => need.TextId));
        Assert.Equal([0, 1, 2, 3, 4], needs.Select(need => need.Id));
        Assert.Equal(
            [NeedKind.Level, NeedKind.Level, NeedKind.Level, NeedKind.Level, NeedKind.Condition],
            needs.Select(need => need.Kind));
    }

    [Fact]
    public void BaseData_Sources_AreWaterTheTagsOfFoodAndFuelAndSleep()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName).Needs;

        Assert.Equal(
            [
                new NeedSource(NeedSourceKind.Water, string.Empty),
                new NeedSource(NeedSourceKind.ResourceTag, "food_item"),
                new NeedSource(NeedSourceKind.Activity, "sleep"),
                new NeedSource(NeedSourceKind.ResourceTag, "fuel"),
                new NeedSource(NeedSourceKind.None, string.Empty),
            ],
            needs.Select(need => need.Source));
    }

    [Fact]
    public void BaseData_Schedule_HasTheEightSlotsOfRule5()
    {
        var slots = Typed<ScheduleDefinition>(LoadBase(), NeedsDefinitionValidator.ScheduleName).Slots;

        Assert.Equal(
            ["night", "morning", "work_morning", "midday", "work_afternoon", "afternoon", "dinner", "evening"],
            slots.Select(slot => slot.TextId));
        Assert.Equal(
            [SlotActivity.Sleep, SlotActivity.Service, SlotActivity.Work, SlotActivity.Service, SlotActivity.Work,
                SlotActivity.Free, SlotActivity.Service, SlotActivity.Free],
            slots.Select(slot => slot.Activity));
        Assert.Equal(22 * SecondsPerHour, slots[0].StartSecond);
        Assert.Equal(6 * SecondsPerHour, slots[0].EndSecond);
        Assert.Equal(["water", "food"], slots[3].Covers);
    }

    [Fact]
    public void BaseData_WorkdayParameters_HaveTheirProposedValues()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName);

        Assert.Equal(Ratio.ParseDecimal("10"), needs.WorkdayMaxHours);
        Assert.Equal(9 * SecondsPerHour, needs.WorkdayDefaultStartSecond);
        Assert.Equal((18 * SecondsPerHour) + (SecondsPerHour / 2), needs.WorkdayDefaultEndSecond);
        Assert.Equal(Ratio.ParseDecimal("0.5625"), needs.MealFractionBeforeBreak);
    }

    [Fact]
    public void BaseData_ChildConsumption_HalvesWaterAndFoodOnly()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName);

        Assert.Equal(Ratio.ParseDecimal("0.5"), needs.ChildConsumptionFactor);
        Assert.Equal([true, true, false, false, false], needs.Needs.Select(need => need.ScalesWithAge));
    }

    [Fact]
    public void BaseData_Warmth_HasTheProposedComfortWearAndOpenAirFactor()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName);

        Assert.Equal(Ratio.ParseDecimal("10"), needs.ComfortTemperatureCelsius);
        Assert.Equal(Ratio.ParseDecimal("0.6"), needs.WarmthWearPerDegreeHour);
        Assert.Equal(Ratio.ParseDecimal("1.5"), needs.ShelterlessWarmthFactor);
    }

    // Story necesidades-006: the natural values of F2, without the calendar factor (CA-96).
    [Fact]
    public void BaseData_Service_HasTheNaturalPointsAndCapsOfWaterAndFoodOnly()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName).Needs;

        Assert.Equal(
            [Number("32"), Number("32"), default, default, default],
            needs.Select(need => need.PointsPerUnit));
        Assert.Equal(
            [Number("1.5"), Number("1"), default, default, default],
            needs.Select(need => need.MaxUnitsPerService));
    }

    [Fact]
    public void BaseData_Rest_RecoversAtSixTenthsWithoutAPlaceToLive()
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName);

        Assert.Equal(Number("0.6"), needs.ShelterlessRestFactor);
    }

    [Theory]
    [InlineData("points_per_unit")]
    [InlineData("max_units_per_service")]
    public void Load_PointsOrCapOfAServiceAlone_IsRejectedNamingTheNeed(string removed)
    {
        var needs = Needs();
        NeedAt(needs, "food").Remove(removed);

        AssertRejected(needs, Schedule(), "'food'", removed);
    }

    // TD-281: without both, it would load and then fail when served.
    [Theory]
    [InlineData("water")]
    [InlineData("food")]
    public void Load_ASourceServedByAmountWithoutPointsNorCap_IsRejectedNamingTheNeed(string id)
    {
        var needs = Needs();
        NeedAt(needs, id).Remove("points_per_unit");
        NeedAt(needs, id).Remove("max_units_per_service");

        AssertRejected(needs, Schedule(), $"'{id}'", "points_per_unit");
    }

    // Story necesidades-007: the natural values of F2 and F5.
    [Fact]
    public void BaseData_Burning_HasTheCapTheAshAndThePointsOfFirewood()
    {
        var burning = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName).Burning;

        Assert.Equal(Number("0.01"), burning.MaxFuelPerBurn);
        Assert.Equal(Number("0.02"), burning.AshPerFuelVolume);
        Assert.Equal("ash", burning.AshResourceId);
        Assert.Equal([new FuelDefinition("firewood", Number("6000"))], burning.Fuels);
    }

    [Fact]
    public void Load_FuelDeclaredTwice_IsRejectedNamingIt()
    {
        var needs = Needs();
        var fuels = needs["fuels"]?.AsArray();
        Assert.NotNull(fuels);
        fuels.Add(fuels[0]!.DeepClone());

        AssertRejected(needs, Schedule(), "'firewood'");
    }

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    [Fact]
    public void BaseData_ChildhoodEnd_IsNotCopiedIntoNeeds()
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), NeedsDefinitionValidator.NeedsDataPath));

        Assert.DoesNotContain("childhood_end", text, StringComparison.Ordinal);
    }

    [Fact]
    public void BaseData_WorkdayMaxHours_HasASingleOwnerInData()
    {
        var owners = Directory
            .EnumerateFiles(DataFolderTests.Find(), "*.jsonc", SearchOption.AllDirectories)
            .Count(path => File.ReadAllText(path).Contains("\"workday_max_h\"", StringComparison.Ordinal));

        Assert.Equal(1, owners);
    }

    [Fact]
    public void Load_TwiceTheSameData_GivesTheSameContentHash()
    {
        Assert.Equal(LoadBase().Hash, LoadBase().Hash);
    }

    [Fact]
    public void Load_ScheduleWithTwentyThreeHoursCovered_IsRejectedNamingTheSlot()
    {
        var schedule = Schedule();
        Slot(schedule, "evening")["end_time_h"] = "21:00";

        AssertRejected(Needs(), schedule, "'evening'");
    }

    [Fact]
    public void Load_SlotsThatOverlap_AreRejectedNamingTheSlot()
    {
        var schedule = Schedule();
        Slot(schedule, "evening")["end_time_h"] = "22:30";

        AssertRejected(Needs(), schedule, "'evening'");
    }

    [Fact]
    public void Load_ScheduleWithoutSleep_IsRejected()
    {
        var schedule = Schedule();
        Slot(schedule, "night")["activity"] = "free";

        AssertRejected(Needs(), schedule, "sleep");
    }

    [Fact]
    public void Load_SlotThatCoversANeedThatDoesNotExist_IsRejectedNamingBoth()
    {
        var schedule = Schedule();
        Slot(schedule, "morning")["covers"] = new JsonArray("water", "thirst");

        AssertRejected(Needs(), schedule, "'morning'", "'thirst'");
    }

    [Fact]
    public void Load_LimitThatIsNotAMultipleOfTheWorldStep_IsRejectedNamingTheSlot()
    {
        var time = Time();
        time["world_step_s"] = 900;
        var schedule = Schedule();
        Slot(schedule, "morning")["end_time_h"] = "07:20";
        Slot(schedule, "work_morning")["start_time_h"] = "07:20";

        AssertRejected(Needs(), schedule, time, "'morning'", "world_step_s");
    }

    [Theory]
    [InlineData(4, 0, false)]
    [InlineData(5, 49, false)]
    [InlineData(5, 50, true)]
    [InlineData(7, 0, true)]
    public void Load_SleepOfThisLength_IsAcceptedOnlyIfItSustainsRest(int hours, int minutes, bool accepted)
    {
        var schedule = Schedule();
        var start = TimeSpan.FromHours(6) - new TimeSpan(hours, minutes, 0);
        var written = start < TimeSpan.Zero ? start + TimeSpan.FromHours(24) : start;
        var text = $"{(int)written.TotalHours:00}:{written.Minutes:00}";
        Slot(schedule, "night")["start_time_h"] = text;
        Slot(schedule, "evening")["end_time_h"] = text;

        if (accepted)
        {
            Assert.NotNull(Load(Needs(), schedule, Time()));
        }
        else
        {
            AssertRejected(Needs(), schedule, Time(), "'night'", "rest");
        }
    }

    [Fact]
    public void Load_UrgentThresholdNotAboveShortage_IsRejectedNamingTheNeed()
    {
        var needs = Needs();
        NeedAt(needs, "water")["urgent_threshold"] = 15;

        AssertRejected(needs, Schedule(), "'water'", "urgent_threshold");
    }

    [Fact]
    public void Load_ServiceDurationNotAlignedToTheWorldStep_IsRejectedNamingTheNeed()
    {
        var needs = Needs();
        NeedAt(needs, "water")["service_duration_h"] = 0.0201;

        AssertRejected(needs, Schedule(), "'water'", "service_duration_h");
    }

    [Fact]
    public void Load_LethalNeedWithoutHours_IsRejectedNamingTheNeed()
    {
        var needs = Needs();
        NeedAt(needs, "food").Remove("lethal_exhausted_h");

        AssertRejected(needs, Schedule(), "'food'", "lethal_exhausted_h");
    }

    // CA-H018-1: a mod turns the lethality off by patching 'lethal' alone.
    [Fact]
    public void Load_ANeedThatIsNotLethalButHasLethalHours_HasNoneAndKillsNobody()
    {
        var needs = Needs();
        NeedAt(needs, "food")["lethal"] = false;

        var loaded = Typed<NeedsDefinition>(Load(needs, Schedule(), Time()), NeedsDefinitionValidator.NeedsName);

        var food = loaded.Needs.Single(need => need.TextId == "food");
        Assert.Null(food.LethalExhaustedHours);
        var death = new DeprivationDeath(loaded, new Ratio(1, 1));
        var levels = loaded.Needs.Select(need => need.TextId == "food" ? default : loaded.InitialLevel).ToArray();
        var sink = new NoCommands();
        for (var hour = 0; hour < 193; hour++)
        {
            death.Run(new SettlerId(1), levels, sink);
        }

        Assert.False(death.IsDying(new SettlerId(1)));
    }

    // CA-H018-2: a condition is checked too, although its other rules are those of a level.
    [Theory]
    [InlineData("rest")]
    [InlineData("shelter")]
    public void Load_ALethalNeedWithoutACauseOfDeath_IsRejectedWithItsLineAndId(string id)
    {
        var needs = Needs();
        NeedAt(needs, id)["lethal"] = true;
        NeedAt(needs, id)["lethal_exhausted_h"] = 10;

        var failure = Assert.Throws<ContentLoadException>(() => Load(needs, Schedule(), Time()));

        var error = Assert.Single(failure.Errors);
        Assert.Contains($"'{id}'", error.Reason, StringComparison.Ordinal);
        Assert.Contains("cause of death", error.Reason, StringComparison.Ordinal);
        Assert.NotNull(error.Line);
    }

    // It has no level to run out of, whatever its id.
    [Fact]
    public void Load_AConditionThatIsLethal_IsRejectedNamingTheNeed()
    {
        var needs = Needs();
        NeedAt(needs, "water")["kind"] = "condition";

        AssertRejected(needs, Schedule(), "'water'", "cannot be lethal");
    }

    // Only sleeping recovers a level: any other activity would leave the need at 0 for ever.
    [Fact]
    public void Load_ANeedServedByAnActivityOtherThanSleep_IsRejectedWithItsLineAndId()
    {
        var needs = Needs();
        NeedAt(needs, "rest")["source"]!["name"] = "play";

        var failure = Assert.Throws<ContentLoadException>(() => Load(needs, Schedule(), Time()));

        var error = Assert.Single(failure.Errors);
        Assert.Contains("'rest'", error.Reason, StringComparison.Ordinal);
        Assert.Contains("'sleep'", error.Reason, StringComparison.Ordinal);
        Assert.NotNull(error.Line);
    }

    // Sleeping recovers a single need; a second one would never come back up.
    [Fact]
    public void Load_ASecondNeedServedBySleeping_IsRejectedWithItsLineAndId()
    {
        var needs = Needs();
        var leisure = NeedAt(needs, "rest").DeepClone().AsObject();
        leisure["id"] = "leisure";
        needs["needs"]!.AsArray().Add(leisure);

        var failure = Assert.Throws<ContentLoadException>(() => Load(needs, Schedule(), Time()));

        var error = Assert.Single(failure.Errors);
        Assert.Contains("'leisure'", error.Reason, StringComparison.Ordinal);
        Assert.Contains("only one", error.Reason, StringComparison.Ordinal);
        Assert.NotNull(error.Line);
    }

    // A condition is not served: declared before or after rest, its source must not be taken for one.
    [Theory]
    [InlineData("water", null, true)]
    [InlineData("resource_tag", "fuel", true)]
    [InlineData("activity", "sleep", true)]
    [InlineData("activity", "sleep", false)]
    [InlineData("activity", null, true)]
    [InlineData("activity", null, false)]
    public void Load_AConditionWithASource_IsRejectedWithItsLineAndId(string kind, string? name, bool beforeRest)
    {
        var needs = Needs();
        var list = needs["needs"]!.AsArray();
        var condition = new JsonObject { ["id"] = "leisure", ["kind"] = "condition", ["source"] = Source(kind, name) };
        list.Insert(beforeRest ? 0 : list.Count, condition);

        var failure = Assert.Throws<ContentLoadException>(() => Load(needs, Schedule(), Time()));

        var error = Assert.Single(failure.Errors);
        Assert.Contains("'leisure'", error.Reason, StringComparison.Ordinal);
        Assert.Contains("no source", error.Reason, StringComparison.Ordinal);
        Assert.NotNull(error.Line);
    }

    // Whatever a mod declares, the load accepts it or explains it: it never breaks.
    [Fact]
    public void Load_EveryCombinationOfKindAndSource_LoadsOrGivesContentErrors()
    {
        var broken = new List<string>();
        foreach (var (description, needs) in EveryDeclarationOfANeed())
        {
            var failure = Record.Exception(() => Load(needs, Schedule(), Time()));
            if (failure is not null and not ContentLoadException)
            {
                broken.Add($"{description}: {failure.GetType().Name}");
            }
        }

        Assert.Empty(broken);
    }

    private static readonly string[] Kinds = ["level", "condition"];
    private static readonly string?[] SourceKinds = [null, "water", "resource_tag", "activity"];
    private static readonly string?[] SourceNames = [null, "sleep", "food_item", "fuel", "play"];
    private static readonly bool[] WithOrWithoutLevelValues = [true, false];
    private static readonly string[] Places = ["first", "last", "instead of rest"];

    // A mod adds a need before or after the others, or turns 'rest' into something else.
    private static IEnumerable<(string Description, JsonObject Needs)> EveryDeclarationOfANeed() =>
        from kind in Kinds
        from source in SourceKinds
        from name in SourceNames
        from hasLevelValues in WithOrWithoutLevelValues
        from place in Places
        select ($"{kind}, source {source}/{name}, level values {hasLevelValues}, {place}",
            WithDeclaration(kind, source is null ? null : Source(source, name), hasLevelValues, place));

    private static JsonObject WithDeclaration(string kind, JsonObject? source, bool hasLevelValues, string place)
    {
        var needs = Needs();
        var list = needs["needs"]!.AsArray();
        var rest = NeedAt(needs, "rest");
        var need = hasLevelValues ? rest.DeepClone().AsObject() : new JsonObject();
        need["id"] = "leisure";
        need["kind"] = kind;
        need.Remove("source");
        if (source is not null)
        {
            need["source"] = source;
        }

        if (place == "instead of rest")
        {
            need["id"] = "rest";
            list[list.IndexOf(rest)] = need;
        }
        else
        {
            list.Insert(place == "first" ? 0 : list.Count, need);
        }

        return needs;
    }

    private static JsonObject Source(string kind, string? name)
    {
        var source = new JsonObject { ["kind"] = kind };
        if (name is not null)
        {
            source["name"] = name;
        }

        return source;
    }

    [Fact]
    public void Load_DefaultWorkdayLongerThanTheMaximum_IsRejectedNamingTheParameter()
    {
        var needs = Needs();
        needs["workday_default_end_time_h"] = "21:30";

        AssertRejected(needs, Schedule(), "workday_max_h");
    }

    [Theory]
    [InlineData("8", true)]
    [InlineData("10", true)]
    [InlineData("10.1", false)]
    [InlineData("0", false)]
    public void CheckWorkdayHours_AgainstTheMaximum_AcceptsUpToIt(string hours, bool accepted)
    {
        var needs = Typed<NeedsDefinition>(LoadBase(), NeedsDefinitionValidator.NeedsName);

        var error = NeedsDefinitionValidator.CheckWorkdayHours(needs, Ratio.ParseDecimal(hours));

        Assert.Equal(accepted, error is null);
        Assert.True(accepted || error!.Key.Contains("workday_max_h", StringComparison.Ordinal), error?.ToString());
    }

    private sealed class NoCommands : ICommandSink
    {
        public CommandTicket Emit<TCommand>(in TCommand command)
            where TCommand : struct => default;
    }

    private static T Typed<T>(ContentSet content, string name) =>
        Assert.IsAssignableFrom<IContentTable<T>>(content.Tables[name]).Get(0);

    private ContentSet LoadBase() => Load(Needs(), Schedule(), Time());

    private static JsonObject Needs() => Read(NeedsDefinitionValidator.NeedsDataPath);

    private static JsonObject Schedule() => Read(NeedsDefinitionValidator.ScheduleDataPath);

    private static JsonObject Time() => Read(WorldTimeBinding.DataPath);

    private static JsonObject Read(string relative)
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return document.Root!.AsObject();
    }

    private static JsonObject Slot(JsonObject schedule, string id) =>
        schedule["slots"]!.AsArray().Select(slot => slot!.AsObject()).Single(slot => (string)slot["id"]! == id);

    private static JsonObject NeedAt(JsonObject needs, string id) =>
        needs["needs"]!.AsArray().Select(need => need!.AsObject()).Single(need => (string)need["id"]! == id);

    private ContentSet Load(JsonObject needs, JsonObject schedule, JsonObject time)
    {
        Write(NeedsDefinitionValidator.NeedsDataPath, needs);
        Write(NeedsDefinitionValidator.ScheduleDataPath, schedule);
        Write(WorldTimeBinding.DataPath, time);
        return new ContentLoader(
            _folder.FullName, [], [],
            parameters:
            [
                WorldTimeBinding.Parameters, NeedsDataBindings.Needs, NeedsDataBindings.Schedule,
            ]).Load();
    }

    private void AssertRejected(JsonObject needs, JsonObject schedule, params string[] mentioned) =>
        AssertRejected(needs, schedule, Time(), mentioned);

    private void AssertRejected(JsonObject needs, JsonObject schedule, JsonObject time, params string[] mentioned)
    {
        var failure = Assert.Throws<ContentLoadException>(() => Load(needs, schedule, time));

        foreach (var text in mentioned)
        {
            Assert.Contains(failure.Errors, error => (error.Key + " " + error.Reason).Contains(text, StringComparison.Ordinal));
        }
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
