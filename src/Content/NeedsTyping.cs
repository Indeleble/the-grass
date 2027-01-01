using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Needs;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>The binding of the validated documents of the needs and of the schedule to their typed forms.</summary>
internal static class NeedsTyping
{
    public static NeedsDefinition Needs(SourceEntry root, ICollection<ContentError> errors)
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
            read.Number("/shelterless_warmth_factor"),
            read.Number("/shelterless_rest_factor"))
        {
            Burning = new FuelRules(
                read.Number("/max_fuel_per_burn_m3"),
                read.Number("/ash_m3_per_fuel_m3"),
                TextOf(root.Value.AsObject(), "ash_resource"),
                [.. Objects(root.Value, "fuels").Select((fuel, index) => new FuelDefinition(
                    TextOf(fuel, "resource"), read.Number($"/fuels/{index}/warmth_points_per_unit")))]),
            AlertTypes = AlertTypesOf(root.Value["alerts"]!),
        };
    }

    private static NeedAlertTypes AlertTypesOf(JsonNode alerts)
    {
        static NeedAlertType Type(JsonObject alert) => new(
            TextOf(alert, "type"),
            TextOf(alert, "severity") == "critical" ? NeedAlertSeverity.Critical : NeedAlertSeverity.Informative);

        return new NeedAlertTypes(Type(alerts["shortage"]!.AsObject()), Type(alerts["out_of_stock"]!.AsObject()));
    }

    public static ScheduleDefinition Schedule(SourceEntry root, ICollection<ContentError> errors) =>
        new([.. Objects(root.Value, "slots").Select(Slot)]);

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
            NeedsRules.IsLethal(need) ? read.Optional(need, pointer, "lethal_exhausted_h") : null,
            SourceOf(need),
            read.Optional(need, pointer, "service_duration_h") ?? default,
            need["scales_with_age"]?.GetValue<bool>() ?? false,
            read.Optional(need, pointer, "points_per_unit") ?? default,
            read.Optional(need, pointer, "max_units_per_service") ?? default);
    }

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
}
