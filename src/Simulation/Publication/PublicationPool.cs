using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The fixed set of publication buffers shared by the simulation and the view (ADR-0010 D2). A buffer is free, being
/// written, ready or held by the view. The simulation always owns the one it writes, so it never waits: with no free
/// buffer to take next, it keeps its own and merges the following step into it, unless the view gives one back before.
/// </summary>
/// <remarks>
/// <see cref="Open"/> and <see cref="Submit"/> belong to the simulation thread; the view side may run on another one.
/// The lock only covers moving buffers between the collections.
/// </remarks>
internal sealed class PublicationPool : ISimulationView
{
    // Technical size, not balance: it covers the four steps the simulation may be ahead at top speed, the two the view
    // holds to interpolate and the one being written (ADR-0010 D2).
    private const int BufferCount = 8;

    private readonly object _gate = new();
    private readonly Queue<StepPublication> _ready = new(BufferCount);
    private readonly Stack<StepPublication> _free = new(BufferCount);
    private readonly HashSet<StepPublication> _held = new(BufferCount);

    // True while the buffer of the simulation holds steps the view cannot get yet.
    private bool _merging;

    // True from the moment a step is opened until it is whole: the view cannot be given the buffer meanwhile.
    private bool _isBeingWritten;

    private readonly GameStateChannel _gameState;

    public PublicationPool(GameStateChannel gameState)
    {
        _gameState = gameState;
        for (var i = 1; i < BufferCount; i++)
        {
            _free.Push(new StepPublication());
        }
    }

    // Written by the main thread and read by the simulation one: the reference is swapped whole (ADR-0010 D8).
    private ViewInterest _interest = ViewInterest.None;

    public StepPublication Writing { get; private set; } = new();

    public ViewInterest Interest => Volatile.Read(ref _interest);

    public GameStatePublication GameState => _gameState.Current;

    /// <summary>True if the buffer of the simulation holds something the view has not been given.</summary>
    public bool HoldsUnsent
    {
        get
        {
            lock (_gate)
            {
                return _merging;
            }
        }
    }

    /// <summary>
    /// Opens the buffer of the simulation for <paramref name="step"/>. Returns true if it still holds earlier steps,
    /// which this one is merged into.
    /// </summary>
    public bool Open(long step, WorldDate date, ImmutableArray<int> toolRegion)
    {
        bool merges;
        lock (_gate)
        {
            _isBeingWritten = true;
            merges = _merging;
        }

        if (merges)
        {
            Writing.Merge(step, date, toolRegion);
        }
        else
        {
            Writing.Open(step, date, toolRegion);
        }

        return merges;
    }

    /// <summary>Closes the step and hands the buffer over to the view, if there is another one to write next.</summary>
    public void Submit()
    {
        lock (_gate)
        {
            Writing.Seal();
            _isBeingWritten = false;
            _merging = !_free.TryPop(out var next);
            if (next is not null)
            {
                _ready.Enqueue(Writing);
                Writing = next;
            }
        }
    }

    // Kept apart from the interest: a view that leaves and the one that replaces it may declare theirs with nothing
    // published between them, and only the last one would be read. 1 while there is a release not taken.
    private int _fullSnapshotReleased;

    public void SetInterest(ViewInterest interest)
    {
        if (!interest.NeedsFullSnapshot)
        {
            Volatile.Write(ref _fullSnapshotReleased, 1);
        }

        Volatile.Write(ref _interest, interest);
    }

    /// <summary>
    /// True once if the view has declared that it does not need a full snapshot since the last call. Take it after
    /// reading the interest: a request made again is then never seen without the release before it.
    /// </summary>
    public bool TakeFullSnapshotRelease() => Interlocked.Exchange(ref _fullSnapshotReleased, 0) == 1;

    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
    {
        lock (_gate)
        {
            if (!_ready.TryDequeue(out publication))
            {
                return false;
            }

            publication.AllowReading();
            _held.Add(publication);
            return true;
        }
    }

    public void Release(StepPublication publication)
    {
        lock (_gate)
        {
            if (!_held.Remove(publication))
            {
                throw new InvalidOperationException(
                    "The view does not hold this publication: it was already released or it comes from elsewhere.");
            }
        }

        // Outside the lock: it may give large arrays back. Nobody else can reach the buffer until it is free.
        publication.ForbidReading();
        lock (_gate)
        {
            var reused = publication.Reused();
            if (_merging && !_isBeingWritten)
            {
                // It was only waiting for this: in a pause no other step would come to send it.
                _ready.Enqueue(Writing);
                Writing = reused;
                _merging = false;
            }
            else
            {
                _free.Push(reused);
            }
        }
    }
}
