using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>An action of the player; one with a button on screen needs no key.</summary>
public sealed record ControlAction(string Id, bool HasButton);

/// <summary>A set of actions that act together, at one level of rule 15.</summary>
public sealed record ControlContext(string Id, int Level);

/// <summary>The contexts that are active together at one time.</summary>
public sealed record ControlProfile(string Id, IReadOnlyList<string> Contexts);

/// <summary>
/// One assignment. The modifiers are 'ctrl' and 'shift', and the gesture is 'press', 'hold', 'click', 'drag',
/// 'double_click' or 'wheel': the presentation turns the names into its own types.
/// </summary>
public sealed record ControlBinding(
    string Action, string Context, string Input, IReadOnlyList<string> Modifiers, string Gesture);

/// <summary>The default controls as the data says them; the presentation converts and validates them.</summary>
public sealed record ControlsData(
    IReadOnlyList<string> Inputs,
    IReadOnlyList<ControlContext> Contexts,
    IReadOnlyList<ControlProfile> Profiles,
    IReadOnlyList<ControlAction> Actions,
    IReadOnlyList<ControlBinding> Bindings,
    decimal DragThresholdPx,
    decimal DoubleClickIntervalS);

/// <summary>How the default controls are loaded from data/.</summary>
public static class ControlsBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "controls";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/controls/controls.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    private const string DefaultGesture = "press";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>The check that every binding names an input that exists.</summary>
    public static ICrossValidator Validator => new InputRules();

    private static ControlsData Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var values = entry.Value;
        return new ControlsData(
            [.. Items(values, "inputs").Select(item => item!.GetValue<string>())],
            [.. Objects(values, "contexts").Select(item => new ControlContext(
                TextOf(item, "id"), (int)NumberOf(item, "level")))],
            [.. Objects(values, "profiles").Select(item => new ControlProfile(
                TextOf(item, "id"), [.. Items(item, "contexts").Select(context => context!.GetValue<string>())]))],
            [.. Objects(values, "actions").Select(item => new ControlAction(
                TextOf(item, "id"), item["has_button"]?.GetValue<bool>() ?? false))],
            [.. Objects(values, "bindings").Select(item => new ControlBinding(
                TextOf(item, "action"),
                TextOf(item, "context"),
                TextOf(item, "input"),
                [.. Items(item, "modifiers").Select(modifier => modifier!.GetValue<string>())],
                item["gesture"]?.GetValue<string>() ?? DefaultGesture))],
            NumberOf(values, "drag_threshold_px"),
            NumberOf(values, "double_click_interval_s"));
    }

    // An optional list that is not written is empty.
    private static JsonArray Items(JsonNode values, string list) =>
        values[list] as JsonArray ?? [];

    private sealed class InputRules : ICrossValidator
    {
        public string Id => "controls.inputs";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Name];
            var report = new FileReport(data.File, data.Document);
            var entry = Objects(data.Document.Root!, Name).Single();
            var known = Items(entry, "inputs").Select(input => input!.GetValue<string>()).ToHashSet();

            var unknownInputs = Objects(entry, "bindings")
                .Select((binding, index) => (binding, index))
                .Where(pair => !known.Contains(TextOf(pair.binding, "input")))
                .Select(pair => report.At(
                    $"/{Name}/0/bindings/{pair.index}/input",
                    $"action '{TextOf(pair.binding, "action")}' in context '{TextOf(pair.binding, "context")}': "
                    + $"unknown input '{TextOf(pair.binding, "input")}'"));

            return unknownInputs.Concat(ProfileFaults(entry, report));
        }

        private static IEnumerable<ContentError> ProfileFaults(JsonNode entry, FileReport report)
        {
            var contexts = new HashSet<string>();
            foreach (var (context, index) in Objects(entry, "contexts").Select((context, index) => (context, index)))
            {
                var id = TextOf(context, "id");
                if (!contexts.Add(id))
                {
                    yield return report.At($"/{Name}/0/contexts/{index}/id", $"context '{id}' is declared twice");
                }
            }

            var seen = new HashSet<string>();
            foreach (var (profile, index) in Objects(entry, "profiles").Select((profile, index) => (profile, index)))
            {
                var id = TextOf(profile, "id");
                if (!seen.Add(id))
                {
                    yield return report.At($"/{Name}/0/profiles/{index}/id", $"profile '{id}' is declared twice");
                }

                foreach (var context in Items(profile, "contexts").Select(item => item!.GetValue<string>())
                             .Where(context => !contexts.Contains(context)))
                {
                    yield return report.At(
                        $"/{Name}/0/profiles/{index}/contexts", $"profile '{id}': unknown context '{context}'");
                }
            }
        }
    }
}
