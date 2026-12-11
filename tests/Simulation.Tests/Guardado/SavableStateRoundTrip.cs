using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

/// <summary>
/// The export → import test every stateful system owes from its first story (ADR-0012 D1). What is derived is
/// compared by the test of each system, which knows it.
/// </summary>
internal static class SavableStateRoundTrip
{
    // Written after the exported state: an import that reads too little or too much does not find it again.
    private const long EndMarker = 0x5AFE_57A7_E0FF_EE0D;

    /// <summary>
    /// Takes the save copy of <paramref name="original"/>, changes the original, and loads what was exported into
    /// <paramref name="target"/>, a system that has just been built.
    /// </summary>
    /// <param name="change">Anything that alters the state: it proves that the copy is a copy.</param>
    public static void Check<T>(T original, T target, Action<T> change, ILoadContext? context = null)
        where T : ISavableState
    {
        var hashed = Hashed(original);
        var exported = Exported(original);
        Assert.Equal(exported, Exported(original));

        var snapshot = original.CaptureForSave(new CopyingArena());
        change(original);
        Assert.False(hashed.SequenceEqual(Hashed(original)), "The change must alter the state.");
        Assert.Equal(hashed, Hashed(snapshot));
        Assert.Equal(exported, Exported(snapshot));

        AssertRejects(target, exported, original.StateVersion + 1, context);
        AssertRejects(target, exported, savedStateVersion: 0, context);

        Load(target, exported, original.StateVersion, context);
        Assert.Equal(hashed, Hashed(target));
        Assert.Equal(exported, Exported(target));
    }

    /// <summary>Imports and then rebuilds, in the order of a load, checking that exactly these bytes are read.</summary>
    public static void Load(
        ISavableState target, byte[] exported, int savedStateVersion, ILoadContext? context = null)
    {
        var writer = new CanonicalWriter();
        writer.Write(exported);
        writer.Write(EndMarker);
        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());
        context ??= new NoContentContext();

        target.ImportState(reader, savedStateVersion, context);
        Assert.Equal(EndMarker, reader.ReadInt64());
        target.RebuildDerived(context);
    }

    // A version the system cannot read fails the load and names the system (ADR-0012 D10).
    private static void AssertRejects(
        ISavableState target, byte[] exported, int savedStateVersion, ILoadContext? context)
    {
        var error = Assert.Throws<InvalidDataException>(() => target.ImportState(
            new CanonicalReader(exported), savedStateVersion, context ?? new NoContentContext()));
        Assert.Contains(target.SystemId, error.Message, StringComparison.Ordinal);
    }

    public static byte[] Hashed(IHashableState state) => Written(state.WriteState);

    public static byte[] Hashed(ISaveSnapshot snapshot) => Written(snapshot.WriteState);

    public static byte[] Exported(ISavableState state) => Written(state.ExportState);

    public static byte[] Exported(ISaveSnapshot snapshot) => Written(snapshot.ExportState);

    public static byte[] Written(Action<ICanonicalWriter> write)
    {
        var writer = new CanonicalWriter();
        write(writer);
        return writer.WrittenBytes.ToArray();
    }

    public sealed class CopyingArena : ISnapshotArena
    {
        public ReadOnlyMemory<TValue> Copy<TValue>(ReadOnlySpan<TValue> source)
            where TValue : unmanaged => source.ToArray();
    }

    // For a system whose state refers to no content; one that does passes its own context.
    private sealed class NoContentContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException($"This test gives no content table '{table}'.");
    }
}
