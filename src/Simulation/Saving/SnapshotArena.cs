using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>The copies of one save, in managed memory.</summary>
public sealed class SnapshotArena : ISnapshotArena
{
    public ReadOnlyMemory<T> Copy<T>(ReadOnlySpan<T> source)
        where T : unmanaged => source.ToArray();
}

/// <summary>
/// The copy of a system small enough to be serialised at the boundary (ADR-0012 D9), whose exported bytes are the
/// hashed ones.
/// </summary>
internal sealed class ByteSnapshot : ISaveSnapshot
{
    private readonly ReadOnlyMemory<byte> _state;

    private ByteSnapshot(ReadOnlyMemory<byte> state) => _state = state;

    public static ByteSnapshot Of(IHashableState system, ISnapshotArena arena)
    {
        var writer = new CanonicalWriter();
        system.WriteState(writer);
        return new ByteSnapshot(arena.Copy<byte>(writer.WrittenBytes));
    }

    public void WriteState(ICanonicalWriter writer) => writer.Write(_state.Span);
}
