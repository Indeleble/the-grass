using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Content;

/// <summary>How the needs and the default schedule are loaded from data/, and the rules between their values.</summary>
public static class NeedsDefinitionValidator
{
    /// <summary>The name of the needs in the content set, and of their only entry.</summary>
    public const string NeedsName = "needs";

    /// <summary>The data file of the needs, relative to the content folder.</summary>
    public const string NeedsDataPath = "settlers/needs/needs.jsonc";

    /// <summary>The name of the schedule in the content set, and of its only entry.</summary>
    public const string ScheduleName = "needs_schedule";

    /// <summary>The data file of the schedule, relative to the content folder.</summary>
    public const string ScheduleDataPath = "settlers/needs/schedule.jsonc";

    private const string WorkdayMax = "workday_max_h";

    // Universal constants of the clock.
    private const int SecondsPerHour = 3600;
    private const int SecondsPerDay = 24 * SecondsPerHour;

    /// <summary>The needs and the parameters of the schedule that are not slots.</summary>
    public static ParameterBinding Needs =>
        ParameterBinding.Of(NeedsName, NeedsDataPath, new SchemaMigrations(1), NeedsTyping.Typed)
            .CheckedBy(new NeedsRules());

    /// <param name="timeBandLimitsSeconds">The limits of the day bands of world time, in seconds of the day.</param>
    /// <returns>The default schedule, checked against the needs and against those limits.</returns>
    public static ParameterBinding Schedule(IReadOnlyList<int> timeBandLimitsSeconds)
    {
        ArgumentNullException.ThrowIfNull(timeBandLimitsSeconds);
        return ParameterBinding.Of(ScheduleName, ScheduleDataPath, new SchemaMigrations(1), ScheduleTyping.Typed)
            .CheckedBy(new ScheduleRules(timeBandLimitsSeconds));
    }

    /// <returns>The error of a configured workday of this many hours of work; null if it is accepted.</returns>
    public static ContentError? CheckWorkdayHours(NeedsDefinition needs, Ratio hours)
    {
        ArgumentNullException.ThrowIfNull(needs);
        return hours > Ratio.ParseDecimal("0") && hours <= needs.WorkdayMaxHours
            ? null
            : new ContentError(
                NeedsDataPath,
                null,
                WorkdayMax,
                $"a workday of {hours.Numerator / (decimal)hours.Denominator} h of work must be above 0 and at most '{WorkdayMax}'");
    }

    private static int SecondOfDay(JsonNode node) =>
        WorldTimeBinding.TryParseTimeOfDay(node.GetValue<string>(), out var second)
            ? second
            : throw new UnreachableException("The schema only lets times of the day through.");

    private static IEnumerable<JsonObject> Objects(JsonNode values, string list) =>
        values[list]!.AsArray().Select(item => item!.AsObject());

    private static string TextOf(JsonObject item, string name) => item[name]!.GetValue<string>();

    private static decimal NumberOf(JsonNode values, string name) => values[name]!.GetValue<decimal>();

    private static NeedSource SourceOf(JsonObject need)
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

    // The numbers are read exact; a number that is not one has been rejected by the schema before.
    private sealed class Reader(SourceEntry root, ICollection<ContentError> errors)
    {
        public Ratio Number(string pointer)
        {
            if (root.Quantities.TryFactor(pointer, out var value, out var error))
            {
                return value;
            }

            errors.Add(error);
            return default;
        }

        public Ratio? Optional(JsonObject item, string pointer, string name) =>
            item.ContainsKey(name) ? Number($"{pointer}/{name}") : null;
    }

    private static class NeedsTyping
    {
        public static NeedsDefinition Typed(SourceEntry root, ICollection<ContentError> errors)
        {
            var read = new Reader(root, errors);
            var needs = Objects(root.Value, "needs").Select((need, index) => Need(need, index, read)).ToList();
            return new NeedsDefinition(
                needs,
                read.Number("/initial_level"),
                read.Number("/rest_recovery_per_h"),
                read.Number($"/{WorkdayMax}"),
                SecondOfDay(root.Value["workday_default_start_time_h"]!),
                SecondOfDay(root.Value["workday_default_end_time_h"]!),
                read.Number("/meal_fraction_before_break"),
                read.Number("/child_consumption_factor"),
                read.Number("/comfort_temperature_c"),
                read.Number("/warmth_wear_per_degree_h"),
                read.Number("/shelterless_warmth_factor"));
        }

