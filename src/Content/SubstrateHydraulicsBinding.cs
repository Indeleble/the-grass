using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// The restriction of the hydraulic properties of the substrates that no schema can write: with the thickness
/// of the active layer, no substrate may retain less than 5 mm (hydrology F3, W_max).
/// </summary>
public static class SubstrateHydraulicsBinding
{
    private const string Retention = "retention_mm_per_m";
    private const string Thickness = "top_layer_thickness_m";

    // The floor of W_max is a rule of the model (hydrology F3), not a value to balance.
    private const decimal MinRetainedMm = 5;

    public static ICrossValidator Validator => new Rules();

    private sealed class Rules : ICrossValidator
    {
        public string Id => "substrates.hydraulics";

        public IReadOnlyList<string> Reads => [SubstrateBinding.Name, TerraformingBinding.Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            ArgumentNullException.ThrowIfNull(tables);
            var file = tables[SubstrateBinding.Name];
            var thickness = Number(tables[TerraformingBinding.Name].Document.Root!, Thickness);
            var report = new FileReport(file.File, file.Document);
            return file.Document.Root![SubstrateBinding.Name]!.AsArray()
                .Select((substrate, index) => (Substrate: substrate!, Index: index))
                .Where(entry => Number(entry.Substrate, Retention) * thickness < MinRetainedMm)
                .Select(entry => report.At(
                    $"/{SubstrateBinding.Name}/{entry.Index}/{Retention}",
                    $"substrate '{entry.Substrate["id"]!.GetValue<string>()}' retains less than "
                        + $"{Text(MinRetainedMm)} mm: {Retention} * {Thickness} = "
                        + Text(Number(entry.Substrate, Retention) * thickness)));
        }

        private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

        private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
