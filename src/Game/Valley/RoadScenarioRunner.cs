#if TOOLS
// TOOLS is defined by Godot only in editor and Debug builds: an exported game carries no scenario runner (CA-H064-1).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>What the runner of the scenarios needs of the valley once it exists.</summary>
/// <param name="TerrainBuilt">True once the whole terrain has gone up, so that every capture sees the same ground.</param>
public sealed record RoadScenarioSetup(
    HostedGame Game,
    Camera3D Camera,
    TerrainHeightSampler Ground,
    ToolSelector Selector,
    RoadToolFeed Feed,
    PlanMarkModel Marks,
    Func<bool> TerrainBuilt);

/// <summary>
/// The visual check of the roads (story 064): with <c>--road-scenarios</c> on the command line, plays the scenarios of
/// <c>tests/visual/escenarios.jsonc</c> one after another with real input events, under a fixed camera and the clock
/// paused, and for each one saves the capture and the state of the plan, compares them with the approved reference and
/// the expected numbers, writes a short summary and quits: 0 if all match, 1 if something differs, 2 if it cannot run.
/// </summary>
public partial class RoadScenarioRunner : Node
{
    private const string Flag = "--road-scenarios";
    private const string OutOption = "--road-scenarios-out";

    // Technical values: where the check lives in the repository, and how the summary and the exit tell the result.
    private const string ScenariosFile = "tests/visual/escenarios.jsonc";
    private const string ReferencesFolder = "tests/visual/referencias";
    private const string ExpectedFolder = "tests/visual/esperado";
    private const string DefaultOutFolder = "production/informes/capturas/auto";
    private const string SummaryFile = "resumen.md";
    private const int ExitMatches = 0;
    private const int ExitDiffers = 1;
    private const int ExitCannotRun = 2;

    // Runs after every other node, so that the fixed camera is the one drawn and the one the clicks are cast through.
    private const int AfterEveryNode = int.MaxValue;

    private readonly List<string> _matching = [];
    private readonly List<string> _unreferenced = [];
    private readonly List<string> _differing = [];
    private string _root = string.Empty;
    private string _out = string.Empty;
    private RoadScenarioSet? _set;
    private RoadScenarioSetup? _world;
    private IEnumerator<bool>? _play;
    private bool _anyDiffers;

