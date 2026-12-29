using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>
/// Every substrate has one colour: presentation data reads the simulation's table to check itself. And the curve of
/// the grass goes in increasing h, and a chunk holds a whole number of samples of each field, which its schema cannot
/// write.
/// </summary>
internal sealed class TerrainViewRules : ICrossValidator
{
    private static readonly string[] FieldCellKeys =
        ["road_field_cell_mm", "dug_field_cell_mm", DitchView.FieldCellKey];

    public string Id => "terrain_view.rules";

    public IReadOnlyList<string> Reads => [TerrainViewBinding.Name, SubstrateBinding.Name, WaterCoreBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        var view = tables[TerrainViewBinding.Name];
        var report = new FileReport(view.File, view.Document);
        var pointer = $"/{TerrainViewBinding.Name}/0/{TerrainViewBinding.Colours}";
        var coloured = Objects(Objects(view.Document.Root!, TerrainViewBinding.Name).Single(), TerrainViewBinding.Colours)
            .Select(pair => TextOf(pair, "substrate"))
            .ToLookup(id => id);

        var missing = Objects(tables[SubstrateBinding.Name].Document.Root!, SubstrateBinding.Name)
            .Select(substrate => TextOf(substrate, "id"))
            .Where(id => !coloured.Contains(id))
            .Select(id => report.At(pointer, $"substrate '{id}' has no colour"));
        var repeated = coloured
            .Where(colours => colours.Count() > 1)
            .Select(colours => report.At(pointer, $"substrate '{colours.Key}' has {colours.Count()} colours"));

        return missing
            .Concat(repeated)
            .Concat(UnorderedCurve(view, report))
            .Concat(CutSamples(view, tables[WaterCoreBinding.Name], report));
    }

    // The tiles of a field cover one chunk each, so a sample that does not divide its side cannot be drawn.
    private static IEnumerable<ContentError> CutSamples(ContentFile view, ContentFile core, FileReport report)
    {
        var chunkSideMm = NumberOf(core.Document.Root!, WaterCoreBinding.ChunkSide) * GridResolve.CellSizeMm;
        var entry = Objects(view.Document.Root!, TerrainViewBinding.Name).Single();

        return FieldCellKeys
            .Where(key => chunkSideMm % NumberOf(entry, key) != 0)
            .Select(key => report.At(
                $"/{TerrainViewBinding.Name}/0/{key}",
                $"'{key}' must divide the side of a chunk, {chunkSideMm:0} mm"));
    }

    private static IEnumerable<ContentError> UnorderedCurve(ContentFile view, FileReport report)
    {
        var points = Objects(Objects(view.Document.Root!, TerrainViewBinding.Name).Single(), TerrainViewBinding.GrassCurve)
            .Select(point => NumberOf(point, TerrainViewBinding.CurveH))
            .ToArray();

        return Enumerable.Range(1, System.Math.Max(0, points.Length - 1))
            .Where(i => points[i] <= points[i - 1])
            .Select(i => report.At(
                $"/{TerrainViewBinding.Name}/0/{TerrainViewBinding.GrassCurve}/{i}/{TerrainViewBinding.CurveH}",
                $"'{TerrainViewBinding.CurveH}' must increase from point to point"));
    }
}
