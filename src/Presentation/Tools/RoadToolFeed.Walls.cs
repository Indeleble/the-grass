using System;

namespace TheGrass.Presentation.Tools;

/// <summary>Story tools 157-2: the walls marked in Edit, from the publication to the order that takes them down.</summary>
public sealed partial class RoadToolFeed
{
    /// <summary>What demolishes walls; none while the host does not offer it.</summary>
    public WallDemolitionController? Walls { get; init; }

    /// <summary>Confirming with walls marked asks for the dialog that says how many fall; nothing is sent yet.</summary>
    public event Action<int>? DemolitionConfirmationRequested { add => _ = _view; remove => _ = _view; }

    /// <summary>The player accepted the dialog of <see cref="DemolitionConfirmationRequested"/>.</summary>
    public void AcceptDemolition() => throw new NotImplementedException(nameof(AcceptDemolition) + _view);

    /// <summary>The player closed the dialog: the walls stay marked.</summary>
    public void CancelDemolition() => throw new NotImplementedException(nameof(CancelDemolition) + _view);
}
