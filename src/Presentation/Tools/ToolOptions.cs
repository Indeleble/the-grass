namespace TheGrass.Presentation.Tools;

/// <summary>The mode in plan of the roads tool drawing (rule 10).</summary>
public enum PlanShape
{
    Straight,
    Curve,
}

/// <summary>How a curve is drawn: along the previous part, or by start, control and end points.</summary>
public enum CurveGesture
{
    Tangent,
    ThreePoints,
}

/// <summary>What a tool remembers while the game lasts; none of it is saved (rule 9).</summary>
public sealed class ToolOptions
{
    internal ToolOptions(SubTool first) => SubTool = first;

    public SubTool SubTool { get; internal set; }

    public PlanShape Shape { get; internal set; }

    public CurveGesture Gesture { get; internal set; }

    public bool Magnet { get; set; } = true;

    public bool RespectRoads { get; set; } = true;

    // The two that protect what is already there come back on when the player returns from outside the tools.
    internal void RestoreSafeguards()
    {
        Magnet = true;
        RespectRoads = true;
    }
}
