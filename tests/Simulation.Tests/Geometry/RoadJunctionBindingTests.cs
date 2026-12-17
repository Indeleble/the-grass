using System;
using System.Globalization;
using System.IO;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

/// <summary>How the junction curve of data/ is quantised and what its errors point at.</summary>
public sealed class RoadJunctionBindingTests
{
    private const string SchemaExtension = ".schema.json";

    // GeoRound is the one rounding of the geometry (ADR-0016 D2); Content has to agree with it.
    [Theory]
    [InlineData("0.0015")]
    [InlineData("1.0005")]
    [InlineData("1.0015")]
    [InlineData("2.0025")]
    public void Widths_HalfAMillimetre_RoundAwayFromZeroAsGeoRound(string widthM)
    {
        var expected = GeoRound.ToInt32((double)(decimal.Parse(widthM, CultureInfo.InvariantCulture) * 1_000));

        var curve = Load($$"""{ "width_m": {{widthM}}, "distance_m": 8 }""");

        Assert.Equal(expected, curve.Points[0].WidthMm);
    }

    // The schema of data/ forbids negative distances, so the negative half is read through a
    // copy of it that allows them.
    [Theory]
    [InlineData("-0.0005", -1)]
    [InlineData("-0.0015", -2)]
    [InlineData("1.0005", 1_001)]
    public void Distances_HalfAMillimetre_RoundAwayFromZero(string distanceM, int expectedMm)
    {
        var curve = Load(
            $$"""{ "width_m": 1.5, "distance_m": {{distanceM}} }""",
            schema => schema.Replace("\"minimum\": 0,", "\"minimum\": -1,", StringComparison.Ordinal));

        Assert.Equal(expectedMm, curve.Points[0].DistanceMm);
    }

    [Theory]
    [InlineData("min_junction_distance_by_width.1.width_m", "4", "1.5", "6")]
    [InlineData("min_junction_distance_by_width.2.width_m", "1.5", "4", "4")]
    public void Widths_ThatDoNotIncrease_NameTheWidthOfThatPoint(
        string expectedKey, string first, string second, string third)
    {
        var exception = Assert.Throws<ContentLoadException>(() => Load(
            $$"""
            { "width_m": {{first}}, "distance_m": 8 },
            { "width_m": {{second}}, "distance_m": 9 },
            { "width_m": {{third}}, "distance_m": 10 }
            """));

        Assert.Equal(expectedKey, Assert.Single(exception.Errors).Key);
    }

    // The values of data/ have no halves, so the rounding rule must not move them.
    [Fact]
    public void DataOfTheBaseGame_KeepsItsMillimetres()
    {
        var curve = CompoundJunctionTests.Limits().MinDistance;

        Assert.Equal(
            [new JunctionDistancePoint(1_500, 8_000), new JunctionDistancePoint(4_000, 10_000)],
            curve.Points);
    }

    private static JunctionDistanceCurve Load(string points, Func<string, string>? editSchema = null)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-junctions-");
        try
        {
            var data = Path.Combine(folder.FullName, RoadJunctionBinding.DataPath);
            Directory.CreateDirectory(Path.GetDirectoryName(data)!);
            var schema = File.ReadAllText(Path.Combine(
                DataFolderTests.Find(), Path.ChangeExtension(RoadJunctionBinding.DataPath, SchemaExtension)));
            File.WriteAllText(Path.ChangeExtension(data, SchemaExtension), editSchema?.Invoke(schema) ?? schema);
            File.WriteAllText(
                data,
                $$"""
                {
                  "$schema": "junctions.schema.json",
                  "schema_version": 1,
                  "min_junction_distance_by_width": [{{points}}],
                  {{DataFolderTests.JunctionLimitsBesidesTheCurve}}
                }
                """);
            var content = new ContentLoader(folder.FullName, [], [], parameters: [RoadJunctionBinding.Parameters])
                .Load();
            var table = (IContentTable<RoadJunctionParameters>)content.Tables[RoadJunctionBinding.Name];

            return table.Get(table.IdOf(RoadJunctionBinding.Name)).MinDistance;
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
