using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>A day band of world time, [start, end), and how much real time its hours take at 1x.</summary>
public sealed record DayBand(int StartSecondOfDay, int EndSecondOfDay, Ratio Weight);

/// <summary>How the day bands are loaded from data/.</summary>
public static class DayBandsBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "day_bands";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/time/day_bands.jsonc";

    private const string Start = "start_time_h";
    private const string End = "end_time_h";
    private const string Weight = "weight";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>
    /// The rules of the bands, also against the default schedule of the needs: presentation data reads the
    /// simulation's to check itself, never the other way round (ADR-0029 D8).
    /// </summary>
    public static ICrossValidator Validator => new Rules();

    private static DayBand Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryFactor($"{entry.EntryPointer}/{Weight}", out var weight, out var error))
        {
            errors.Add(error);
        }

        return new DayBand(SecondOfDay(entry.Value[Start]!), SecondOfDay(entry.Value[End]!), weight);
    }

    private sealed class Rules : ICrossValidator
    {
        public string Id => "day_bands.rules";

        public IReadOnlyList<string> Reads =>
            [Name, WorldTimeBinding.Name, NeedsDefinitionValidator.ScheduleName];

        public IReadOnlyList<string> RunsAfter => ["time.step", "needs.schedule"];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Name];
            var report = new FileReport(data.File, data.Document);
            var step = (int)NumberOf(tables[WorldTimeBinding.Name].Document.Root!, "world_step_s");
            var bands = Objects(data.Document.Root!, Name)
                .Select((band, index) => new Band(band, $"/{Name}/{index}"))
                .ToList();
            return bands.SelectMany(band => band.Errors(report, step))
                .Concat(Coverage(report, bands))
                .Concat(FullWeight(report, bands))
                .Concat(ScheduleLimits(report, bands, tables[NeedsDefinitionValidator.ScheduleName]));
        }

        // The bands run around the clock: each one ends where the next one starts.
        private static IEnumerable<ContentError> Coverage(FileReport report, List<Band> bands)
        {
            var ordered = bands.Where(band => band.Duration > 0).OrderBy(band => band.Start).ToList();
            for (var index = 0; index < ordered.Count; index++)
            {
                var band = ordered[index];
                var next = ordered[(index + 1) % ordered.Count];
                var end = band.Start + band.Duration;
                var nextStart = next.Start + (index + 1 == ordered.Count ? SecondsPerDay : 0);
                if (end != nextStart)
                {
                    var fault = end > nextStart ? "overlaps" : "leaves a gap before";
                    yield return report.At($"{band.Pointer}/{End}", $"band '{band.Id}': {fault} '{next.Id}'");
                }
            }
        }

        private static IEnumerable<ContentError> FullWeight(FileReport report, List<Band> bands)
        {
            if (bands.All(band => band.Weight != 1m))
            {
                yield return report.At($"/{Name}", "there must be at least one band of weight 1");
            }
        }

        // Only sleep and work: the other slots may start and end inside a band.
        private static IEnumerable<ContentError> ScheduleLimits(FileReport report, List<Band> bands, ContentFile schedule)
        {
            var limits = bands.SelectMany(band => new[] { band.Start, band.End }).ToHashSet();
            return Objects(schedule.Document.Root!, "slots")
                .Where(slot => TextOf(slot, "activity") is "sleep" or "work")
                .SelectMany(slot => new[] { Start, End }
                    .Where(name => !limits.Contains(SecondOfDay(slot[name]!) % SecondsPerDay))
                    .Select(name => report.At(
                        $"/{Name}",
                        $"slot '{TextOf(slot, "id")}' of the default schedule: its '{name}' {TextOf(slot, name)} is not a limit of a day band")));
        }
    }

    private sealed class Band(JsonObject values, string pointer)
    {
        public string Pointer { get; } = pointer;

        public string Id { get; } = TextOf(values, "id");

        public int Start { get; } = SecondOfDay(values[DayBandsBinding.Start]!) % SecondsPerDay;

        public int End { get; } = SecondOfDay(values[DayBandsBinding.End]!) % SecondsPerDay;

        public decimal Weight { get; } = NumberOf(values, DayBandsBinding.Weight);

        // As written, so that 00:00 to 24:00 is a whole day and a time to itself is nothing.
        public int Duration { get; } = Length(
            SecondOfDay(values[DayBandsBinding.Start]!), SecondOfDay(values[DayBandsBinding.End]!));

        public IEnumerable<ContentError> Errors(FileReport report, int step)
        {
            // The shortest band of game/time is half an hour of world: a rule of the format, not balance.
            if (Duration < Calendar.SecondsPerHalfHour)
            {
                yield return report.At(
                    $"{Pointer}/{DayBandsBinding.End}", $"band '{Id}': it must last at least half an hour");
            }

            foreach (var (name, second) in new[] { (DayBandsBinding.Start, Start), (DayBandsBinding.End, End) })
            {
                if (second % step != 0)
                {
                    yield return report.At(
                        $"{Pointer}/{name}", $"band '{Id}': '{name}' must be a multiple of 'world_step_s'");
                }
            }
        }

        private static int Length(int start, int end) =>
            end >= start ? end - start : end + SecondsPerDay - start;
    }
}
