using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>The tool, and the sub-tools of it, whose plan the click and Enter draw.</summary>
public sealed record DrawingTarget(ToolKind Tool, IReadOnlyList<SubTool> SubTools)
{
    public static DrawingTarget Roads { get; } = new(ToolKind.Roads, [SubTool.Draw]);
}

/// <summary>
/// The curve the roads tool draws with: the click and the ghost ask it for the same arcs (story tools 051c).
/// </summary>
internal readonly record struct CurveDrawing(ToolOptions Options, CurveLimits Limits, CurveArea? Area)
{
    /// <returns>Null when the click draws a straight line; with no solution when it places nothing, which is also
    /// the case of a curve that leaves the map.</returns>
    public CurveFit? FitTo(ToolPlan plan, Mm2 end)
    {
        if (Options.Shape != PlanShape.Curve || plan.CurrentPlanStroke is not { } stroke)
        {
            return null;
        }

        var start = stroke.Points[^1];
        CurveFit fit;
        if (plan.ArmedControl is { } control)
        {
            fit = CurveModes.ThreePoints(start, control, end, Limits);
        }
        else if (Options.Gesture == CurveGesture.Tangent && stroke.Points.Count > 1)
        {
            var departure = Tangent.AtEndOf(stroke.Points[^2], start, stroke.Spans[^1].Primitive.SagittaMm);
            fit = CurveModes.FromTangent(start, departure, end, Limits);
        }
        else
        {
            // With no previous part there is no tangent, and with no control point no curve of three.
            return null;
        }

        return fit.HasSolution && Area?.Holds(start, fit) != false ? fit : CurveFit.NoSolution;
    }

    /// <summary>An end moved by the minimum radius is no longer on what was clicked.</summary>
    public static Anchor EndAnchor(CurveFit fit, Mm2 asked, Anchor anchor) =>
        fit[fit.Count - 1].End == asked ? anchor : default;
}

/// <summary>The modes in plan of rule 10 that can be chosen; the free mode is not offered yet.</summary>
public enum PlanMode
{
    Straight,
    CurveTangent,
    CurveThreePoints,
}

/// <summary>What the panel and the cursor read of the curves, and what the panel chooses (story tools 048b).</summary>
public interface IPlanModes
{
    /// <summary>The active mode; null while the tool is not drawing, when there is none to show.</summary>
    PlanMode? Mode { get; }

    /// <returns>True if the tool is drawing, so the mode is now the active one.</returns>
    bool Choose(PlanMode mode);

    /// <summary>What to say next to the cursor about the armed gesture; null with none.</summary>
    TextKey? CursorHint { get; }
}

