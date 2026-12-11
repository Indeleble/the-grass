using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Simulation.Publication;

/// <summary>Read side of the publication (ADR-0010 «Interfaces»), used only from the main thread.</summary>
public interface ISimulationView
{
    /// <summary>Ready publications come out in step order; the caller must <see cref="Release"/> each one.</summary>
    bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication);

    /// <summary>
    /// Gives a taken publication back to be written again; it must not be read afterwards. Throws
    /// <see cref="InvalidOperationException"/> if the view does not hold it.
    /// </summary>
    void Release(StepPublication publication);

    /// <summary>Where the game is now; it changes without publications, and what was read does not change.</summary>
    GameStatePublication GameState { get; }

    /// <summary>Replaces the interest of the view; phase 7 of the next step reads it.</summary>
    void SetInterest(ViewInterest interest);
}
