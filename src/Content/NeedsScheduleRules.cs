using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Settlers.Needs;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>An interval [start, start + duration) of the day, written at a pointer of its file.</summary>
internal readonly record struct DaySpan(string Id, string Pointer, int Start, int Duration);

/// <summary>What the schedule of the needs and the day bands share: both cover the day exactly once.</summary>
internal static class DayCoverage
{
    /// <returns>A fault for each interval that does not end where the next one starts, around the clock.</returns>
    public static IEnumerable<ContentError> Errors(FileReport report, string noun, IEnumerable<DaySpan> spans)
    {
        var ordered = spans.Where(span => span.Duration > 0).OrderBy(span => span.Start).ToList();
        for (var index = 0; index < ordered.Count; index++)
        {
            var span = ordered[index];
            var next = ordered[(index + 1) % ordered.Count];
            var end = span.Start + span.Duration;
            var nextStart = next.Start + (index + 1 == ordered.Count ? SecondsPerDay : 0);
            if (end != nextStart)
            {
                var fault = end > nextStart ? "overlaps" : "leaves a gap before";
                yield return report.At($"{span.Pointer}/end_time_h", $"{noun} '{span.Id}': {fault} '{next.Id}'");
            }
        }
    }
}

/// <summary>
/// The rules of the default schedule against the needs. That its sleep and work fall on limits of the day
/// bands is checked by the bands, which are presentation data (<see cref="DayBandsBinding.Validator"/>).
/// </summary>
internal sealed class NeedsScheduleRules : ICrossValidator
{
    public string Id => "needs.schedule";

    public IReadOnlyList<string> Reads =>
        [NeedsDefinitionValidator.NeedsName, NeedsDefinitionValidator.ScheduleName, WorldTimeBinding.Name];

    public IReadOnlyList<string> RunsAfter => ["time.step", "needs.rules"];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        var needs = tables[NeedsDefinitionValidator.NeedsName].Document.Root!.AsObject();
        var data = tables[NeedsDefinitionValidator.ScheduleName];
        var step = (int)NumberOf(tables[WorldTimeBinding.Name].Document.Root!, "world_step_s");
        var report = new FileReport(data.File, data.Document);
        var slots = Objects(data.Document.Root!, "slots")
            .Select((slot, index) => new Slot(slot, $"/slots/{index}"))
            .ToList();
        return slots.SelectMany(slot => slot.Errors(report, needs, step))
            .Concat(DayCoverage.Errors(report, "slot", slots.Select(slot => slot.Span)))
            .Concat(Sleep(report, slots, needs))
            .Concat(DefaultWorkday(tables[NeedsDefinitionValidator.NeedsName], needs, slots));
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

        // Only a level wears: a condition with a source is rejected by the rules of the needs.
        var rest = Objects(needs, "needs")
            .FirstOrDefault(need => NeedsRules.IsLevel(need) && SourceOf(need).Kind == NeedSourceKind.Activity);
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

    private sealed class Slot(JsonObject values, string pointer)
    {
        public string Pointer { get; } = pointer;

        public string Id { get; } = TextOf(values, "id");

        public string Activity { get; } = TextOf(values, "activity");

        public int Start { get; } = SecondOfDay(values["start_time_h"]!);

        public int End { get; } = SecondOfDay(values["end_time_h"]!) % SecondsPerDay;

        public bool IsWork => Activity == "work";

        public DaySpan Span => new(Id, Pointer, Start, Duration);

        // The slots run around the clock, so one that ends before it starts crosses midnight.
        public int Duration => (End - Start + SecondsPerDay) % SecondsPerDay;

        public IEnumerable<ContentError> Errors(FileReport report, JsonObject needs, int step)
        {
            if (Duration == 0)
            {
                yield return report.At(Pointer, $"slot '{Id}': its end must differ from its start");
            }

            foreach (var name in new[] { "start_time_h", "end_time_h" })
            {
                var second = SecondOfDay(values[name]!) % SecondsPerDay;
                if (second % step != 0)
                {
                    yield return report.At($"{Pointer}/{name}", $"slot '{Id}': '{name}' must be a multiple of 'world_step_s'");
                }
            }

            foreach (var error in UnknownNeeds(report, needs))
            {
                yield return error;
            }
        }

        private IEnumerable<ContentError> UnknownNeeds(FileReport report, JsonObject needs)
        {
            var known = Objects(needs, "needs")
                .Where(NeedsRules.IsLevel)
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
