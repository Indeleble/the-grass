using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The view of a hosted game: when its interest changes while time is stopped, the last step is published again
/// between steps, so that a paused game answers what the view asks for (ADR-0024 D5, publicación 018). So is the first
/// request for a full snapshot, time running or not, as no step builds one. It belongs to
/// the view thread, which never waits for the simulation: the request is waited for on a thread of its own, because a step
/// still in progress in a pause may be waiting for the render thread, which is the view's (TD-484). With the inline
/// runner the caller waits for <see cref="Publishing"/> before it runs a step.
/// </summary>
public sealed class BetweenStepsView : ISimulationView
{
    private readonly ISimulationView _view;
    private readonly ISimulationRunner _runner;
    private readonly SimulationWorld _world;
    private readonly Func<bool> _isTimeStopped;

    // The interest last declared, and whether it may not have been published yet. With time running the next step
    // publishes it, except a full snapshot; the flag stays, and the world tells, once paused, whether that step did.
    private ViewInterest? _declared;
    private bool _isUnpublished;

    // A full snapshot asked for and not sent for yet: a step would not answer it.
    private bool _isSnapshotWanted;

    /// <param name="view">The view of the game, which this hands every call over to.</param>
    /// <param name="runner">Who runs the publication on the simulation thread (ADR-0002 D7).</param>
    /// <param name="world">The world whose last step is published again.</param>
    /// <param name="isTimeStopped">Whether time is asked not to run; with it running, the next step publishes all but a
    /// full snapshot.</param>
    public BetweenStepsView(
        ISimulationView view, ISimulationRunner runner, SimulationWorld world, Func<bool> isTimeStopped)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(isTimeStopped);
        (_view, _runner, _world, _isTimeStopped) = (view, runner, world, isTimeStopped);
    }

    public GameStatePublication GameState => _view.GameState;

    /// <summary>The publication asked for and not answered yet; completed when there is none.</summary>
    internal Task Publishing { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Asks first for the publication of an interest that changed in a pause, if none is on its way: interests declared
    /// meanwhile go in one publication, of the last of them. What the last request threw is thrown here, once.
    /// </summary>
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        AskForTheUnpublishedInterest();
        return _view.TryTakeNext(out publication);
    }

    public void Release(StepPublication publication) => _view.Release(publication);

    /// <summary>The same interest again, by reference, asks for nothing.</summary>
    public void SetInterest(ViewInterest interest)
    {
        ArgumentNullException.ThrowIfNull(interest);
        _isUnpublished |= !ReferenceEquals(interest, _declared);
        _isSnapshotWanted |= interest.NeedsFullSnapshot && _declared?.NeedsFullSnapshot != true;
        _declared = interest;
        _view.SetInterest(interest);
    }

    private void AskForTheUnpublishedInterest()
    {
        if (!Publishing.IsCompleted)
        {
            return;
        }

        ThrowWhatTheLastRequestThrew();
        if (!_isUnpublished || !(_isSnapshotWanted || _isTimeStopped()))
        {
            return;
        }

        (_isUnpublished, _isSnapshotWanted) = (false, false);
        // Its own thread, not the pool: the wait blocks, and a busy pool would hold the answer back for seconds.
        Publishing = Task.Factory.StartNew(
            () => _runner.RunBetweenSteps(_world.PublishBetweenSteps),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    // Once, as the threaded runner does to whoever asked: the view then goes on delivering. The interest is not asked
    // for again, so a publisher that keeps failing does not throw every frame; the next step publishes it, except a full
    // snapshot, which no step builds.
    private void ThrowWhatTheLastRequestThrew()
    {
        var finished = Publishing;
        Publishing = Task.CompletedTask;
        finished.GetAwaiter().GetResult();
    }
}
