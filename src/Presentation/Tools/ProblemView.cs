using System;

namespace TheGrass.Presentation.Tools;

/// <summary>Takes the view to the problem of a confirmation that was turned down (tools rule 4). One per tool.</summary>
/// <param name="flyTo">Flies the view to a point of the map, in metres.</param>
public sealed class ProblemView(Action<double, double> flyTo)
{
    // By reference: confirming again gives an equal outcome and must fly again. It is kept while the tool hides it,
    // so that opening the tool later does not take the player back.
    private ConfirmationOutcome? _seen;

    /// <summary>Called every frame with what the tool shows of its last confirmation.</summary>
    public void Frame(ConfirmationOutcome? outcome)
    {
        if (outcome is null || ReferenceEquals(outcome, _seen))
        {
            return;
        }

        _seen = outcome;
        if (outcome is { Result: ConfirmationResult.Problems or ConfirmationResult.Differs, Position: { } position })
        {
            var metres = PlanCut.MetresOf(position);
            flyTo(metres.X, metres.Y);
        }
    }
}
