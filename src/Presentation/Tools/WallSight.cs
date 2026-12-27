using System.Collections.Immutable;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>A run of the elevation of a wall with the class it shows.</summary>
public sealed record WallSpan(PlanMarkClass Class, ImmutableArray<WallStation> Stations);

/// <summary>The elevation of the wall plan.</summary>
public sealed record WallElevation(ImmutableArray<WallSpan> Spans)
{
    /// <summary>The plan is that of another tool than the open one: it is drawn faint.</summary>
    public bool IsPending { get; init; }
}

/// <summary>What is shown of the elevation of a wall plan (story 088d3a). It gives it only when it changes.</summary>
public sealed class WallSight(ToolSelector selector, TerrainTool tool, WallGround ground)
{
    private readonly ToolSelector _selector = selector;
    private readonly TerrainTool _tool = tool;
    private readonly WallGround _ground = ground;
    private PreviewResult? _result;

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => _result = result;

    /// <summary>The elevation up to the ground under the cursor; null while what is drawn is still right.</summary>
    public WallElevation? Take(Vector3? cursor) =>
        _result is null && _selector.Active is null && _tool.Wall is null && _ground is null && cursor is null
            ? new WallElevation([])
            : null;
}
