using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TheGrass.Presentation.Tools;

/// <summary>What a step of a scenario does: the same gestures the player makes, or a wait.</summary>
public enum ScenarioStepKind
{
    /// <summary>A click on the ground at a point of the world, in metres (X, Z).</summary>
    Click,

    /// <summary>A double click on the ground at a point of the world, in metres (X, Z): it ends the stroke.</summary>
    DoubleClick,

    /// <summary>A click at a point of the screen, in pixels (X, Y).</summary>
    ClickScreen,

    /// <summary>The Enter key: the stroke ends.</summary>
    Finish,

    Undo,

    /// <summary>The plan is discarded, as if the player had confirmed the dialog.</summary>
    Discard,

    /// <summary>Frames pass with nothing done.</summary>
    Wait,
}

/// <summary>One step of a scenario; <see cref="X"/> and <see cref="Y"/> are those of its point, if it has one.</summary>
public sealed record ScenarioStep(ScenarioStepKind Kind, double X = 0, double Y = 0, int Frames = 0);

/// <summary>A fixed camera: how far from its pivot it stands, turned and tilted (degrees, as <c>CameraState</c>).</summary>
public sealed record ScenarioCamera(string Id, double DistanceM, double YawDeg, double PitchDeg);

/// <summary>One scenario: a camera over a pivot of the world (metres) and the steps made under it.</summary>
/// <param name="SecondCamera">If any, the drawing is captured again under it once played (<c>&lt;id&gt;.&lt;camera&gt;.png</c>).</param>
public sealed record RoadScenario(string Id, ScenarioCamera Camera, double PivotX, double PivotZ, IReadOnlyList<ScenarioStep> Steps)
{
    public ScenarioCamera? SecondCamera { get; init; }
}

/// <summary>What the command line asks of the visual check of the roads (see <c>tests/visual/README.md</c>).</summary>
/// <param name="Requested"><c>--road-scenarios</c>: the check runs.</param>
/// <param name="Only"><c>--road-scenario=&lt;id&gt;</c>: only that scenario is played.</param>
/// <param name="Out"><c>--road-scenarios-out &lt;folder&gt;</c>: where the captures and the summary go.</param>
/// <param name="Approve"><c>--road-scenarios-approve</c>: a capture without reference becomes its reference.</param>
public sealed record RoadScenarioOptions(bool Requested, string? Only, string? Out, bool Approve)
{
    private const string RunFlag = "--road-scenarios";
    private const string OnlyPrefix = "--road-scenario=";
    private const string OutOption = "--road-scenarios-out";
    private const string ApproveFlag = "--road-scenarios-approve";

    public static RoadScenarioOptions Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var list = arguments.ToList();
        var outAt = list.IndexOf(OutOption);
        var only = list.Find(argument => argument.StartsWith(OnlyPrefix, StringComparison.Ordinal));
        return new RoadScenarioOptions(
            list.Contains(RunFlag),
            only?[OnlyPrefix.Length..],
            outAt >= 0 && outAt + 1 < list.Count ? list[outAt + 1] : null,
            list.Contains(ApproveFlag));
    }
}

/// <summary>When a capture still matches its reference (CA-H064-4).</summary>
/// <param name="ChannelThreshold">A channel that moves by this much or less is the same (0 to 255).</param>
/// <param name="MaxDifferingPercent">The share of differing pixels a capture may have and still match (0 to 100).</param>
public sealed record ImageTolerance(int ChannelThreshold, double MaxDifferingPercent)
{
    public bool Accepts(double differingPercent) => differingPercent <= MaxDifferingPercent;
}

