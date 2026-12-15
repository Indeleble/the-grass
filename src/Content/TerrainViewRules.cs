using System.Collections.Generic;
using System.Linq;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>Every substrate has a colour: presentation data reads the simulation's table to check itself.</summary>
internal sealed class TerrainViewRules : ICrossValidator
{
    public string Id => "terrain_view.rules";

    public IReadOnlyList<string> Reads => [TerrainViewBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        var view = tables[TerrainViewBinding.Name];
        var report = new FileReport(view.File, view.Document);
        var coloured = Objects(Objects(view.Document.Root!, TerrainViewBinding.Name).Single(), TerrainViewBinding.Colours)
            .Select(pair => TextOf(pair, "substrate"))
            .ToHashSet();

        return Objects(tables[SubstrateBinding.Name].Document.Root!, SubstrateBinding.Name)
            .Select(substrate => TextOf(substrate, "id"))
            .Where(id => !coloured.Contains(id))
            .Select(id => report.At(
                $"/{TerrainViewBinding.Name}/0/{TerrainViewBinding.Colours}", $"substrate '{id}' has no colour"));
    }
}
