using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// What the view reads of one step, or of several merged ones (ADR-0010 D1 and D2). It is sealed after phase 7:
/// only the simulation opens it again, to merge a later step, while it has not left for the view. Nobody writes one
/// that has left until the view gives it back, and after that nobody reads it until it is taken again.
/// </summary>
public sealed class StepPublication
{
    // ADR-0010 checks the use after a release in Debug. The check needs a new object for each use, which allocates.
#if DEBUG
    private static bool ReplacesReleased => true;
#else
    private static bool ReplacesReleased => false;
#endif

    // One column per row type, so that a new section needs no change here and its values are always copies. State and
    // events are kept apart because merging replaces the first and keeps the second.
    private readonly Dictionary<Type, IPublicationColumn> _state;
    private readonly Dictionary<Type, IPublicationColumn> _events;

    // References to immutable objects are state too; the dirty chunks are united instead.
    private readonly Dictionary<Type, IPublicationColumn> _shared;
    private readonly ChunkDeltaSet _chunks;

    // Settlers have their own columns: they are sorted and their paths are sliced.
    private readonly PublicationColumn<ColonistFrame> _colonists;
    private readonly PublicationColumn<PathVertex> _pathVertices;

    // Closed until a step opens it, so that nothing is written outside phase 7.
    private bool _sealed = true;

    private bool _released;
    private long _step;
    private long _firstStep;
    private PublishedDate _date;
    private ImmutableArray<int> _toolRegion = [];

    internal StepPublication()
    {
        (_state, _events, _shared) = ([], [], []);
        (_chunks, _colonists, _pathVertices) = (new(), new(), new());
    }

    // Takes the arrays of one that can no longer be read.
    private StepPublication(StepPublication released)
    {
        (_state, _events, _shared) = (released._state, released._events, released._shared);
        _chunks = new ChunkDeltaSet(released._chunks);
        (_colonists, _pathVertices) = (released._colonists, released._pathVertices);
    }

    /// <summary>Newest step in it.</summary>
    public long Step => Readable(_step);

    /// <summary>Oldest step in it; lower than <see cref="Step"/> only when steps were merged.</summary>
    public long FirstStep => Readable(_firstStep);

    /// <summary>World date and time at the end of <see cref="Step"/>.</summary>
    public PublishedDate Date => Readable(_date);

    /// <summary>
    /// State rows of one type at <see cref="Step"/>, in the order they were written; empty if nobody wrote any.
    /// </summary>
    public ReadOnlySpan<T> Rows<T>()
        where T : unmanaged => Column<T>(_state);

    /// <summary>Events of one type, of every step in it, in step order.</summary>
    public ReadOnlySpan<T> Events<T>()
        where T : unmanaged => Column<T>(_events);

    /// <summary>Living settlers at <see cref="Step"/>, in id order.</summary>
    public ReadOnlySpan<ColonistFrame> Colonists => Readable(_colonists).Rows;

    /// <summary>The paths of the step, which every <see cref="ColonistFrame"/> takes its slice of.</summary>
    public ReadOnlySpan<PathVertex> PathVertices => Readable(_pathVertices).Rows;

    /// <summary>Immutable objects of one type referenced at <see cref="Step"/>, in the order they were shared.</summary>
    public ReadOnlySpan<TSnapshot> Shared<TSnapshot>()
        where TSnapshot : SharedSnapshot =>
        Readable(_shared).TryGetValue(typeof(TSnapshot), out var column)
            ? ((SharedColumn<TSnapshot>)column).Snapshots
            : [];

    /// <summary>The region of the tool this publication was built for; empty if none was open.</summary>
    public ImmutableArray<int> ToolRegionChunks => Readable(_toolRegion);

    /// <summary>Dirty chunks of every step in it, by layer and chunk index.</summary>
    public ChunkDeltaSet Chunks => Readable(_chunks);

    internal void Open(long step, WorldDate date, ImmutableArray<int> toolRegion)
    {
        Clear(_events);
        _chunks.Clear();
        Merge(step, date, toolRegion);
        _firstStep = step;
    }

    /// <summary>
    /// Opens it again for a later step without losing what has not reached the view. The region is the last one: the
    /// publisher forgets what it sent by the region of the step it sees, so the view must forget by the same one.
    /// </summary>
    internal void Merge(long step, WorldDate date, ImmutableArray<int> toolRegion)
    {
        _toolRegion = toolRegion.IsDefault ? [] : toolRegion;
        Clear(_state);
        Clear(_shared);
        _colonists.Clear();
        _pathVertices.Clear();
        _step = step;
        _date = new PublishedDate(date.Year, (int)date.Season, date.Day, date.SecondOfDay);
        _sealed = false;
    }

    /// <summary>Throws if another publisher has written rows of the same type in it.</summary>
    internal void Add<T>(in T row, string publisherId)
        where T : unmanaged
    {
        var column = Writable<T>(_state);
        column.Claim(publisherId);
        column.Add(in row);
    }

    internal void AddEvent<T>(in T row)
        where T : unmanaged => Writable<T>(_events).Add(in row);

