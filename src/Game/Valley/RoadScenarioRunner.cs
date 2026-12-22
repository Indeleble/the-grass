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
    // Technical values: where the check lives in the repository.
    private const string ScenariosFile = "tests/visual/escenarios.jsonc";
    private const string ReferencesFolder = "tests/visual/referencias";
    private const string ExpectedFolder = "tests/visual/esperado";
    private const string DefaultOutFolder = "production/informes/capturas/auto";
    private const string SummaryFile = "resumen.md";

    // Runs after every other node, so that the fixed camera is the one drawn and the one the clicks are cast through.
    private const int AfterEveryNode = int.MaxValue;

    private string _root = string.Empty;
    private string _out = string.Empty;
    private bool _approve;
    private RoadScenarioSet? _set;
    private RoadScenarioSetup? _world;
    private RoadScenarioReport? _report;
    private int _next;
    private RoadScenario? _playing;
    private IEnumerator<bool>? _frames;
    private bool _finished;
    private Vector2 _lastClick;

    public static bool IsRequested() => RoadScenarioOptions.Parse(Arguments()).Requested;

    public override void _Ready()
    {
        ProcessPriority = AfterEveryNode;
        _root = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", ".."));
        var options = RoadScenarioOptions.Parse(Arguments());
        _out = Path.Combine(_root, options.Out ?? Path.Combine(DefaultOutFolder, Time.GetDateStringFromSystem()));
        _approve = options.Approve;
        var (set, problem) = RoadScenarioSet.TryLoad(() => File.ReadAllText(Path.Combine(_root, ScenariosFile)), options.Only);
        _set = set;
        if (problem is not null)
        {
            Fail($"road scenarios: cannot read {ScenariosFile}: {problem}");
        }
    }

    /// <summary>The valley exists: the clock stops at its start (06:00) and the roads tool is taken.</summary>
    public void Attach(RoadScenarioSetup world)
    {
        try
        {
            _world = world;
            world.Game.Clock.Pause();
            var seed = HostedGame.SeedFrom([.. Arguments()]);
            if (_set is not null && seed != _set.Seed)
            {
                Fail($"road scenarios: the game runs with seed '{seed}', the scenarios ask for '{_set.Seed}' (--seed)");
            }
        }
#pragma warning disable CA1031 // If the runner cannot attach, the game still quits, with the exit of "cannot run".
        catch (Exception error)
#pragma warning restore CA1031
        {
            Fail($"road scenarios: cannot attach to the valley: {error}");
        }
    }

    public override void _Process(double delta)
    {
        if (_finished || _set is null || _world is null || !_world.TerrainBuilt())
        {
            return;
        }

        try
        {
            Advance(_set, _world);
        }
#pragma warning disable CA1031 // Whatever a scenario throws, it is told as failed and the next one is played (finding 1).
        catch (Exception error)
#pragma warning restore CA1031
        {
            GD.PushError($"road scenarios: {_playing?.Id}: {error}");
            _report?.Add(_playing?.Id ?? string.Empty, ScenarioVerdict.Failed, error.Message);
            _frames = null;
        }
    }

    // One frame of one scenario at a time: the scenarios are played as a sequence of frames, never inside a single one.
    private void Advance(RoadScenarioSet set, RoadScenarioSetup world)
    {
        if (_report is null)
        {
            _report = new RoadScenarioReport([.. set.Scenarios.Select(scenario => scenario.Id)], _approve);
            Directory.CreateDirectory(_out);
            world.Selector.Select(ToolKind.Roads);
        }

        if (_frames is null)
        {
            if (_next == set.Scenarios.Count)
            {
                Finish();
                return;
            }

            _playing = set.Scenarios[_next++];
            _frames = Play(set, world, _playing).GetEnumerator();
        }

        if (!_frames.MoveNext())
        {
            _frames = null;
        }
    }

    private IEnumerable<bool> Play(RoadScenarioSet set, RoadScenarioSetup world, RoadScenario scenario)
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

        var timedOut = IsWorking(world);
        var first = Capture(set.Tolerance, scenario.Id);
        var second = (Verdict: ScenarioVerdict.Matches, Detail: string.Empty);
        if (scenario.SecondCamera is { } camera)
        {
            for (var frame = 0; frame < set.SettleFrames; frame++)
            {
                Hold(world, scenario, camera);
                yield return true;
            }

            second = Capture(set.Tolerance, $"{scenario.Id}.{camera.Id}");
            second.Detail = $"{camera.Id}: {second.Detail}";
        }

        Record(set, world, scenario, timedOut, [first, second]);
    }

    // The camera is held still for the frames that settle a scenario, and while the preview and the cut work, up to a
    // limit: past it the scenario is a timeout (finding 2), never a match.
    private static IEnumerable<bool> Settle(RoadScenarioSet set, RoadScenarioSetup world, RoadScenario scenario)
    {
        for (var frame = 0; frame < set.SettleFrames || (IsWorking(world) && frame < set.MaxWaitFrames); frame++)
        {
            Hold(world, scenario);
            yield return true;
        }
    }

    private static bool IsWorking(RoadScenarioSetup world) => world.Marks.IsCutting || world.Feed.IsCalculating;

    private IEnumerable<bool> Do(ScenarioStep step, RoadScenarioSetup world, RoadScenario scenario)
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
                // Enter confirms since story 081a; a double click where the last click was, so that the cursor and the
                // ghost stay where they are, still only finishes the stroke (CA-H081a-3, CA-H081a-5).
                Click(_lastClick, doubleClick: true);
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

    private void Click(Vector2 screen, bool doubleClick)
    {
        _lastClick = screen;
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
    private static void Hold(RoadScenarioSetup world, RoadScenario scenario) => Hold(world, scenario, scenario.Camera);

    private static void Hold(RoadScenarioSetup world, RoadScenario scenario, ScenarioCamera pose)
    {
        var camera = world.Camera;
        var size = camera.GetViewport().GetVisibleRect().Size;
        var state = new CameraState(scenario.PivotX, scenario.PivotZ, pose.DistanceM, pose.YawDeg, pose.PitchDeg);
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

    private void Record(
        RoadScenarioSet set, RoadScenarioSetup world, RoadScenario scenario, bool timedOut, (ScenarioVerdict Verdict, string Detail)[] images)
    {
        var state = PlanStateDump.Of(world.Marks.Marks, world.Marks.Pieces, world.Marks.PiecesFailure);
        File.WriteAllText(Path.Combine(_out, scenario.Id + ".json"), PlanStateDump.ToJson(state));
        var numbers = NumberMismatches(scenario, state);
        var verdict = RoadScenarioReport.Worst(
            [.. images.Select(image => image.Verdict),
            numbers.Count > 0 ? ScenarioVerdict.Differs : ScenarioVerdict.Matches,
            timedOut ? ScenarioVerdict.TimedOut : ScenarioVerdict.Matches]);
        string[] wait = timedOut ? [$"still working after {set.MaxWaitFrames} frames"] : [];
        var detail = string.Join("; ", [.. images.Select(image => image.Detail).Where(text => text.Length > 0), .. numbers, .. wait]);
        _report!.Add(scenario.Id, verdict, detail);
        GD.Print($"road scenarios: {scenario.Id} {verdict}: {detail}");
    }

    private (ScenarioVerdict Verdict, string Detail) Capture(ImageTolerance tolerance, string name)
    {
        var capture = GetViewport().GetTexture().GetImage();
        capture.Convert(Image.Format.Rgba8);
        var path = Path.Combine(_out, name + ".png");
        capture.SavePng(path);
        return ImageVerdict(tolerance, name, capture, path);
    }

    private IReadOnlyList<string> NumberMismatches(RoadScenario scenario, PlanStateSnapshot state)
    {
        var expected = Path.Combine(_root, ExpectedFolder, scenario.Id + ".json");
        return File.Exists(expected) ? PlanStateDump.Mismatches(state, File.ReadAllText(expected)) : [];
    }

    // A capture without an approved reference is not a match (finding 3); with approval it becomes the reference.
    private (ScenarioVerdict Verdict, string Detail) ImageVerdict(ImageTolerance tolerance, string name, Image capture, string capturePath)
    {
        var path = Path.Combine(_root, ReferencesFolder, name + ".png");
        if (!File.Exists(path))
        {
            if (_approve)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.Copy(capturePath, path);
            }

            return (ScenarioVerdict.NoReference, "no reference");
        }

        var reference = Image.LoadFromFile(path) ?? throw new InvalidDataException($"{path} is not an image");
        reference.Convert(Image.Format.Rgba8);
        var percent = ImageDifference.PercentDiffering(RgbaOf(reference), RgbaOf(capture), tolerance.ChannelThreshold);
        var differs = !tolerance.Accepts(percent);
        if (differs)
        {
            File.Copy(path, Path.Combine(_out, name + ".reference.png"), overwrite: true);
        }

        return (differs ? ScenarioVerdict.Differs : ScenarioVerdict.Matches, percent.ToString("0.###", CultureInfo.InvariantCulture) + " % of pixels differ");
    }

    private static RgbaImage RgbaOf(Image image) => new(image.GetWidth(), image.GetHeight(), image.GetData());

    // The game always quits, with the exit of the report, even if the summary cannot be written (finding 1).
    private void Finish()
    {
        _finished = true;
        var exit = _report!.ExitCode;
        try
        {
            var clock = _world!.Game.Clock.Readout.Date;
            var lines = _report.Lines($"day {clock.Day} {clock.Hour:00}:{clock.Minute:00}, paused");
            File.WriteAllLines(Path.Combine(_out, SummaryFile), lines);
            GD.Print($"{lines[0]}; summary in {Path.Combine(_out, SummaryFile)}");
        }
#pragma warning disable CA1031 // A summary that cannot be written still ends the run, as one that cannot run.
        catch (Exception error)
#pragma warning restore CA1031
        {
            GD.PushError($"road scenarios: cannot write the summary: {error.Message}");
            exit = RoadScenarioReport.ExitCannotRun;
        }
        finally
        {
            GetTree().Quit(exit);
        }
    }

    private void Fail(string problem)
    {
        GD.PushError(problem);
        _set = null;
        _finished = true;
        GetTree().Quit(RoadScenarioReport.ExitCannotRun);
    }

    private static List<string> Arguments() => [.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()];
}
#endif
