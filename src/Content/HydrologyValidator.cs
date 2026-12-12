using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// The restrictions of the hydrology data that no schema can write (CA-24 and CA-33). Those that need the
/// storms of climate or the channel gradient of generation are not checked yet.
/// </summary>
public sealed class HydrologyValidator : ICrossValidator
{
    private const string StableDays = "stable_settlement_days";
    private const string MaxDays = "max_settlement_days";
    private const string Hysteresis = "flood_hysteresis_m";
    private const string Margin = "flood_margin_m";
    private const string PeakDays = "flood_peak_days";

    private static readonly string[] Inflows =
    [
        "spring_inflow_m3_per_s", "summer_inflow_m3_per_s", "autumn_inflow_m3_per_s", "winter_inflow_m3_per_s",
    ];

    public string Id => "hydrology.restrictions";

    public IReadOnlyList<string> Reads => [HydrologyBinding.Name, WorldTimeBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var file = tables[HydrologyBinding.Name];
        var values = file.Document.Root!;
        var daysPerSeason = Number(tables[WorldTimeBinding.Name].Document.Root!, "days_per_season");
        var report = new FileReport(file.File, file.Document);
        return Broken(values, daysPerSeason)
            .Select(broken => report.At(JsonPointerText.Child(string.Empty, broken.Key), broken.Reason));
    }

    private static IEnumerable<(string Key, string Reason)> Broken(JsonNode values, decimal daysPerSeason)
    {
        if (Inflows.All(key => Number(values, key) == 0))
        {
            yield return (Inflows[0], $"some season must have inflow: {string.Join(", ", Inflows)} are all 0");
        }

        if (Number(values, StableDays) >= Number(values, MaxDays))
        {
            yield return (StableDays, MustBeBelow(values, StableDays, MaxDays));
        }

        if (Number(values, Hysteresis) >= Number(values, Margin))
        {
            yield return (Hysteresis, MustBeBelow(values, Hysteresis, Margin));
        }

        // The peak never starts on the first day of the season (rule 3).
        if (Number(values, PeakDays) > daysPerSeason - 1)
        {
            yield return (PeakDays, $"{PeakDays} = {Text(Number(values, PeakDays))} must leave the first day of a "
                + $"season of {Text(daysPerSeason)} days");
        }
    }

    private static string MustBeBelow(JsonNode values, string key, string limit) =>
        $"{key} = {Text(Number(values, key))} must be below {limit} = {Text(Number(values, limit))}";

    private static decimal Number(JsonNode node, string key) => node[key]!.GetValue<decimal>();

    private static string Text(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
