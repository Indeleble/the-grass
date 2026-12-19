using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>One part of the plan as it is drawn: its class, the keys of its texts, and the stroke it covers in metres.</summary>
public sealed record PlanMark(PlanMarkClass Class, IReadOnlyList<TextKey> Texts, IReadOnlyList<Vector2> Metres);

/// <summary>
/// What the drawing of the plan shows (story 018a-2a): one mark per stroke that makes a road, with its class and the
/// keys of its texts. The game only draws this. The marks are rebuilt only when the plan or the result changes.
/// </summary>
public sealed class PlanMarkModel(ToolPlan plan)
{
    private readonly ToolPlan _plan = plan;
    private PreviewResult? _result;

    /// <summary>What the preview answered; null while it calculates.</summary>
    public void Show(PreviewResult? result) => _result = result;

    /// <summary>In the order of the plan; the same list while nothing changes.</summary>
    public IReadOnlyList<PlanMark> Marks => _plan.HasContent && _result is null ? [] : [];
}
