using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Settlers.Needs;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>The rules between the values of the needs.</summary>
internal sealed class NeedsRules : ICrossValidator
{
    // Not a design value: the tag whose behaviour is burning, where what a unit gives is data of each fuel.
    private const string FuelTag = "fuel";

    // Not a design value: the activity whose behaviour the code defines as recovering a level.
    private const string SleepActivity = "sleep";

    public string Id => "needs.rules";

    public IReadOnlyList<string> Reads => [NeedsDefinitionValidator.NeedsName, WorldTimeBinding.Name];

    public IReadOnlyList<string> RunsAfter => ["time.step"];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        var data = tables[NeedsDefinitionValidator.NeedsName];
        var report = new FileReport(data.File, data.Document);
        var step = (int)NumberOf(tables[WorldTimeBinding.Name].Document.Root!, "world_step_s");
        var root = data.Document.Root!.AsObject();
        return Objects(root, "needs")
            .Select((need, index) => (need, pointer: $"/needs/{index}"))
            .SelectMany(entry => LethalityErrors(report, entry.need, entry.pointer)
                .Concat(NeedErrors(report, entry.need, entry.pointer, step)))
            .Concat(ActivityErrors(report, root))
            .Concat(DuplicateIds(report, root))
            .Concat(DuplicateFuels(report, root))
            .Concat(WorkdayTimesOnTheStep(report, root, step));
    }

    // Apart from the other rules because a condition has these too.
    private static IEnumerable<ContentError> LethalityErrors(FileReport report, JsonObject need, string pointer)
    {
        if (!IsLethal(need))
        {
            yield break;
        }

        var id = TextOf(need, "id");
        if (!DeprivationDeath.HasCauseOfDeath(id))
        {
            yield return report.At($"{pointer}/lethal", $"need '{id}': it has no cause of death, so it cannot be lethal");
        }
        else if (!IsLevel(need))
        {
            yield return report.At($"{pointer}/lethal", $"need '{id}': it has no level to run out of, so it cannot be lethal");
        }
        else if (!need.ContainsKey("lethal_exhausted_h"))
        {
            yield return report.At($"{pointer}/lethal", $"need '{id}': 'lethal_exhausted_h' is required when 'lethal' is true");
        }
    }

    private static IEnumerable<ContentError> NeedErrors(FileReport report, JsonObject need, string pointer, int step)
    {
        var id = TextOf(need, "id");
        if (!IsLevel(need))
        {
            // The schedule and the simulation would take it for a need to be served.
            if (need.ContainsKey("source"))
            {
                yield return report.At($"{pointer}/source", $"need '{id}': it has no level to give back, so it has no source");
            }

            yield break;
        }

        var shortage = NumberOf(need, "shortage_threshold");
        var urgent = NumberOf(need, "urgent_threshold");
        if (urgent <= shortage)
        {
            yield return report.At($"{pointer}/urgent_threshold", $"need '{id}': 'urgent_threshold' must be greater than 'shortage_threshold'");
        }

        if (NumberOf(need, "service_threshold") < urgent)
        {
            yield return report.At($"{pointer}/service_threshold", $"need '{id}': 'service_threshold' must not be less than 'urgent_threshold'");
        }

        if (need.ContainsKey("points_per_unit") != need.ContainsKey("max_units_per_service"))
        {
            yield return report.At(pointer, $"need '{id}': 'points_per_unit' and 'max_units_per_service' go together");
        }

        if (IsServedByAmount(need["source"]!.AsObject()) && !need.ContainsKey("points_per_unit"))
        {
            yield return report.At(pointer, $"need '{id}': 'points_per_unit' and 'max_units_per_service' are required for a source of water or of a resource");
        }

        foreach (var error in SourceErrors(report, need, pointer, id, step))
        {
            yield return error;
        }
    }

    internal static bool IsLevel(JsonObject need) => TextOf(need, "kind") == "level";

    // A condition may omit 'lethal'; the typing reads the lethal hours only when this holds.
    internal static bool IsLethal(JsonObject need) => need["lethal"]?.GetValue<bool>() == true;

    private static bool IsServedByAmount(JsonObject source) => TextOf(source, "kind") switch
    {
        "water" => true,
        "resource_tag" => !source.ContainsKey("name") || TextOf(source, "name") != FuelTag,
        _ => false,
    };

    private static IEnumerable<ContentError> SourceErrors(FileReport report, JsonObject need, string pointer, string id, int step)
    {
        var source = need["source"]!.AsObject();
        var kind = TextOf(source, "kind");
        if ((kind == "water") == source.ContainsKey("name"))
        {
            yield return report.At($"{pointer}/source", $"need '{id}': a source of kind '{kind}' {(kind == "water" ? "has no" : "needs a")} 'name'");
        }

        if (kind == "activity")
        {
            yield break;
        }

        if (!need.ContainsKey("service_duration_h"))
        {
            yield return report.At(pointer, $"need '{id}': 'service_duration_h' is required for a need that is not served by an activity");
        }
        else if ((NumberOf(need, "service_duration_h") * SecondsPerHour) % step != 0)
        {
            yield return report.At($"{pointer}/service_duration_h", $"need '{id}': 'service_duration_h' must be a multiple of 'world_step_s'");
        }
    }

    // Sleeping is the only activity that recovers a level, and it recovers one: the first declared.
    // A condition with a source has its own error.
    private static IEnumerable<ContentError> ActivityErrors(FileReport report, JsonObject root)
    {
        var served = Objects(root, "needs")
            .Select((need, index) => (Need: need, Id: TextOf(need, "id"), Source: SourceOf(need), Index: index))
            .Where(entry => IsLevel(entry.Need) && entry.Source.Kind == NeedSourceKind.Activity)
            .ToList();

        // A source without a name has its own error.
        var unknown = served
            .Where(entry => entry.Source.Name.Length > 0 && entry.Source.Name != SleepActivity)
            .Select(entry => report.At($"/needs/{entry.Index}/source", $"need '{entry.Id}': the only activity that serves a need is '{SleepActivity}'"));
        var extra = served
            .Skip(1)
            .Select(entry => report.At($"/needs/{entry.Index}/source", $"need '{entry.Id}': only one need can be served by an activity, and '{served[0].Id}' already is"));
        return unknown.Concat(extra);
    }

    private static IEnumerable<ContentError> DuplicateIds(FileReport report, JsonObject root) =>
        Repeated(root, "needs", "id")
            .Select(entry => report.At($"/needs/{entry.Index}/id", $"need '{entry.Id}' is declared more than once"));

    private static IEnumerable<ContentError> DuplicateFuels(FileReport report, JsonObject root) =>
        Repeated(root, "fuels", "resource")
            .Select(entry => report.At($"/fuels/{entry.Index}/resource", $"fuel '{entry.Id}' is declared more than once"));

    private static IEnumerable<(string Id, int Index)> Repeated(JsonObject root, string list, string key) =>
        Objects(root, list)
            .Select((item, index) => (Id: TextOf(item, key), Index: index))
            .GroupBy(entry => entry.Id)
            .SelectMany(group => group.Skip(1));

    private static IEnumerable<ContentError> WorkdayTimesOnTheStep(FileReport report, JsonObject root, int step)
    {
        foreach (var name in new[] { "workday_default_start_time_h", "workday_default_end_time_h" })
        {
            if (SecondOfDay(root[name]!) % step != 0)
            {
                yield return report.At($"/{name}", $"'{name}' must be a multiple of 'world_step_s'");
            }
        }
    }
}
