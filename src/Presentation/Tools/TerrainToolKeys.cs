using System;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the keys of height and width of the terrain tool change, by sub-tool (stories 088c and 089b): the depth and the
/// width of the trench while it excavates, the target level while it fills.
/// </summary>
public sealed class TerrainToolKeys(ToolSelector selector, TerrainTool tool)
{
    // The ids of behaviour of the actions; which keys give them is data.
    public const string HeightStepUp = "height_step_up";
    public const string HeightStepDown = "height_step_down";
    public const string WidthUp = "stroke_width_up";
    public const string WidthDown = "stroke_width_down";

    /// <summary>Whether the terrain tool is open with a sub-tool these keys change something of.</summary>
    public bool Listens => throw new NotImplementedException($"{selector.Active} {tool.Fill}");

    public void Apply(string action) => throw new NotImplementedException(action);
}
