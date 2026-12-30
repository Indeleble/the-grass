using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>Story tools 157-2: the walls marked in Edit, from the publication to the order that takes them down.</summary>
public sealed partial class RoadToolFeed
{
    // What the open dialog of the walls was asked about; null with none.
    private IReadOnlyList<WallId>? _askedWalls;

    // The version the plan had when the last demolition came back.
    private int _planVersionAtWallRejection;

    /// <summary>What demolishes walls; none while the host does not offer it.</summary>
    public WallDemolitionController? Walls { get; init; }

    /// <summary>Confirming with walls marked asks for the dialog that says how many fall; nothing is sent yet.</summary>
    public event Action<int>? DemolitionConfirmationRequested;

    /// <summary>The player accepted the dialog of <see cref="DemolitionConfirmationRequested"/>: the demolitions are
    /// sent, unless other walls are marked now, and then it is asked for again.</summary>
    public void AcceptDemolition()
    {
        if (_askedWalls is not { } asked)
        {
            return;
        }

        CancelDemolition();
        if (!_open || Walls is not { Marked.Count: > 0 } walls)
        {
            return;
        }

        if (ReferenceEquals(asked, walls.Marked))
        {
            walls.Confirm();
        }
        else
        {
            AskToDemolish(walls);
        }
    }

    /// <summary>The player closed the dialog: the walls stay marked.</summary>
    public void CancelDemolition() => _askedWalls = null;

    // [PREGUNTA: aplicada la recomendada] The marks of roads and of walls may be there at once, as a turned down order
    // gives its own back; those of roads are confirmed first. With strokes too, the subtool rules as for the roads.
    private bool OnWalls => Walls is { Marked.Count: > 0 } && _edit is not { Marked.Count: > 0 }
        && (!Plan.HasContent || _activeSubTool?.Invoke() == SubTool.Edit);

    // With no walls left marked, the reason goes with the plan it arrived over, as that of erasing does.
    private TextKey? DemolitionOutcome =>
        _open && Walls is { Rejection: { } reason } walls
        && (walls.Marked.Count > 0 || Plan.Version == _planVersionAtWallRejection)
            ? WallDemolitionController.TextOf(reason)
            : null;

    private void ApplyToWalls(StepPublication publication)
    {
        if (Walls is not { } walls)
        {
            return;
        }

        var before = walls.Rejection;
        walls.PublicationApplied(publication);
        if (walls.Rejection != before)
        {
            _planVersionAtWallRejection = Plan.Version;
        }
    }

    private void AskToDemolish(WallDemolitionController walls)
    {
        _askedWalls = walls.Marked;
        DemolitionConfirmationRequested?.Invoke(walls.Marked.Count);
    }
}