    internal void AddColonist(SettlerId id, ReadOnlySpan<PathVertex> path, ColonistFrameFlags flags)
    {
        ThrowIfSealed();
        Check(path);
        _colonists.Add(new ColonistFrame(id, _pathVertices.Count, (byte)path.Length, flags));
        foreach (var vertex in path)
        {
            _pathVertices.Add(in vertex);
        }
    }

    internal void Share<TSnapshot>(TSnapshot snapshot)
        where TSnapshot : SharedSnapshot
    {
        ThrowIfSealed();
        ThrowIfUnreadable(snapshot);
        if (!_shared.TryGetValue(typeof(TSnapshot), out var column))
        {
            column = new SharedColumn<TSnapshot>();
            _shared.Add(typeof(TSnapshot), column);
        }

        ((SharedColumn<TSnapshot>)column).Add(snapshot);
    }

    internal void AddChunk<T>(LayerId layer, int chunkIndex, long version, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        ThrowIfSealed();
        _chunks.Put(layer, chunkIndex, version, values);
    }

    internal void AddChunks<T>(
        LayerId layer, ReadOnlyMemory<ChunkEdit> chunks, IPartitionRunner runner, ChunkFill<T> fill)
        where T : unmanaged
    {
        ThrowIfSealed();
        _chunks.PutMany(layer, chunks, runner, fill);
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> if a settler is in it twice.</summary>
    internal void Seal()
    {
        _chunks.SortHeaders();
        _colonists.Writable.Sort(static (first, second) => first.Id.CompareTo(second.Id));
        ThrowIfRepeated(_colonists.Rows);
        _sealed = true;
    }

    internal void AllowReading()
    {
        _released = false;
        _chunks.Released = false;
    }

    internal void ForbidReading()
    {
        _released = true;
        _chunks.Released = true;

        // The view is done with the chunks and the immutable objects: large arrays are let go of now.
        _chunks.Recycle();
        Clear(_shared);
    }

    /// <summary>
    /// The publication to write next in the buffer of this one, which has been released: itself or, where uses after
    /// the release are checked, another one with its arrays. Whoever kept this one, or its chunks, then goes on
    /// getting an error instead of the contents of another step.
    /// </summary>
    internal StepPublication Reused() => ReplacesReleased ? new StepPublication(this) : this;

    private static void Check(ReadOnlySpan<PathVertex> path)
    {
        if (path.Length is 0 or > PathVertex.MaxPerPath)
        {
            throw new ArgumentException(
                $"A path has from 1 to {PathVertex.MaxPerPath} vertices, not {path.Length}.", nameof(path));
        }

        var instant = 0;
        foreach (var vertex in path)
        {
            if (vertex.InstantMs < instant)
            {
                throw new ArgumentException(
                    "The instants of a path start at zero or later and never go back.", nameof(path));
            }

            instant = vertex.InstantMs;
        }
    }

    // Sorted by id.
    private static void ThrowIfRepeated(ReadOnlySpan<ColonistFrame> colonists)
    {
        for (var row = 1; row < colonists.Length; row++)
        {
            if (colonists[row].Id == colonists[row - 1].Id)
            {
                throw new InvalidOperationException(
                    $"Settler {colonists[row].Id.Value} was published twice in the same step.");
            }
        }
    }

    // Snapshots are found by the type they were shared as. Daily layers are the exception: the view reads them all
    // as the base type and tells them apart by their layer.
    private static void ThrowIfUnreadable<TSnapshot>(TSnapshot snapshot)
        where TSnapshot : SharedSnapshot
    {
        if (snapshot.GetType() != typeof(TSnapshot) && typeof(TSnapshot) != typeof(LayerSnapshot))
        {
            throw new ArgumentException(
                $"A {snapshot.GetType().Name} was shared as {typeof(TSnapshot).Name}: nobody would find it by its type.",
                nameof(snapshot));
        }
    }

    private static void Clear(Dictionary<Type, IPublicationColumn> columns)
    {
        foreach (var column in columns.Values)
        {
            column.Clear();
        }
    }

    private ReadOnlySpan<T> Column<T>(Dictionary<Type, IPublicationColumn> columns)
        where T : unmanaged =>
        Readable(columns).TryGetValue(typeof(T), out var column) ? ((PublicationColumn<T>)column).Rows : [];

    // Every read goes through here, so that a reference kept after Release is caught (ADR-0010 guidelines).
    private TValue Readable<TValue>(TValue value) =>
        _released
            ? throw new InvalidOperationException("The publication was released and cannot be read.")
            : value;

    private PublicationColumn<T> Writable<T>(Dictionary<Type, IPublicationColumn> columns)
        where T : unmanaged
    {
        ThrowIfSealed();
        if (!columns.TryGetValue(typeof(T), out var column))
        {
            column = new PublicationColumn<T>();
            columns.Add(typeof(T), column);
        }

        return (PublicationColumn<T>)column;
    }

    // Checked in every build: it costs one branch and a write into a sealed publication is always a defect.
    private void ThrowIfSealed()
    {
        if (_sealed)
        {
            throw new InvalidOperationException($"The publication of step {_step} is sealed and cannot be written.");
        }
    }
}
