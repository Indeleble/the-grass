using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>
/// The mark "x-clock": data counted per game day, which the calendar factor does not scale (decision D7,
/// note of 2026-12-12 to ADR-0007).
/// </summary>
public sealed class GameDayClockTests
{
    private const string Clock = "\"x-clock\": \"game_day\"";
    private const string Number = "\"type\": \"number\", \"x-class\": \"natural\"";

    [Theory]
    [InlineData("decay_per_day", "true")]
    [InlineData("drying_days", "false")]
    public void Check_TimeFieldOnTheGameDayClock_Passes(string name, string flow)
    {
        var report = Check($"{{ \"properties\": {{ \"{name}\": {{ {Number}, \"x-flow\": {flow}, {Clock} }} }} }}");

        Assert.Empty(report.Errors);
    }

    [Theory]
    [InlineData("\"world_day\"")]
    [InlineData("\"\"")]
    [InlineData("true")]
    public void Check_UnknownClock_IsAnError(string written)
    {
        var report = Check(
            $"{{ \"properties\": {{ \"term_days\": {{ {Number}, \"x-flow\": false, \"x-clock\": {written} }} }} }}");

        Assert.Equal(["a.schema.json:1 [term_days] 'x-clock' must be 'game_day'"], Texts(report));
    }

    [Fact]
    public void Check_ClockOnAFieldWithoutAUnitOfTime_IsAnError()
    {
        var report = Check($"{{ \"properties\": {{ \"mud_factor\": {{ {Number}, {Clock} }} }} }}");

        Assert.Equal(
            ["a.schema.json:1 [mud_factor] 'x-clock' only applies to a field that ends in a unit of time"],
            Texts(report));
    }

    [Fact]
    public void Check_ClockWithoutFlowMark_StillAsksForIt()
    {
        var report = Check($"{{ \"properties\": {{ \"term_days\": {{ {Number}, {Clock} }} }} }}");

        Assert.Contains("'x-flow' is missing", Assert.Single(report.Errors).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TryRatePerGameDay_MarkedRate_GivesTheExactRatio()
    {
        var converter = Described("{ \"decay_per_day\": 0.05 }", $"\"decay_per_day\": {{ \"x-flow\": true, {Clock} }}");

        Assert.True(converter.TryRatePerGameDay("/decay_per_day", out var rate, out _));

        Assert.Equal(new Ratio(1, 20), rate);
    }

    // A rate per game day read as any other would be scaled by the calendar factor.
    [Fact]
    public void TryRate_FieldOnTheGameDayClock_Throws()
    {
        var converter = Described("{ \"decay_per_day\": 1 }", $"\"decay_per_day\": {{ \"x-flow\": true, {Clock} }}");

        Assert.Throws<ArgumentException>(() => converter.TryRate("/decay_per_day", out _, out _));
    }

    [Fact]
    public void TryRatePerGameDay_FieldWithoutTheClock_Throws()
    {
        var converter = Described("{ \"decay_per_day\": 1 }", "\"decay_per_day\": { \"x-flow\": true }");

        var thrown = Assert.Throws<ArgumentException>(
            () => converter.TryRatePerGameDay("/decay_per_day", out _, out _));

        Assert.Contains("x-clock", thrown.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("drying_days", "2", 2L)]
    [InlineData("mud_drying_days_world", "10", 10L)]
    public void TryGameDays_MarkedDuration_GivesWholeDays(string name, string written, long expected)
    {
        var converter = Described($"{{ \"{name}\": {written} }}", $"\"{name}\": {{ \"x-flow\": false, {Clock} }}");

        Assert.True(converter.TryGameDays($"/{name}", out var days, out _));

        Assert.Equal(expected, days);
    }

    [Fact]
    public void TryGameDays_PartOfADay_FailsWithFileAndKey()
    {
        var converter = Described("{ \"drying_days\": 2.5 }", $"\"drying_days\": {{ \"x-flow\": false, {Clock} }}");

        Assert.False(converter.TryGameDays("/drying_days", out _, out var error));
        Assert.Equal(("a.jsonc", "drying_days"), (error.File, error.Key));
    }

    [Theory]
    [InlineData("\"x-flow\": false")]
    [InlineData("\"x-flow\": true, \"x-clock\": \"game_day\"")]
    public void TryGameDays_FieldThatIsNoDurationOnTheClock_Throws(string marks)
    {
        var converter = Described("{ \"drying_days\": 2 }", $"\"drying_days\": {{ {marks} }}");

        Assert.Throws<ArgumentException>(() => converter.TryGameDays("/drying_days", out _, out _));
    }

    [Theory]
    [InlineData("mud", "mud_drying_days_world")]
    [InlineData("paths", "use_decay_per_day")]
    public void MovementSchema_DataCountedPerGameDay_CarriesTheClock(string block, string name)
    {
        var path = Path.Combine(DataFolderTests.Find(), "logistics/roads/movement.schema.json");
        var field = JsonNode.Parse(File.ReadAllText(path))!["properties"]![block]!["properties"]![name]!;

        Assert.Equal("game_day", (string?)field["x-clock"]);
    }

    private static string[] Texts(ConventionReport report) => [.. report.Errors.Select(error => error.ToString()!)];

    private static ConventionReport Check(string schema) =>
        SchemaConventions.Check([new ContentFile("a.schema.json", Document("a.schema.json", schema))]);

    private static QuantityConverter Described(string data, string properties)
    {
        var document = Document("a.jsonc", data);
        var schema = $"{{ \"properties\": {{ {properties} }} }}";
        document.DescribeWith(new ContentFile("a.schema.json", Document("a.schema.json", schema)));
        return new QuantityConverter("a.jsonc", document);
    }

    private static JsoncDocument Document(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return document;
    }
}
