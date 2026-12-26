using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// The only way to write into a publication. Rows, events and chunks are copied; only immutable objects are
/// referenced.
/// </summary>
public sealed class PublicationWriter
{
    private readonly PublicationPool _pool;

    internal PublicationWriter(PublicationPool pool) => _pool = pool;

    /// <summary>The publisher that is writing.</summary>
    internal string PublisherId { get; set; } = string.Empty;

    /// <summary>What the steps have published, which every full snapshot must have.</summary>
    internal SentChunks Sent { get; } = new();

    // Set while a step is published again: its events and chunks have already been delivered.
    internal bool StateOnly { get; set; }

    // Set while a full snapshot is built: only chunks are kept, and they go into it.
    internal ChunkDeltaSet? WholeLayers { get; set; }

    /// <summary>
    /// Appends a copy of <paramref name="row"/> to the state rows of its type. Throws
    /// <see cref="InvalidOperationException"/> if the publication is sealed or another publisher has written rows of
    /// that type in it.
    /// </summary>
    public void Add<T>(in T row)
        where T : unmanaged
    {
        if (WholeLayers is null)
        {
            _pool.Writing.Add(in row, PublisherId);
        }
    }

    /// <summary>
    /// Publishes a datum in the form its declared cadence asks for: a daily one by reference, and one of every step by
    /// copy. Throws <see cref="InvalidOperationException"/> if no cadence is declared, or if it is a daily layer: those
    /// are registered as an <see cref="IDailyLayerSource"/>, which builds only the ones being looked at.
    /// </summary>
    public void Publish<TSnapshot>(PublicationCadence cadence, ICadencedDatum<TSnapshot> datum)
        where TSnapshot : SharedSnapshot
    {
        switch (cadence)
        {
            case PublicationCadence.Daily when typeof(TSnapshot).IsAssignableTo(typeof(LayerSnapshot)):
                throw new InvalidOperationException(
                    $"{typeof(TSnapshot).Name} is a daily layer: register its {nameof(IDailyLayerSource)} instead.");
            case PublicationCadence.Daily:
                Share(datum.DailySnapshot);
                break;
            case PublicationCadence.PerStep:
                datum.CopyTo(this);
                break;
            default:
                throw new InvalidOperationException($"No publication cadence is declared: {cadence}.");
        }
    }

    /// <summary>
    /// Copies a living settler with the path it walks in the step, in any order of settlers. Throws
    /// <see cref="ArgumentException"/> unless the path has from 1 to <see cref="PathVertex.MaxPerPath"/> vertices with
    /// instants that start at zero or later and never go back, and <see cref="InvalidOperationException"/> if the
    /// publication is sealed.
    /// </summary>
    public void AddColonist(SettlerId id, ReadOnlySpan<PathVertex> path, ColonistFrameFlags flags = default)
    {
        if (WholeLayers is null)
        {
            _pool.Writing.AddColonist(id, path, flags);
        }
    }

    /// <summary>
    /// Appends something that happened in this step. Unlike a row, which is state and is replaced by the next step,
    /// it is kept when steps are merged. Throws <see cref="InvalidOperationException"/> if the publication is sealed.
    /// </summary>
    public void AddEvent<T>(in T row)
        where T : unmanaged
    {
        if (!StateOnly && WholeLayers is null)
        {
            _pool.Writing.AddEvent(in row);
        }
    }

    /// <summary>
    /// References an immutable object without copying it. Like a row, it is state: the next step replaces it, so it is
    /// shared again in every step that has it. Throws <see cref="InvalidOperationException"/> if the publication is
    /// sealed or the owner has retired the object, and <see cref="ArgumentException"/> if
    /// <typeparamref name="TSnapshot"/> is not its own type, which is the one it is read by.
    /// </summary>
    public void Share<TSnapshot>(TSnapshot snapshot)
        where TSnapshot : SharedSnapshot
    {
        if (WholeLayers is null)
        {
            _pool.Writing.Share(snapshot);
        }
    }

    /// <summary>
    /// Copies the full contents of a chunk that this step has edited, with the step of that edit. Merged steps keep
    /// the newest contents of each chunk. Throws <see cref="ArgumentException"/> if <paramref name="values"/> is not
    /// a whole chunk, and <see cref="InvalidOperationException"/> if the layer had values of another type or the
    /// publication is sealed.
    /// </summary>
    public void AddChunk<T>(LayerId layer, int chunkIndex, long version, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        if (WholeLayers is not null)
        {
            WholeLayers.Put(layer, chunkIndex, version, values);
        }
        else if (!StateOnly)
        {
            _pool.Writing.AddChunk(layer, chunkIndex, version, values);
            Sent.Add(layer, chunkIndex);
        }
    }

    /// <summary>
    /// Like <see cref="AddChunk{T}"/> for many chunks of one layer, each of them once: <paramref name="fill"/> writes
    /// them where they stay, shared out by <paramref name="runner"/>. It is not called for what is not kept.
    /// </summary>
    public void AddChunks<T>(
        LayerId layer, ReadOnlyMemory<ChunkEdit> chunks, IPartitionRunner runner, ChunkFill<T> fill)
        where T : unmanaged
    {
        if (WholeLayers is not null)
        {
            WholeLayers.PutMany(layer, chunks, runner, fill);
        }
        else if (!StateOnly)
        {
            _pool.Writing.AddChunks(layer, chunks, runner, fill);
            Sent.Add(layer, chunks.Span);
        }
    }

    /// <summary>
    /// Like <see cref="AddChunk{T}"/> for a chunk of the region of the open tool, which the view asked for and no step
    /// has delivered: it is also written when a step is published again between steps, and not into a full snapshot,
    /// which the region never belongs to. Same exceptions as <see cref="AddChunk{T}"/>.
    /// </summary>
    public void AddRegionChunk<T>(LayerId layer, int chunkIndex, long version, ReadOnlySpan<T> values)
        where T : unmanaged
    {
        if (WholeLayers is null)
        {
            _pool.Writing.AddChunk(layer, chunkIndex, version, values);
        }
    }
}