    public static bool IsRequested() =>
        Array.IndexOf(OS.GetCmdlineArgs(), Flag) >= 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), Flag) >= 0;

    public override void _Ready()
    {
        ProcessPriority = AfterEveryNode;
        _root = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", ".."));
        _out = Path.Combine(_root, OptionAfter(OutOption) ?? Path.Combine(DefaultOutFolder, Time.GetDateStringFromSystem()));
        try
        {
            _set = RoadScenarioSet.Read(File.ReadAllText(Path.Combine(_root, ScenariosFile)));
        }
        catch (Exception error) when (error is FormatException or IOException)
        {
            Fail($"road scenarios: cannot read {ScenariosFile}: {error.Message}");
        }
    }

    /// <summary>The valley exists: the clock stops at its start (06:00) and the roads tool is taken.</summary>
    public void Attach(RoadScenarioSetup world)
    {
        _world = world;
        world.Game.Clock.Pause();
        var seed = HostedGame.SeedFrom([.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()]);
        if (_set is not null && seed != _set.Seed)
        {
            Fail($"road scenarios: the game runs with seed '{seed}', the scenarios ask for '{_set.Seed}' (--seed)");
        }
    }

    public override void _Process(double delta)
    {
        if (_set is null || _world is null || !_world.TerrainBuilt())
        {
            return;
        }

        _play ??= Play(_set, _world).GetEnumerator();
        if (!_play.MoveNext())
        {
            Finish();
        }
    }

    // One element per frame: the scenarios are played as a sequence of frames, never inside a single one.
    private IEnumerable<bool> Play(RoadScenarioSet set, RoadScenarioSetup world)
    {
        Directory.CreateDirectory(_out);
        world.Selector.Select(ToolKind.Roads);
        foreach (var scenario in set.Scenarios)
        {
            world.Feed.Discard();
            foreach (var frame in Settle(set, world, scenario))
            {
                yield return frame;
            }

            foreach (var step in scenario.Steps)
            {
                foreach (var frame in Do(step, world, scenario))
                {
                    yield return frame;
                }
            }

            foreach (var frame in Settle(set, world, scenario))
            {
                yield return frame;
            }

            Record(set, world, scenario);
        }
    }

    // The camera is held still for the frames that settle a scenario, and while the preview and the cut work, up to a
    // limit: with the clock paused a preview may never answer, and the parts are then recorded as unknown.
    private static IEnumerable<bool> Settle(RoadScenarioSet set, RoadScenarioSetup world, RoadScenario scenario)
    {
        for (var frame = 0; frame < set.SettleFrames || (IsWorking(world) && frame < set.MaxWaitFrames); frame++)
        {
            Hold(world, scenario);
            yield return true;
        }
    }

    private static bool IsWorking(RoadScenarioSetup world) => world.Marks.IsCutting || world.Feed.IsCalculating;

    private static IEnumerable<bool> Do(ScenarioStep step, RoadScenarioSetup world, RoadScenario scenario)
    {
        Hold(world, scenario);
        switch (step.Kind)
        {
            case ScenarioStepKind.Click or ScenarioStepKind.DoubleClick:
                Click(world.Camera.UnprojectPosition(GroundPoint(world, step.X, step.Y)), step.Kind == ScenarioStepKind.DoubleClick);
                break;
            case ScenarioStepKind.ClickScreen:
                Click(new Vector2((float)step.X, (float)step.Y), doubleClick: false);
                break;
            case ScenarioStepKind.Finish:
                Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Enter, Pressed = true });
                Godot.Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Enter, Pressed = false });
                break;
            case ScenarioStepKind.Undo:
                world.Feed.Undo();
                break;
            case ScenarioStepKind.Discard:
                world.Feed.Discard();
                break;
        }

        yield return true;
        for (var frame = 1; frame < step.Frames; frame++)
        {
            Hold(world, scenario);
            yield return true;
        }
    }

    private static void Click(Vector2 screen, bool doubleClick)
    {
        foreach (var pressed in new[] { true, false })
        {
            Godot.Input.ParseInputEvent(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
                DoubleClick = doubleClick && pressed,
                Position = screen,
                GlobalPosition = screen,
            });
        }
    }

    // The pose is the one the game's camera would have in that state (the same projection), set after it moved itself.
    private static void Hold(RoadScenarioSetup world, RoadScenario scenario)
    {
        var camera = world.Camera;
        var size = camera.GetViewport().GetVisibleRect().Size;
        var state = new CameraState(scenario.PivotX, scenario.PivotZ, scenario.Camera.DistanceM, scenario.Camera.YawDeg, scenario.Camera.PitchDeg);
        var pivotHeight = world.Ground.HeightAt(new WorldPoint((float)scenario.PivotX, (float)scenario.PivotZ));
        var viewport = new CameraViewport(camera.Fov, (int)size.X, (int)size.Y);
        var projection = new CameraProjection(state, pivotHeight, viewport, new ClipPlanes(camera.Near, camera.Far));
        var view = projection.View;
        var basis = new Basis(
            new Vector3(view.M11, view.M21, view.M31),
            new Vector3(view.M12, view.M22, view.M32),
            new Vector3(view.M13, view.M23, view.M33));
        camera.GlobalTransform = new Transform3D(basis, new Vector3(projection.Position.X, projection.Position.Y, projection.Position.Z));
    }

    private static Vector3 GroundPoint(RoadScenarioSetup world, double x, double z) =>
        new((float)x, world.Ground.HeightAt(new WorldPoint((float)x, (float)z)), (float)z);

    private void Record(RoadScenarioSet set, RoadScenarioSetup world, RoadScenario scenario)
    {
        var state = PlanStateDump.Of(world.Marks.Marks, world.Marks.Pieces, world.Marks.PiecesFailure);
        File.WriteAllText(Path.Combine(_out, scenario.Id + ".json"), PlanStateDump.ToJson(state));
        var capture = GetViewport().GetTexture().GetImage();
        capture.Convert(Image.Format.Rgba8);
        capture.SavePng(Path.Combine(_out, scenario.Id + ".png"));

        var numbers = NumberMismatches(scenario, state);
        var image = ImageVerdict(set.Tolerance, scenario, capture);
        var differs = numbers.Count > 0 || image.Differs;
        _anyDiffers |= differs;
        if (differs)
        {
            _differing.Add($"- {scenario.Id}: differs, {image.Text}" + (numbers.Count > 0 ? "; " + string.Join("; ", numbers) : string.Empty));
        }
        else
        {
            (image.HasReference ? _matching : _unreferenced).Add(image.HasReference ? $"{scenario.Id} ({image.Text})" : scenario.Id);
        }

        GD.Print($"road scenarios: {scenario.Id} {(differs ? "differs" : "OK")}");
    }

    private IReadOnlyList<string> NumberMismatches(RoadScenario scenario, PlanStateSnapshot state)
    {
        var expected = Path.Combine(_root, ExpectedFolder, scenario.Id + ".json");
        return File.Exists(expected) ? PlanStateDump.Mismatches(state, File.ReadAllText(expected)) : [];
    }

    // A scenario without an approved reference does not fail: its capture waits for the user (CA-H064-6).
    private (bool Differs, bool HasReference, string Text) ImageVerdict(ImageTolerance tolerance, RoadScenario scenario, Image capture)
    {
        var path = Path.Combine(_root, ReferencesFolder, scenario.Id + ".png");
        if (!File.Exists(path))
        {
            return (false, false, "no reference");
        }

        var reference = Image.LoadFromFile(path);
        reference.Convert(Image.Format.Rgba8);
        var percent = ImageDifference.PercentDiffering(RgbaOf(reference), RgbaOf(capture), tolerance.ChannelThreshold);
        var differs = !tolerance.Accepts(percent);
        if (differs)
        {
            File.Copy(path, Path.Combine(_out, scenario.Id + ".reference.png"), overwrite: true);
        }

        return (differs, true, percent.ToString("0.###", CultureInfo.InvariantCulture) + " % of pixels differ");
    }

    private static RgbaImage RgbaOf(Image image) => new(image.GetWidth(), image.GetHeight(), image.GetData());

    // At most 15 lines while few differ (CA-H064-4): the matching and the unreferenced scenarios go on one line each,
    // and only one that differs takes a line of its own.
    private void Finish()
    {
        var clock = _world!.Game.Clock.Readout.Date;
        var lines = new List<string>
        {
            $"# Road scenarios: {(_anyDiffers ? "differs" : "OK")} (day {clock.Day} {clock.Hour:00}:{clock.Minute:00}, paused)",
        };
        AddGroup(lines, "OK", _matching);
        AddGroup(lines, "OK, no reference yet", _unreferenced);
        lines.AddRange(_differing);
        File.WriteAllLines(Path.Combine(_out, SummaryFile), lines);
        GD.Print($"road scenarios: {(_anyDiffers ? "differs" : "OK")}, summary in {Path.Combine(_out, SummaryFile)}");
        GetTree().Quit(_anyDiffers ? ExitDiffers : ExitMatches);
    }

    private static void AddGroup(List<string> lines, string verdict, List<string> scenarios)
    {
        if (scenarios.Count > 0)
        {
            lines.Add($"- {verdict} ({scenarios.Count}): {string.Join(", ", scenarios)}");
        }
    }

    private void Fail(string problem)
    {
        GD.PushError(problem);
        _set = null;
        GetTree().Quit(ExitCannotRun);
    }

    private static string? OptionAfter(string option)
    {
        var arguments = OS.GetCmdlineArgs().Concat(OS.GetCmdlineUserArgs()).ToList();
        var at = arguments.IndexOf(option);
        return at >= 0 && at + 1 < arguments.Count ? arguments[at + 1] : null;
    }
}
#endif
