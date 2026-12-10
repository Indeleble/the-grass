using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Content;

/// <summary>How the values of the needs and of the schedule are read from their documents.</summary>
internal static class NeedsJson
{
    public const string WorkdayMax = "workday_max_h";

    // Universal constants of the clock.
    public const int SecondsPerHour = 3600;
    public const int SecondsPerDay = 24 * SecondsPerHour;

    public static int SecondOfDay(JsonNode node) =>
        WorldTimeBinding.TryParseTimeOfDay(node.GetValue<string>(), out var second)
            ? second
            : throw new UnreachableException("The schema only lets times of the day through.");

    public static IEnumerable<JsonObject> Objects(JsonNode values, string list) =>
        values[list]!.AsArray().Select(item => item!.AsObject());

    public static string TextOf(JsonObject item, string name) => item[name]!.GetValue<string>();

    public static decimal NumberOf(JsonNode values, string name) => values[name]!.GetValue<decimal>();

    public static NeedSource SourceOf(JsonObject need)
    {
        if (need["source"] is not JsonObject source)
        {
            return new NeedSource(NeedSourceKind.None, string.Empty);
        }

        var name = source["name"]?.GetValue<string>() ?? string.Empty;
        return TextOf(source, "kind") switch
        {
            "water" => new NeedSource(NeedSourceKind.Water, name),
            "resource_tag" => new NeedSource(NeedSourceKind.ResourceTag, name),
            "activity" => new NeedSource(NeedSourceKind.Activity, name),
            _ => throw new UnreachableException("The schema only lets the three kinds of source through."),
        };
    }
}