/// <summary>
/// The scenarios of the visual check of the roads (story 064, CA-H064-2), read from <c>tests/visual/escenarios.jsonc</c>:
/// the seed of the game, the tolerance of the images, how many frames settle a scenario, the cameras and the scenarios.
/// <see cref="MaxWaitFrames"/> bounds the wait for the preview and the cut, so that a preview that never answers is
/// recorded as it is (its parts <c>Unknown</c>) instead of hanging the run.
/// Every problem of the file is told at once, with where it is.
/// </summary>
public sealed record RoadScenarioSet(
    string Seed, ImageTolerance Tolerance, int SettleFrames, int MaxWaitFrames, IReadOnlyList<RoadScenario> Scenarios)
{
    /// <exception cref="FormatException">The text is not valid JSON or breaks a rule; the message lists every problem.</exception>
    public static RoadScenarioSet Read(string jsonc)
    {
        ArgumentNullException.ThrowIfNull(jsonc);
        try
        {
            using var document = JsonDocument.Parse(jsonc, JsoncOptions);
            return new RoadScenarioReader().Read(document.RootElement);
        }
        catch (JsonException error)
        {
            throw new FormatException($"The scenarios are not valid JSONC: {error.Message}", error);
        }
    }

    /// <summary>Reads the set with <paramref name="readText"/> and keeps only <paramref name="only"/> if given; tells the problem instead of throwing.</summary>
    public static (RoadScenarioSet? Set, string? Problem) TryLoad(Func<string> readText, string? only)
    {
        ArgumentNullException.ThrowIfNull(readText);
        try
        {
            var set = Read(readText());
            return (only is null ? set : set.Only(only), null);
        }
#pragma warning disable CA1031 // Whatever the read throws (access, path, format), the run tells it and ends instead of hanging.
        catch (Exception error)
#pragma warning restore CA1031
        {
            return (null, error.Message);
        }
    }

    /// <summary>The same set with only the scenario <paramref name="id"/>.</summary>
    /// <exception cref="FormatException">No scenario has that id.</exception>
    public RoadScenarioSet Only(string id)
    {
        var kept = Scenarios.Where(scenario => scenario.Id == id).ToList();
        return kept.Count > 0 ? this with { Scenarios = kept } : throw new FormatException($"unknown scenario '{id}'");
    }

    private static readonly JsonDocumentOptions JsoncOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}

/// <summary>What a played scenario came to, from the mildest to the most severe.</summary>
public enum ScenarioVerdict
{
    Matches,

    /// <summary>Nothing approved to compare its capture with (CA-H064-6): it is not a match.</summary>
    NoReference,

    Differs,

    /// <summary>The preview or the cut were still working when <c>max_wait_frames</c> ran out.</summary>
    TimedOut,

    /// <summary>The scenario could not be played or checked (an exception).</summary>
    Failed,
}

/// <summary>
/// The summary of a run of the scenarios (CA-H064-4) and its exit: 0 only if every scenario was played and matches,
/// 1 if one differs, timed out or has no reference (unless approving), 2 if one failed or was not played.
/// </summary>
public sealed class RoadScenarioReport
{
    public const int ExitMatches = 0;
    public const int ExitFails = 1;
    public const int ExitCannotRun = 2;

    private readonly IReadOnlyList<string> _ids;
    private readonly bool _approve;
    private readonly List<(string Id, ScenarioVerdict Verdict, string Detail)> _played = [];

    public RoadScenarioReport(IReadOnlyList<string> scenarioIds, bool approve)
    {
        ArgumentNullException.ThrowIfNull(scenarioIds);
        _ids = scenarioIds;
        _approve = approve;
    }

    public int ExitCode =>
        NotPlayed.Count > 0 || Any(ScenarioVerdict.Failed) ? ExitCannotRun
        : Any(ScenarioVerdict.Differs) || Any(ScenarioVerdict.TimedOut) || (!_approve && Any(ScenarioVerdict.NoReference)) ? ExitFails
        : ExitMatches;

    private List<string> NotPlayed => [.. _ids.Where(id => !_played.Exists(played => played.Id == id))];

    public static ScenarioVerdict Worst(params ScenarioVerdict[] verdicts) =>
        verdicts is { Length: > 0 } ? verdicts.Max() : ScenarioVerdict.Matches;

    public void Add(string id, ScenarioVerdict verdict, string detail) => _played.Add((id, verdict, detail));

    // At most 15 lines while few differ or fail: the scenarios that share a verdict go on one line, and only one that
    // differs or fails takes a line of its own, with its detail.
    public IReadOnlyList<string> Lines(string context)
    {
        var lines = new List<string> { $"# Road scenarios: {Headline} ({context})" };
        lines.AddRange(_played.Where(p => p.Verdict == ScenarioVerdict.Failed).Select(p => $"- {p.Id}: error, {p.Detail}"));
        lines.AddRange(_played.Where(p => p.Verdict == ScenarioVerdict.Differs).Select(p => $"- {p.Id}: differs, {p.Detail}"));
        AddGroup(lines, "NOT PLAYED", NotPlayed);
        AddGroup(lines, "TIMEOUT, the preview or the cut still working", IdsOf(ScenarioVerdict.TimedOut));
        AddGroup(lines, _approve ? "NO REFERENCE, approved now" : "NO REFERENCE", IdsOf(ScenarioVerdict.NoReference));
        AddGroup(lines, "OK", [.. _played.Where(p => p.Verdict == ScenarioVerdict.Matches).Select(p => $"{p.Id} ({p.Detail})")]);
        return lines;
    }