/// <summary>
/// What the click and the Enter key do to the plan of a tool that draws strokes: the roads tool while it draws, and
/// the terrain tool with the sub-tools that trace (rules 1, 4 and 11 of the tools interface). The ground under the
/// cursor is the one of the picker; here there is no engine. In curve mode (story tools 051) a click places arcs.
/// </summary>
/// <param name="resolvePoint">
/// The resolved point of the ground under the cursor, with the magnet (story 043); without it the click takes the
/// ground as it is. The valley connects it (story 045).
/// </param>
/// <param name="curve">The limits of the curves, with the reach of the map if there is one; without them the curve mode
/// is not offered.</param>
public sealed class RoadToolInput(
    ToolSelector selector,
    ToolPlan plan,
    Func<ScreenPoint, Vector3?> groundUnder,
    Func<ScreenPoint, Vector3, MagnetResult>? resolvePoint = null,
    DrawingTarget? target = null,
    CurveLimits? curve = null) : IPlanModes
{
    public PlanMode? Mode => null;

    public bool Choose(PlanMode mode) => false;

    public TextKey? CursorHint => null;

    private DrawingTarget Target { get; } = target ?? DrawingTarget.Roads;

    /// <summary>Whether Edit has marks not confirmed, which the plan does not mix with strokes.</summary>
    public Func<bool> ErasuresPending { get; init; } = () => false;

    // The ids of behaviour of the actions; which keys give them is data.
    public const string CurveModeAction = "plan_mode_toggle";
    public const string ThreePointsAction = "curve_three_points_toggle";

    /// <summary>The map no curve may leave; without it nothing bounds them.</summary>
    public CurveArea? Area { get; init; }

    /// <returns>True if the press was one of the two of the curves and changed the mode.</returns>
    public bool KeyPressed(KeyPress press, ActionResolver keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (!IsDrawing
            || !keys.TryResolve(selector.ActiveProfile, press, InputGesture.Press, Unconditioned.Instance, out var action))
        {
            return false;
        }

        return action switch
        {
            CurveModeAction => ToggleCurve(),
            ThreePointsAction => ToggleThreePoints(),
            _ => false,
        };
    }

    /// <summary>"Back": an armed gesture is dropped and nothing else happens; without one, what "back" does.</summary>
    public void Back(BackTrigger trigger, Action<BackTrigger> otherwise)
    {
        ArgumentNullException.ThrowIfNull(otherwise);
        if (!TryCancelGesture())
        {
            otherwise(trigger);
        }
    }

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
            plan.TryCancelGesture();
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
                Add(ToolPlan.ToMillimetres(ground.X, ground.Z), default);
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

        plan.TryCancelGesture();
        ConfirmRequested?.Invoke();
        return true;
    }

    /// <summary>Alternates straight and curve; the free mode is not offered yet.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool ToggleCurve()
    {
        if (!IsDrawing || curve is null)
        {
            return false;
        }

        var options = Options;
        var was = options.Shape;
        var next = was == PlanShape.Straight ? PlanShape.Curve : PlanShape.Straight;
        plan.Adjust(() => options.Shape = next, () => options.Shape = was);
        return true;
    }

    /// <summary>In curve mode, alternates the tangent curve and that of three points.</summary>
    /// <returns>True if the key was the tool's.</returns>
    public bool ToggleThreePoints()
    {
        if (!IsCurving)
        {
            return false;
        }

        var options = Options;
        var was = options.Gesture;
        var next = was == CurveGesture.Tangent ? CurveGesture.ThreePoints : CurveGesture.Tangent;
        plan.Adjust(() => options.Gesture = next, () => options.Gesture = was);
        return true;
    }

    /// <returns>True if there was a gesture armed, which is dropped: going back does nothing else then.</returns>
    public bool TryCancelGesture() => plan.TryCancelGesture();

    // The click uses the resolved point of that instant (rule 11). On the last point of the stroke in progress it
    // confirms (story 081a). With the plan finished, one on the end of a stroke continues it; anywhere else, the point
    // goes in with its anchor. From too far, a click that would join places nothing: the announcement says to come
    // closer (story 044).
    private void Place(MagnetResult resolved)
    {
        // An armed gesture takes the click before placing a point, and so before confirming on the last one.
        if (resolved.OnLastPoint && plan.ArmedControl is null)
        {
            ConfirmRequested?.Invoke();
            return;
        }

        // The control point of a curve joins nothing, however far it is clicked from.
        if (RefusedByMarks() || (resolved.MustComeCloser && !NextClickArms))
        {
            return;
        }

        if (plan.State == PlanState.Planned && EndOf(resolved) is { } end)
        {
            plan.Reopen(resolved.Stroke!, end);
            return;
        }

        Add(resolved.Point, resolved.Anchor);
    }

    // A point too close to the last one is refused by the plan itself; nothing to tell here (018a-2 shows why).
    private void Add(Mm2 point, Anchor anchor)
    {
        if (NextClickArms)
        {
            plan.Arm(point);
        }
        else if (Curving?.FitTo(plan, point) is not { } fit)
        {
            plan.PlacePoint(point, anchor);
        }
        else if (fit.HasSolution)
        {
            plan.PlaceCurve(fit[0], fit.Count > 1 ? fit[1] : null, CurveDrawing.EndAnchor(fit, point, anchor));
        }
    }

    private CurveDrawing? Curving => IsCurving && curve is { } limits ? new(Options, limits, Area) : null;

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

    private ToolOptions Options => selector.Options(Target.Tool);

    private bool IsCurving => IsDrawing && curve is not null && Options.Shape == PlanShape.Curve;

    private bool NextClickArms => IsCurving && Options.Gesture == CurveGesture.ThreePoints
        && plan.ArmedControl is null && plan.State == PlanState.Drawing;

    private bool IsDrawing =>
        selector.Active == Target.Tool && selector.ActiveSubTool is { } subTool && Target.SubTools.Contains(subTool);
}
