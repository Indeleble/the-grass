using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// Takes every ready publication in order, applies it to the replica and keeps the two the view interpolates between,
/// giving every other buffer back at once (ADR-0010 D2).
/// </summary>
/// <param name="view">Where the publications come from.</param>
/// <param name="mirror">Replica that takes the chunks of each one.</param>
/// <param name="onPublication">Sees each one before it can be given back, to take its events.</param>
public sealed class PublicationConsumer(
    ISimulationView view, ViewMirror mirror, Action<StepPublication>? onPublication = null)
{
    /// <summary>Do not keep it, or anything read from it, past the next <see cref="Consume"/>.</summary>
    public StepPublication? Previous { get; private set; }

    /// <summary>Newest publication taken; the same warning as <see cref="Previous"/>.</summary>
    public StepPublication? Current { get; private set; }

    /// <returns>How many publications it has taken.</returns>
    public int Consume()
    {
        var taken = 0;
        while (view.TryTakeNext(out var publication))
        {
            mirror.Apply(publication);
            onPublication?.Invoke(publication);
            Keep(publication);
            taken++;
        }

        return taken;
    }

    private void Keep(StepPublication publication)
    {
        // A step published again replaces itself: the one before it is still the one to interpolate from.
        if (Current is { } current && current.Step == publication.Step)
        {
            view.Release(current);
        }
        else
        {
            if (Previous is { } previous)
            {
                view.Release(previous);
            }

            Previous = Current;
        }

        Current = publication;
    }
}
