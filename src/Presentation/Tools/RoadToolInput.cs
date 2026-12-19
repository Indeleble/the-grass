using System;
using System.Numerics;
using TheGrass.Presentation.Input;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the click and the Enter key do to the plan of the roads tool while it draws (rules 1 and 11 of the tools
/// interface). The ground under the cursor is the one of the picker; here there is no engine.
/// </summary>
public sealed class RoadToolInput(ToolSelector selector, ToolPlan plan, Func<ScreenPoint, Vector3?> groundUnder)
{
    /// <returns>True if the click was the tool's: the roads tool drawing is active.</returns>
    public bool Click(ScreenPoint point, bool doubleClick)
    {
        _ = (selector, plan, groundUnder, point, doubleClick);
        return false;
    }

    /// <returns>True if the key was the tool's.</returns>
    public bool Finish() => selector is null || plan is null;
}
