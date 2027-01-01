using System;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the keys of height and width of the terrain tool change, by sub-tool (stories 088c and 089b): the depth and the
/// width of the trench while it excavates, the target level while it fills, the height while it raises a wall.
/// </summary>
public sealed class TerrainToolKeys(ToolSelector selector, TerrainTool tool)
{
    // The ids of behaviour of the actions; which keys give them is data.
    public const string HeightStepUp = "height_step_up";
    public const string HeightStepDown = "height_step_down";
    public const string WidthUp = "stroke_width_up";
    public const string WidthDown = "stroke_width_down";

    /// <summary>Whether the terrain tool is open with a sub-tool these keys change something of.</summary>
    public bool Listens => selector is { Active: ToolKind.Terrain, ActiveSubTool: SubTool.Excavate or SubTool.Fill }
        || (tool.Wall is not null && selector is { Active: ToolKind.Terrain, ActiveSubTool: SubTool.Wall });

    public void Apply(string action)
    {
        if (!Listens)
        {
            return;
        }

        switch (selector.ActiveSubTool)
        {
            case SubTool.Fill:
                ChangeHeight(action, () => tool.Fill?.Raise(), () => tool.Fill?.Lower());
                break;
            case SubTool.Wall:
                ChangeHeight(action, () => tool.Wall?.Raise(), () => tool.Wall?.Lower());
                break;
            default:
                ChangeTrench(action);
                break;
        }
    }

    // Neither an area nor a wall has a width to change.
    private static void ChangeHeight(string action, Action raise, Action lower)
    {
        if (action == HeightStepUp)
        {
            raise();
        }
        else if (action == HeightStepDown)
        {
            lower();
        }
    }

    // Up raises the bottom of the trench, down deepens it.
    private void ChangeTrench(string action)
    {
        switch (action)
        {
            case HeightStepDown:
                tool.Trench.Deepen();
                break;
            case HeightStepUp:
                tool.Trench.Shallow();
                break;
            case WidthUp:
                tool.Trench.Widen();
                break;
            case WidthDown:
                tool.Trench.Narrow();
                break;
        }
    }
}
