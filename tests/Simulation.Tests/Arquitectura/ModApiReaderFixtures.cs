using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Tests.Architecture;

public enum ReaderFixtureKind
{
    None,
}

public readonly record struct ReaderFixtureValue(long Id, string ContentId, Ratio Share);

public readonly record struct ReaderFixtureLeakyValue(long[] Ids);

public sealed record ReaderFixtureRecord(long Id);

public interface IConformingFixtureReader
{
    long Day { get; }

    int WorldStepSeconds { get; }

    bool IsRunning { get; }

    ReaderFixtureKind Kind { get; }

    string ContentIdOf(long entityId);

    long? Owner(long entityId);

    Volume Stored(long entityId);

    Mass Weight(long entityId);

    WaterVolume Water(long entityId);

    Duration Elapsed { get; }

    ImmutableArray<long> EntityIds { get; }

    ImmutableArray<ReaderFixtureValue> Values();

    bool TryGet(long entityId, out ReaderFixtureValue value);
}

public interface ISetterFixtureReader
{
    long Day { get; set; }
}

public interface IInitFixtureReader
{
    long Day { get; init; }
}

public interface IIndexerSetterFixtureReader
{
    long this[long id] { get; set; }
}

public interface IArrayFixtureReader
{
    long[] Ids();
}

public interface IListFixtureReader
{
    List<long> Ids { get; }
}

public interface IReadOnlyListFixtureReader
{
    IReadOnlyList<long> Ids { get; }
}

public interface ILazyFixtureReader
{
    IEnumerable<long> Ids();
}

public interface ISpanFixtureReader
{
    ReadOnlySpan<long> Ids();
}

public interface IImmutableOfArraysFixtureReader
{
    ImmutableArray<long[]> Rows();
}

public interface ISimulationTypeFixtureReader
{
    EmitterId Emitter { get; }
}

public interface IFloatingPointFixtureReader
{
    double Level { get; }
}

public interface IClassFixtureReader
{
    ReaderFixtureRecord Find(long id);
}

public interface ILeakyValueFixtureReader
{
    ReaderFixtureLeakyValue Find(long id);
}

public interface IOutArrayFixtureReader
{
    bool TryGet(long id, out long[] values);
}

public interface IRefReturnFixtureReader
{
    ref readonly long Day { get; }
}

public interface IVoidFixtureReader
{
    void Reset();
}

public interface IEventFixtureReader
{
    event EventHandler Changed;
}

public interface IGenericFixtureReader
{
    T Find<T>(long id)
        where T : struct;
}

public interface IMutableBaseFixture
{
    long Day { get; set; }
}

public interface IInheritingFixtureReader : IMutableBaseFixture;

public interface ICollectionFixtureReader : IEnumerable<long>;

public readonly record struct CommandTicket(long Value);

public interface IEntityCommandsFixture
{
    CommandTicket Create(string typeId);

    CommandTicket Destroy(long entityId);
}

public interface ICreatingFixture
{
    long CreateEntity(string typeId);
}

public interface IDestroyingFixture
{
    void DestroyEntity(long entityId);
}

public interface IAttachingFixture
{
    CommandTicket AttachData(long entityId);
}

public interface IColumnFixture
{
    long ColumnCount { get; }
}

public sealed class FixtureColumn<T>;

public interface IGrowingFixture
{
    long Grow(long arrow);
}