        private static NeedDefinition Need(JsonObject need, int index, Reader read)
        {
            var pointer = $"/needs/{index}";
            var isLevel = TextOf(need, "kind") == "level";
            Ratio Level(string name) => isLevel ? read.Number($"{pointer}/{name}") : default;
            return new NeedDefinition(
                index,
                TextOf(need, "id"),
                isLevel ? NeedKind.Level : NeedKind.Condition,
                Level("wear_per_h"),
                Level("service_threshold"),
                Level("urgent_threshold"),
                Level("shortage_threshold"),
                Level("shortage_factor"),
                read.Optional(need, pointer, "lethal_exhausted_h"),
                SourceOf(need),
                read.Optional(need, pointer, "service_duration_h") ?? default,
                need["scales_with_age"]?.GetValue<bool>() ?? false);
        }
    }

    private static class ScheduleTyping
    {
        public static ScheduleDefinition Typed(SourceEntry root, ICollection<ContentError> errors) =>
            new([.. Objects(root.Value, "slots").Select(Slot)]);

        private static ScheduleSlot Slot(JsonObject slot) => new(
            TextOf(slot, "id"),
            SecondOfDay(slot["start_time_h"]!),
            SecondOfDay(slot["end_time_h"]!),
            TextOf(slot, "activity") switch
            {
                "sleep" => SlotActivity.Sleep,
                "service" => SlotActivity.Service,
                "work" => SlotActivity.Work,
                "free" => SlotActivity.Free,
                _ => throw new UnreachableException("The schema only lets the four activities through."),
            },
            [.. slot["covers"]!.AsArray().Select(need => need!.GetValue<string>())]);
    }

    private sealed class NeedsRules : ICrossValidator
    {
        public string Id => "needs.rules";

        public IReadOnlyList<string> Reads => [NeedsName, WorldTimeBinding.Name];

        public IReadOnlyList<string> RunsAfter => ["time.step"];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[NeedsName];
            var report = new FileReport(data.File, data.Document);
            var step = (int)NumberOf(tables[WorldTimeBinding.Name].Document.Root!, "world_step_s");
            var root = data.Document.Root!.AsObject();
            return Objects(root, "needs")
                .Select((need, index) => (need, pointer: $"/needs/{index}"))
                .SelectMany(entry => NeedErrors(report, entry.need, entry.pointer, step))
                .Concat(DuplicateIds(report, root))
                .Concat(WorkdayTimesOnTheStep(report, root, step));
        }

        private static IEnumerable<ContentError> NeedErrors(FileReport report, JsonObject need, string pointer, int step)
        {
            if (TextOf(need, "kind") != "level")
            {
                yield break;
            }

            var id = TextOf(need, "id");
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

            if (need["lethal"]!.GetValue<bool>() && !need.ContainsKey("lethal_exhausted_h"))
            {
                yield return report.At($"{pointer}/lethal", $"need '{id}': 'lethal_exhausted_h' is required when 'lethal' is true");
            }

            foreach (var error in SourceErrors(report, need, pointer, id, step))
            {
                yield return error;
            }
        }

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

        private static IEnumerable<ContentError> DuplicateIds(FileReport report, JsonObject root) =>
            Objects(root, "needs")
                .Select((need, index) => (id: TextOf(need, "id"), index))
                .GroupBy(entry => entry.id)
                .SelectMany(group => group.Skip(1))
                .Select(entry => report.At($"/needs/{entry.index}/id", $"need '{entry.id}' is declared more than once"));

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

    private sealed class ScheduleRules(IReadOnlyList<int> bandLimits) : ICrossValidator
    {
        public string Id => "needs.schedule";

        public IReadOnlyList<string> Reads => [NeedsName, ScheduleName, WorldTimeBinding.Name];

        public IReadOnlyList<string> RunsAfter => ["time.step", "needs.rules"];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var needs = tables[NeedsName].Document.Root!.AsObject();
            var data = tables[ScheduleName];
            var step = (int)NumberOf(tables[WorldTimeBinding.Name].Document.Root!, "world_step_s");
            var report = new FileReport(data.File, data.Document);
            var slots = Objects(data.Document.Root!, "slots")
                .Select((slot, index) => new Slot(slot, $"/slots/{index}"))
                .ToList();
            return slots.SelectMany(slot => slot.Errors(report, needs, step, bandLimits))
                .Concat(Coverage(report, slots))
                .Concat(Sleep(report, slots, needs))
                .Concat(DefaultWorkday(tables[NeedsName], needs, slots));
        }

        private static IEnumerable<ContentError> Coverage(FileReport report, List<Slot> slots)
        {
            var ordered = slots.Where(slot => slot.Duration > 0).OrderBy(slot => slot.Start).ToList();
            for (var index = 0; index < ordered.Count; index++)
            {
                var slot = ordered[index];
                var next = ordered[(index + 1) % ordered.Count];
                var nextStart = next.Start + (index + 1 == ordered.Count ? SecondsPerDay : 0);
                if (slot.Start + slot.Duration != nextStart)
                {
                    var reason = slot.Start + slot.Duration > nextStart
                        ? $"slot '{slot.Id}': overlaps '{next.Id}'"
                        : $"slot '{slot.Id}': leaves a gap before '{next.Id}'";
                    yield return report.At($"{slot.Pointer}/end_time_h", reason);
                }
            }
        }

