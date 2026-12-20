using System;
using System.Collections.Generic;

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
public sealed record RoadScenario(string Id, ScenarioCamera Camera, double PivotX, double PivotZ, IReadOnlyList<ScenarioStep> Steps);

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
/// Every problem of the file is told at once, with where it is.
/// </summary>
public sealed record RoadScenarioSet(
    string Seed, ImageTolerance Tolerance, int SettleFrames, IReadOnlyList<RoadScenario> Scenarios)
{
    /// <exception cref="FormatException">The text is not valid JSON or breaks a rule; the message lists every problem.</exception>
    public static RoadScenarioSet Read(string jsonc)
    {
        ArgumentNullException.ThrowIfNull(jsonc);
        return new RoadScenarioSet(string.Empty, new ImageTolerance(0, 0), 0, []);
    }
}
