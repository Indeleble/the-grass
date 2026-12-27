namespace TheGrass.Presentation.Tools;

/// <summary>
/// The reason said next to the cursor, and until when (story tools 141b): while what it speaks of is the same. It
/// belongs to the view thread.
/// </summary>
public sealed class RoadEditReason(
    ToolSelector selector, ToolPlan plan, RoadEditController edit, RoadEditInput input)
{
    private string? _said;

    /// <param name="reason">One of <see cref="RoadEditReasons"/>.</param>
    public void Say(string reason) => (_said, _) = (reason, (selector, plan, edit, input));

    /// <summary>Called every frame, after the cursor is told to the input.</summary>
    /// <returns>What is still to be said; null when nothing is. What stopped being said does not come back.</returns>
    public string? Frame() => _said;
}
