using System.Collections.Generic;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The reason said next to the cursor, and until when (story tools 141b): while what it speaks of is the same. It
/// belongs to the view thread.
/// </summary>
public sealed class RoadEditReason(
    ToolSelector selector, ToolPlan plan, RoadEditController edit, RoadEditInput input)
{
    private (string Reason, Circumstances Of)? _said;

    // What a reason speaks of. The lists of the controller are new ones whenever they change, so they are compared by
    // reference.
    private Circumstances Now
    {
        get
        {
            var wall = input.TargetWall;
            var isQueued = wall is { } pointed && input.Walls!.Controller.IsQueued(pointed);
            return new(
                selector.ActiveSubTool, plan.Version, edit.Marked, input.Target, input.Walls?.Controller.Marked, wall,
                isQueued);
        }
    }

    /// <param name="reason">One of <see cref="RoadEditReasons"/>.</param>
    public void Say(string reason) => _said = (reason, Now);

    /// <summary>Called every frame, after the cursor is told to the input.</summary>
    /// <returns>What is still to be said; null when nothing is. What stopped being said does not come back.</returns>
    public string? Frame()
    {
        if (_said is { } said && said.Of != Now)
        {
            _said = null;
        }

        return _said?.Reason;
    }

    private readonly record struct Circumstances(
        SubTool? SubTool, int PlanVersion, IReadOnlyList<long> Marked, RoadSelection Target,
        IReadOnlyList<WallId>? Walls, WallId? Wall, bool IsWallQueued);
}
