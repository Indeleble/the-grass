using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Settlers.Needs;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Time;

/// <summary>Written data against the real schema of the world time parameters (story 004).</summary>
public sealed class WorldTimeDataTests : IDisposable
{
    private const string Step = "world_step_s";
    private const string MaxSteps = "max_steps_per_s";
    private const string DaysPerSeason = "days_per_season";
    private const string StartTime = "start_time_h";
    private const string SchemaPath = "game/time/time.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-time-");

    public void Dispose() => _folder.Delete(recursive: true);

    // The initial values of game/time (parameters) and ADR-0002 D1.
    [Fact]
    public void BaseData_WorldTime_HasTheApprovedInitialValues()
    {
        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(new WorldTimeParameters(60, 2_400, 15, 6 * 3_600), parameters);
    }

    // CA-RC029-3: the real schema says that the step is a duration.
    [Fact]
    public void BaseData_WorldStep_IsMarkedAsADuration()
    {
        var data = ReadBase(WorldTimeBinding.DataPath);
        data.Document.DescribeWith(ReadBase(SchemaPath));
        var quantities = new QuantityConverter(data.File, data.Document);

        Assert.True(quantities.TryDuration($"/{Step}", out var step, out var error), error?.ToString());

        Assert.Equal(new Duration(60_000), step);
    }

    // CA-RC035-3: a ceiling per second ends in a unit of time, so the schema must say it is a rate.
    [Fact]
    public void BaseData_MaxStepsPerSecond_IsMarkedAsARate()
    {
        var data = ReadBase(WorldTimeBinding.DataPath);
        data.Document.DescribeWith(ReadBase(SchemaPath));
        var quantities = new QuantityConverter(data.File, data.Document);

        Assert.True(quantities.TryRate($"/{MaxSteps}", out var rate, out var error), error?.ToString());

        Assert.Equal(new Ratio(2_400, 1), rate);
    }

    // CA-RC035-1, CA-RC035-2: ADR-0026 R2 and R5.
    [Fact]
    public void Binding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("time", WorldTimeBinding.Name);
        Assert.Equal("game/time/time.jsonc", WorldTimeBinding.DataPath);

        // The id of the step rules is only seen by a validator that must run after them.
        var content = new ContentLoader(
            DataFolderTests.Find(), [SubstrateBinding.Table, SpeciesBinding.Table, RoadTypeBinding.Table, RoadSurfaceBinding.Table, .. ResourceCatalogBinding.Tables, ResourceCatalogBinding.ReturnForms, DayBandsBinding.Table, TimePresentationBinding.Table, TerrainViewBinding.Table, WaterViewBinding.Table, CameraBinding.Table, ControlsBinding.Table, KeyboardLayoutBinding.Table, DrawingToolBinding.Table],
            [new RunsAfterStepRules(), DayBandsBinding.Validator, TerrainViewBinding.Validator, ControlsBinding.Validator, DrawingToolBinding.Validator],
            parameters: [WorldTimeBinding.Parameters, LifecycleDataBindings.Lifecycle, LifecycleDataBindings.Names, NeedsDataBindings.Needs, NeedsDataBindings.Schedule, TextBinding.Parameters, RoadJunctionBinding.Parameters, WaterCoreBinding.Parameters, MapGenerationBinding.Parameters, RoadLimitsBinding.Parameters, RoadMovementBinding.Parameters, TerraformingBinding.Parameters, HydrologyBinding.Parameters]).Load();

        Assert.NotNull(content);
    }

    private sealed class RunsAfterStepRules : ICrossValidator
    {
        public string Id => "test.after_step_rules";

        public IReadOnlyList<string> Reads => [];

        public IReadOnlyList<string> RunsAfter => ["time.step"];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) => [];
    }

    // CA-33
    [Theory]
    [InlineData("9")]
    [InlineData("91")]
    public void Load_DaysPerSeasonOutOfRange_IsRejectedByName(string days)
    {
        AssertRejected(DaysPerSeason, daysPerSeason: days);
    }

    // CA-33
    [Theory]
    [InlineData("10", 10)]
    [InlineData("90", 90)]
    public void Load_DaysPerSeasonAtItsLimits_IsAccepted(string written, int expected)
    {
        Assert.Equal(expected, Load(daysPerSeason: written).DaysPerSeason);
    }

    // CA-34: out of range, or not a time of day at all.
    [Theory]
    [InlineData("\"05:59\"")]
    [InlineData("\"10:01\"")]
    [InlineData("\"00:00\"")]
    [InlineData("\"24:00\"")]
    [InlineData("\"6,5\"")]
    [InlineData("\"6:00\"")]
    [InlineData("\"06:00\\n\"")]
    [InlineData("6")]
    public void Load_StartTimeOutOfRangeOrFormat_IsRejectedByName(string written)
    {
        AssertRejected(StartTime, startTime: written);
    }

    // CA-34
    [Theory]
    [InlineData("\"06:00\"", 21_600)]
    [InlineData("\"10:00\"", 36_000)]
    public void Load_StartTimeAtItsLimits_IsAccepted(string written, int expected)
    {
        Assert.Equal(expected, Load(startTime: written).StartSecondOfDay);
    }

    // CA-34: the start must be a multiple of the world step.
    [Fact]
    public void Load_StartTimeThatIsNotAMultipleOfTheStep_IsRejectedByName()
    {
        var error = AssertRejected(StartTime, step: "1800", startTime: "\"06:15\"");

        Assert.NotNull(error.Line);
    }

    // ADR-0026 R8: the three step rules explain themselves in English, with simple quotes.
    [Fact]
    public void Load_RejectedStepAndStartTime_ExplainThemselvesInEnglish()
    {
        Assert.Equal("must divide 1800 s, and with it also 86400 s", AssertRejected(Step, step: "7").Reason);
        Assert.Equal(
            $"must be a multiple of '{Step}'",
            AssertRejected(StartTime, step: "1800", startTime: "\"06:15\"").Reason);
    }

    // CA-34
    [Fact]
    public void Load_StartTimeThatIsAMultipleOfALongStep_IsAccepted()
    {
        Assert.Equal(23_400, Load(step: "1800", startTime: "\"06:30\"").StartSecondOfDay);
    }

    // CA-B004-1: 128 and 3600 divide a day but not half an hour. A wrong step is one fault: the start
    // time, which does not fit in a step of 7, is not blamed too.
    [Theory]
    [InlineData("-60")]
    [InlineData("0")]
    [InlineData("7")]
    [InlineData("128")]
    [InlineData("3600")]
    [InlineData("60.5")]
    [InlineData("1e30")]
    public void Load_WorldStepThatDoesNotSplitTheDayAndHalfAnHour_IsRejectedByName(string step)
    {
        AssertRejected(Step, step: step);
    }

    // CA-B004-1
    [Theory]
    [InlineData("1", 1)]
    [InlineData("60", 60)]
    [InlineData("60.0", 60)]
    [InlineData("1800", 1_800)]
    public void Load_WorldStepThatSplitsHalfAnHour_IsAccepted(string written, int expected)
    {
        Assert.Equal(expected, Load(step: written, startTime: "\"06:00\"").WorldStepSeconds);
    }

    // CA-B004-1: the upper limit is only that of the type that keeps it.
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2147483648")]
    public void Load_MaxStepsPerSecondOutOfRange_IsRejectedByName(string maxSteps)
    {
        AssertRejected(MaxSteps, maxSteps: maxSteps);
    }

    // CA-B004-1
    [Theory]
    [InlineData("1", 1)]
    [InlineData("2147483647", int.MaxValue)]
    public void Load_MaxStepsPerSecondAtItsLimits_IsAccepted(string written, int expected)
    {
        Assert.Equal(expected, Load(maxSteps: written).MaxStepsPerSecond);
    }

    // Parsing
    [Theory]
    [InlineData("00:00", 0)]
    [InlineData("00:01", 60)]
    [InlineData("06:00", 21_600)]
    [InlineData("23:59", 86_340)]
    [InlineData("24:00", 86_400)]
    public void TryParseTimeOfDay_HoursAndMinutes_GivesSecondsOfWorld(string text, int expected)
    {
        Assert.True(WorldTimeBinding.TryParseTimeOfDay(text, out var seconds));
        Assert.Equal(expected, seconds);
    }

    // Parsing
    [Theory]
    [InlineData("")]
    [InlineData("6:00")]
    [InlineData("24:01")]
    [InlineData("25:00")]
    [InlineData("06:60")]
    [InlineData("06:00:00")]
    [InlineData("06-00")]
    [InlineData("-1:00")]
    [InlineData("+6:00")]
    [InlineData(" 6:00")]
    [InlineData("06:0 ")]
    [InlineData("06:00\n")]
    [InlineData("٠٦:00")]
    public void TryParseTimeOfDay_AnythingElse_IsRejected(string text)
    {
        Assert.False(WorldTimeBinding.TryParseTimeOfDay(text, out _));
    }

    // Data errors go to the list of the validation, all in one pass.
    [Fact]
    public void Load_SeveralWrongValues_ReportsThemTogether()
    {
        var failure = Failure(daysPerSeason: "9", startTime: "\"6,5\"");

        Assert.Equal([DaysPerSeason, StartTime], failure.Errors.Select(error => error.Key).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("30", "2400", "15", "\"06:00\"")]
    [InlineData("60", "2399", "15", "\"06:00\"")]
    [InlineData("60", "2400", "16", "\"06:00\"")]
    [InlineData("60", "2400", "15", "\"06:01\"")]
    public void Load_AnyChangedParameter_GivesAnotherContentHash(
        string step, string maxSteps, string days, string startTime)
    {
        var before = LoadContent("60", "2400", "15", "\"06:00\"").Hash;

        Assert.NotEqual(before, LoadContent(step, maxSteps, days, startTime).Hash);
    }

    private static WorldTimeParameters ParametersOf(ContentSet content)
    {
        var table = Assert.IsAssignableFrom<IContentTable<WorldTimeParameters>>(content.Tables[WorldTimeBinding.Name]);
        return table.Get(table.IdOf(WorldTimeBinding.Name));
    }

    private WorldTimeParameters Load(
        string step = "60", string maxSteps = "2400", string daysPerSeason = "15", string startTime = "\"06:00\"") =>
        ParametersOf(LoadContent(step, maxSteps, daysPerSeason, startTime));

    private ContentLoadException Failure(
        string step = "60", string maxSteps = "2400", string daysPerSeason = "15", string startTime = "\"06:00\"") =>
        Assert.Throws<ContentLoadException>(() => LoadContent(step, maxSteps, daysPerSeason, startTime));

    private ContentError AssertRejected(
        string key,
        string step = "60",
        string maxSteps = "2400",
        string daysPerSeason = "15",
        string startTime = "\"06:00\"")
    {
        var error = Assert.Single(Failure(step, maxSteps, daysPerSeason, startTime).Errors);

        Assert.Equal((WorldTimeBinding.DataPath, key), (error.File, error.Key));
        return error;
    }

    // TD-122: no validator is handed to the loader; the binding brings its own.
    private ContentSet LoadContent(string step, string maxSteps, string daysPerSeason, string startTime)
    {
        var loader = new ContentLoader(_folder.FullName, [], [], parameters: [WorldTimeBinding.Parameters]);
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(SchemaPath))!);
        File.Copy(Path.Combine(DataFolderTests.Find(), SchemaPath), PathOf(SchemaPath), overwrite: true);
        File.WriteAllText(
            PathOf(WorldTimeBinding.DataPath),
            $$"""
            {
              "$schema": "time.schema.json",
              "schema_version": 1,
              "{{Step}}": {{step}},
              "{{MaxSteps}}": {{maxSteps}},
              "{{DaysPerSeason}}": {{daysPerSeason}},
              "{{StartTime}}": {{startTime}}
            }
            """);
        return loader.Load();
    }

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);

    private static ContentFile ReadBase(string relative)
    {
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return new ContentFile(relative, document);
    }
}