        // Sleeping must give back what the rest of the day wears: recovery * sleep >= wear * (24 - sleep).
        private static IEnumerable<ContentError> Sleep(FileReport report, List<Slot> slots, JsonObject needs)
        {
            var sleeping = slots.Where(slot => slot.Activity == "sleep").ToList();
            if (sleeping.Count == 0)
            {
                yield return report.At("/slots", "there must be at least one slot of activity 'sleep'");
                yield break;
            }

            var rest = Objects(needs, "needs").FirstOrDefault(need => SourceOf(need).Kind == NeedSourceKind.Activity);
            var hours = sleeping.Sum(slot => slot.Duration) / (decimal)SecondsPerHour;
            if (rest is not null && NumberOf(needs, "rest_recovery_per_h") * hours < NumberOf(rest, "wear_per_h") * (24 - hours))
            {
                yield return report.At(
                    $"{sleeping[0].Pointer}/start_time_h",
                    $"slot '{sleeping[0].Id}': {hours} h of sleep do not sustain rest ('rest_recovery_per_h' times the sleep must be at least 'wear_per_h' of '{TextOf(rest, "id")}' times the rest of the day)");
            }
        }

        // The hours of work of the default workday: its interval less the meal slot between two work slots.
        private static IEnumerable<ContentError> DefaultWorkday(ContentFile needsFile, JsonObject needs, List<Slot> slots)
        {
            var start = SecondOfDay(needs["workday_default_start_time_h"]!);
            var end = SecondOfDay(needs["workday_default_end_time_h"]!);
            var interval = (end - start + SecondsPerDay) % SecondsPerDay;
            var mealBreak = slots
                .Where(slot => slot.Activity == "service" && slots.Any(work => work.IsWork && work.End == slot.Start)
                    && slots.Any(work => work.IsWork && work.Start == slot.End))
                .Sum(slot => slot.Duration);
            var hours = (interval - mealBreak) / (decimal)SecondsPerHour;
            if (hours <= 0 || hours > NumberOf(needs, WorkdayMax))
            {
                yield return new FileReport(needsFile.File, needsFile.Document).At(
                    "/workday_default_end_time_h",
                    $"the default workday has {hours} h of work: it must be above 0 and at most '{WorkdayMax}'");
            }
        }
    }

    private sealed class Slot(JsonObject values, string pointer)
    {
        public string Pointer { get; } = pointer;

        public string Id { get; } = TextOf(values, "id");

        public string Activity { get; } = TextOf(values, "activity");

        public int Start { get; } = SecondOfDay(values["start_time_h"]!);

        public int End { get; } = SecondOfDay(values["end_time_h"]!) % SecondsPerDay;

        public bool IsWork => Activity == "work";

        // The slots run around the clock, so one that ends before it starts crosses midnight.
        public int Duration => (End - Start + SecondsPerDay) % SecondsPerDay;

        public IEnumerable<ContentError> Errors(FileReport report, JsonObject needs, int step, IReadOnlyList<int> bandLimits)
        {
            if (Duration == 0)
            {
                yield return report.At(Pointer, $"slot '{Id}': its end must differ from its start");
            }

            foreach (var name in new[] { "start_time_h", "end_time_h" })
            {
                var second = SecondOfDay(values[name]!) % SecondsPerDay;
                var error = Limit(report, name, second, step, bandLimits);
                if (error is not null)
                {
                    yield return error;
                }
            }

            foreach (var error in UnknownNeeds(report, needs))
            {
                yield return error;
            }
        }

        private ContentError? Limit(FileReport report, string name, int second, int step, IReadOnlyList<int> bandLimits)
        {
            if (second % step != 0)
            {
                return report.At($"{Pointer}/{name}", $"slot '{Id}': '{name}' must be a multiple of 'world_step_s'");
            }

            return (Activity is "sleep" or "work") && !bandLimits.Select(limit => limit % SecondsPerDay).Contains(second)
                ? report.At($"{Pointer}/{name}", $"slot '{Id}': '{name}' must be a limit of a day band of world time")
                : null;
        }

        private IEnumerable<ContentError> UnknownNeeds(FileReport report, JsonObject needs)
        {
            var known = Objects(needs, "needs")
                .Where(need => TextOf(need, "kind") == "level")
                .Select(need => TextOf(need, "id"))
                .ToList();
            return values["covers"]!.AsArray()
                .Select((need, index) => (id: need!.GetValue<string>(), index))
                .Where(entry => !known.Contains(entry.id))
                .Select(entry => report.At(
                    $"{Pointer}/covers/{entry.index}", $"slot '{Id}': covers '{entry.id}', which is not a need with a level"));
        }
    }
}
