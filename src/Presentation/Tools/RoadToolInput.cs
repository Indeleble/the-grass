using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>The tool, and the sub-tools of it, whose plan the click and Enter draw.</summary>
public sealed record DrawingTarget(ToolKind Tool, IReadOnlyList<SubTool> SubTools)
{
    public static DrawingTarget Roads { get; } = new(ToolKind.Roads, [SubTool.Draw]);
}

/// <summary>
/// What the click and the Enter key do to the plan of a tool that draws strokes: the roads tool while it draws, and
/// the terrain tool with the sub-tools that trace (rules 1, 4 and 11 of the tools interface). The ground under the
/// cursor is the one of the picker; here there is no engine.
/// </summary>
/// <param name="resolvePoint">
/// The resolved point of the ground under the cursor, with the magnet (story 043); without it the click takes the
/// ground as it is. The valley connects it (story 045).
/// </param>
public sealed class RoadToolInput(
    ToolSelector selector,
    ToolPlan plan,
    Func<ScreenPoint, Vector3?> groundUnder,
    Func<ScreenPoint, Vector3, MagnetResult>? resolvePoint = null,
    DrawingTarget? target = null,
    CurveLimits? curve = null)
{
    public bool ToggleCurve() => curve is not null && IsDrawing && !IsDrawing;

    public bool ToggleThreePoints() => IsDrawing && !IsDrawing;

    public bool TryCancelGesture() => IsDrawing && !IsDrawing;

    private DrawingTarget Target { get; } = target ?? DrawingTarget.Roads;

    // Universal: the resolved point is in the millimetres of ADR-0016 D2, and the plan takes metres.
    private const double MillimetresPerMetre = 1000;

    /// <summary>Whether Edit has marks not confirmed, which the plan does not mix with strokes.</summary>
    public Func<bool> ErasuresPending { get; init; } = () => false;

    /// <summary>Why a click placed nothing, to be said next to the cursor.</summary>
    public event Action<string>? Refused;

    /// <returns>True if the click was the tool's: the roads tool drawing is active.</returns>
    public bool Click(ScreenPoint point, bool doubleClick)
    {
        if (!IsDrawing)
        {
            return false;
        }

        if (doubleClick)
        {
            plan.FinishStroke();
        }
        else if (groundUnder(point) is { } ground)
        {
            if (resolvePoint is not null)
            {
                Place(resolvePoint(point, ground));
            }
            else if (!RefusedByMarks())
            {
                // A point too close to the last one is refused by the plan itself; nothing to tell here (018a-2 shows why).
                plan.PlacePoint(ground.X, ground.Z);
            }
        }

        return true;
    }

    /// <summary>Asks to confirm the plan: Enter, and the click on the last point (story 081a).</summary>
    public event Action? ConfirmRequested;

    /// <summary>Enter: the stroke in progress is finished and the plan confirmed, as with the button (rule 4). The
    /// confirmation finishes the stroke itself.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool Confirm()
    {
        if (!IsDrawing)
        {
            return false;
        }

        ConfirmRequested?.Invoke();
        return true;
    }

    // The click uses the resolved point of that instant (rule 11). On the last point of the stroke in progress it
    // confirms (story 081a). With the plan finished, one on the end of a stroke continues it; anywhere else, the point
    // goes in with its anchor. From too far, a click that would join places nothing: the announcement says to come
    // closer (story 044).
    private void Place(MagnetResult resolved)
    {
        if (resolved.OnLastPoint)
        {
            ConfirmRequested?.Invoke();
            return;
        }

        if (RefusedByMarks() || resolved.MustComeCloser)
        {
            return;
        }

        if (plan.State == PlanState.Planned && EndOf(resolved) is { } end)
        {
            plan.Reopen(resolved.Stroke!, end);
            return;
        }

        plan.PlacePoint(
            (double)resolved.Point.X / MillimetresPerMetre, (double)resolved.Point.Z / MillimetresPerMetre, resolved.Anchor);
    }

    // Marks stop new points and the reopening of a stroke, not the confirmation on the last point (CA-H140-6).
    private bool RefusedByMarks()
    {
        if (!ErasuresPending())
        {
            return false;
        }

        Refused?.Invoke(RoadEditReasons.MarksPending);
        return true;
    }

    private static StrokeEnd? EndOf(MagnetResult resolved) => resolved switch
    {
        { Target: MagnetTarget.PlanPoint, Stroke: not null, PointIndex: 0 } => StrokeEnd.Start,
        { Target: MagnetTarget.PlanPoint, Stroke: { } stroke } when resolved.PointIndex == stroke.Points.Count - 1 =>
            StrokeEnd.End,
        _ => null,
    };

    private bool IsDrawing =>
        selector.Active == Target.Tool && selector.ActiveSubTool is { } subTool && Target.SubTools.Contains(subTool);
}
