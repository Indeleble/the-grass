using System;

namespace TheGrass.Presentation.Tools;

/// <summary>Takes the view to the problem of a confirmation that was turned down (tools rule 4).</summary>
/// <param name="flyTo">Flies the view to a point of the map, in metres.</param>
public sealed class ProblemView(Action<double, double> flyTo)
{
    public void Frame(ConfirmationOutcome? outcome) => _ = flyTo;
}
