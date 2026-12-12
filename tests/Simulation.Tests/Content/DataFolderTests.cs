using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The data/ folder of the base game, whole, against its schemas (.claude/rules/data.md).</summary>
public sealed class DataFolderTests
{
    private const string SchemaExtension = ".schema.json";

    // Every binding of the base game: a '.jsonc' of data/ without one makes the load fail. So every table
    // of data/ also has its schema checked for list rules under a root condition (TD-119).
    [Fact]
    public void DataFolder_LoadedWithItsBindings_HasNoErrors()
    {
        var content = LoadBaseGame();

        Assert.NotEmpty(content.Tables);
    }

    [Fact]
    public void DataFolder_Schemas_FollowTheUnitConventions()
    {
        var schemas = Schemas();

        var report = SchemaConventions.Check(schemas);

        Assert.NotEmpty(schemas);
        Assert.Empty(report.Errors);
    }

    [Fact]
    public void DataFolder_Parameters_HaveOneOwnerEach()
    {
        var data = FilesOf("*.jsonc")
            .Select(file => new DataFile(file, Read(Path.ChangeExtension(file.File, SchemaExtension))))
            .ToList();

        var report = ParameterOwnership.Check(Schemas(), data);

        Assert.NotEmpty(data);
        Assert.Empty(report.Errors);
    }

    // The curve is read by width, which the schema cannot ask to be in order.
    [Theory]
    [InlineData("4, \"distance_m\": 10", "1.5, \"distance_m\": 8")]
    [InlineData("4, \"distance_m\": 8", "4, \"distance_m\": 10")]
    public void RoadJunctions_WidthsThatDoNotIncrease_AreRejected(string first, string second)
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-junctions-");
        try
        {
            var data = Path.Combine(folder.FullName, RoadJunctionBinding.DataPath);
            Directory.CreateDirectory(Path.GetDirectoryName(data)!);
            File.Copy(
                Path.Combine(Find(), Path.ChangeExtension(RoadJunctionBinding.DataPath, SchemaExtension)),
                Path.ChangeExtension(data, SchemaExtension));
            File.WriteAllText(
                data,
                $$"""
                {
                  "$schema": "junctions.schema.json",
                  "schema_version": 1,
                  "min_junction_distance_by_width": [{ "width_m": {{first}} }, { "width_m": {{second}} }]
                }
                """);
            var loader = new ContentLoader(folder.FullName, [], [], parameters: [RoadJunctionBinding.Parameters]);

            var error = Assert.Single(Assert.Throws<ContentLoadException>(() => loader.Load()).Errors);

            Assert.Equal(RoadJunctionBinding.DataPath, error.File);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    internal static ContentSet LoadBaseGame() =>
        new ContentLoader(
            Find(), [SubstrateBinding.Table, SpeciesBinding.Table, RoadTypeBinding.Table, RoadSurfaceBinding.Table, .. ResourceCatalogBinding.Tables, ResourceCatalogBinding.ReturnForms, DayBandsBinding.Table], [new ResourceCrossValidator(), new RoadTypeValidator(), new RoadSurfaceValidator(), DayBandsBinding.Validator],
            parameters: [WorldTimeBinding.Parameters, LifecycleDataBindings.Lifecycle, LifecycleDataBindings.Names, NeedsDataBindings.Needs, NeedsDataBindings.Schedule, TextBinding.Parameters, RoadJunctionBinding.Parameters, WaterCoreBinding.Parameters, MapGenerationBinding.Parameters, RoadLimitsBinding.Parameters, RoadMovementBinding.Parameters]).Load();

    /// <summary>The data/ folder of the source tree that contains the build output.</summary>
    internal static string Find()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "TheGrass.sln")))
        {
            root = root.Parent;
        }

        Assert.True(root is not null, $"No TheGrass.sln above {AppContext.BaseDirectory}");
        var data = Path.Combine(root.FullName, "data");
        Assert.True(Directory.Exists(data), $"No data folder at {data}");
        return data;
    }

    private static List<ContentFile> Schemas() => FilesOf("*" + SchemaExtension).ToList();

    private static IEnumerable<ContentFile> FilesOf(string pattern)
    {
        var folder = Find();
        return Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .Select(Read);
    }

    private static ContentFile Read(string relative)
    {
        var text = File.ReadAllText(Path.Combine(Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return new ContentFile(relative, document);
    }
}