    private string Headline => ExitCode switch
    {
        ExitMatches => "OK",
        ExitFails => "FAILED",
        _ => "CANNOT RUN",
    };

    private bool Any(ScenarioVerdict verdict) => _played.Exists(played => played.Verdict == verdict);

    private List<string> IdsOf(ScenarioVerdict verdict) => [.. _played.Where(p => p.Verdict == verdict).Select(p => p.Id)];

    private static void AddGroup(List<string> lines, string verdict, List<string> items)
    {
        if (items.Count > 0)
        {
            lines.Add($"- {verdict} ({items.Count}): {string.Join(", ", items)}");
        }
    }
}

/// <summary>Reads the file of the scenarios and gathers every problem, each with the place it is at.</summary>
internal sealed class RoadScenarioReader
{
    // Technical values: the range of a channel of RGBA8 and the whole of a percentage.
    private const int MaxChannel = 255;
    private const double WholePercent = 100;
    private const double StraightDownDeg = 90;

    private static readonly Regex IdShape = new("^[a-z0-9_]+$", RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, ScenarioStepKind> StepKinds = new(StringComparer.Ordinal)
    {
        ["click"] = ScenarioStepKind.Click,
        ["double_click"] = ScenarioStepKind.DoubleClick,
        ["click_screen"] = ScenarioStepKind.ClickScreen,
        ["finish"] = ScenarioStepKind.Finish,
        ["undo"] = ScenarioStepKind.Undo,
        ["discard"] = ScenarioStepKind.Discard,
        ["wait"] = ScenarioStepKind.Wait,
    };

    private readonly List<string> _problems = [];

    public RoadScenarioSet Read(JsonElement root)
    {
        var seed = Text(root, "seed", "seed") ?? string.Empty;
        var tolerance = Tolerance(root);
        var settleFrames = Integer(root, "settle_frames", "settle_frames") ?? 0;
        Check(settleFrames >= 0, "settle_frames must not be negative");
        var maxWaitFrames = Integer(root, "max_wait_frames", "max_wait_frames") ?? 0;
        Check(maxWaitFrames > 0, "max_wait_frames must be positive");
        var cameras = Cameras(root);
        var scenarios = Scenarios(root, cameras);
        if (_problems.Count > 0)
        {
            throw new FormatException(string.Join(Environment.NewLine, _problems));
        }

        return new RoadScenarioSet(seed, tolerance, settleFrames, maxWaitFrames, scenarios);
    }

    private ImageTolerance Tolerance(JsonElement root)
    {
        if (Member(root, "image_tolerance", "image_tolerance") is not { } section)
        {
            return new ImageTolerance(0, 0);
        }

        var threshold = Integer(section, "channel_threshold", "image_tolerance") ?? 0;
        var percent = Number(section, "max_differing_percent", "image_tolerance") ?? 0;
        Check(threshold is >= 0 and <= MaxChannel, "image_tolerance: channel_threshold must be 0 to 255");
        Check(percent is >= 0 and <= WholePercent, "image_tolerance: max_differing_percent must be 0 to 100");
        return new ImageTolerance(threshold, percent);
    }

    private Dictionary<string, ScenarioCamera> Cameras(JsonElement root)
    {
        var cameras = new Dictionary<string, ScenarioCamera>(StringComparer.Ordinal);
        if (Member(root, "cameras", "cameras") is not { ValueKind: JsonValueKind.Object } section)
        {
            return cameras;
        }

        foreach (var camera in section.EnumerateObject())
        {
            var place = $"cameras.{camera.Name}";
            var distance = Number(camera.Value, "distance_m", place) ?? 0;
            var yaw = Number(camera.Value, "yaw_deg", place) ?? 0;
            var pitch = Number(camera.Value, "pitch_deg", place) ?? 0;
            Check(distance > 0, $"{place}: distance_m must be positive");
            Check(pitch is > 0 and <= StraightDownDeg, $"{place}: pitch_deg must be above 0 and at most 90");
            cameras[camera.Name] = new ScenarioCamera(camera.Name, distance, yaw, pitch);
        }

        return cameras;
    }

    private List<RoadScenario> Scenarios(JsonElement root, Dictionary<string, ScenarioCamera> cameras)
    {
        var scenarios = new List<RoadScenario>();
        if (Member(root, "scenarios", "scenarios") is not { ValueKind: JsonValueKind.Array } section)
        {
            return scenarios;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;
        foreach (var element in section.EnumerateArray())
        {
            var scenario = Scenario(element, $"scenarios[{index++}]", cameras);
            Check(scenario is null || ids.Add(scenario.Id), $"duplicate scenario id '{scenario?.Id}'");
            if (scenario is not null)
            {
                scenarios.Add(scenario);
            }
        }

        return scenarios;
    }

    private RoadScenario? Scenario(JsonElement element, string place, Dictionary<string, ScenarioCamera> cameras)
    {
        var id = Text(element, "id", place) ?? string.Empty;
        Check(IdShape.IsMatch(id), $"{place}: '{id}' is not a valid id (lowercase letters, digits and '_')");
        place = $"{place} '{id}'";
        var cameraId = Text(element, "camera", place) ?? string.Empty;
        var known = cameras.TryGetValue(cameraId, out var camera);
        Check(known, $"{place}: unknown camera '{cameraId}'");
        var second = SecondCamera(element, place, cameras);
        var pivot = Pair(element, "pivot", place);
        var steps = Steps(element, place);
        return known && pivot is { } at ? new RoadScenario(id, camera!, at.A, at.B, steps) { SecondCamera = second } : null;
    }

    // Optional, unlike every other member: most scenarios are captured under one camera only.
    private ScenarioCamera? SecondCamera(JsonElement element, string place, Dictionary<string, ScenarioCamera> cameras)
    {
        if (!element.TryGetProperty("second_camera", out _))
        {
            return null;
        }

        var id = Text(element, "second_camera", place) ?? string.Empty;
        Check(cameras.ContainsKey(id), $"{place}: unknown second_camera '{id}'");
        return cameras.GetValueOrDefault(id);
    }

    private List<ScenarioStep> Steps(JsonElement element, string place)
    {
        var steps = new List<ScenarioStep>();
        if (Member(element, "steps", place) is { ValueKind: JsonValueKind.Array } section)
        {
            var index = 0;
            foreach (var step in section.EnumerateArray())
            {
                if (Step(step, $"{place} steps[{index++}]") is { } read)
                {
                    steps.Add(read);
                }
            }
        }

        Check(steps.Count > 0, $"{place}: steps must not be empty");
        return steps;
    }

    private ScenarioStep? Step(JsonElement element, string place)
    {
        var name = Text(element, "do", place) ?? string.Empty;
        if (!StepKinds.TryGetValue(name, out var kind))
        {
            Check(false, $"{place}: unknown step '{name}'");
            return null;
        }

        if (kind == ScenarioStepKind.Wait)
        {
            var frames = Integer(element, "frames", place) ?? 0;
            Check(frames > 0, $"{place}: frames must be positive");
            return new ScenarioStep(kind, Frames: frames);
        }

        if (kind is ScenarioStepKind.Click or ScenarioStepKind.DoubleClick or ScenarioStepKind.ClickScreen)
        {
            return Pair(element, "at", place) is { } at ? new ScenarioStep(kind, at.A, at.B) : null;
        }

        return new ScenarioStep(kind);
    }

    private (double A, double B)? Pair(JsonElement element, string name, string place)
    {
        if (Member(element, name, place) is not { } pair)
        {
            return null;
        }

        var isPair = pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() == 2
            && pair[0].ValueKind == JsonValueKind.Number && pair[1].ValueKind == JsonValueKind.Number;
        Check(isPair, $"{place}: '{name}' must be two numbers");
        return isPair ? (pair[0].GetDouble(), pair[1].GetDouble()) : null;
    }

    private string? Text(JsonElement element, string name, string place)
    {
        var value = Member(element, name, place);
        var text = value is { ValueKind: JsonValueKind.String } ? value.Value.GetString() : null;
        Check(value is null || !string.IsNullOrWhiteSpace(text), $"{place}: {name} must not be empty");
        return text;
    }

    private int? Integer(JsonElement element, string name, string place)
    {
        var value = Member(element, name, place);
        int whole = 0;
        var valid = value is { ValueKind: JsonValueKind.Number } && value.Value.TryGetInt32(out whole);
        Check(value is null || valid, $"{place}: {name} must be a whole number");
        return valid ? whole : null;
    }

    private double? Number(JsonElement element, string name, string place)
    {
        var value = Member(element, name, place);
        var valid = value is { ValueKind: JsonValueKind.Number };
        Check(value is null || valid, $"{place}: {name} must be a number");
        return valid ? value!.Value.GetDouble() : null;
    }

    private JsonElement? Member(JsonElement element, string name, string place)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value))
        {
            return value;
        }

        Check(false, place == name ? $"missing '{name}'" : $"{place}: missing '{name}'");
        return null;
    }

    private void Check(bool holds, string problem)
    {
        if (!holds)
        {
            _problems.Add(problem);
        }
    }
}
