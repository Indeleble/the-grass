using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The view of a hosted game: when its interest changes while time is stopped, the last step is published again
/// between steps, so that a paused game answers what the view asks for (ADR-0024 D5, publicación 018). It belongs to
/// the view thread.
/// </summary>
public sealed class BetweenStepsView : ISimulationView
{
    private readonly ISimulationView _view;

    /// <param name="view">The view of the game, which this hands every call over to.</param>
    /// <param name="runner">Who runs the publication on the simulation thread (ADR-0002 D7).</param>
    /// <param name="world">The world whose last step is published again.</param>
    /// <param name="isTimeStopped">Whether time is asked not to run; with it running, the next step publishes.</param>
    public BetweenStepsView(
        ISimulationView view, ISimulationRunner runner, SimulationWorld world, Func<bool> isTimeStopped)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(isTimeStopped);
        _view = view;
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The publication asked for and not answered yet; completed when there is none.</summary>
    internal Task Publishing { get; private set; } = Task.CompletedTask;

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => _view.TryTakeNext(out publication);

    public void Release(StepPublication publication) => _view.Release(publication);

    public void SetInterest(ViewInterest interest) => _view.SetInterest(interest);
}
