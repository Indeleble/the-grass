using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Tests.Guardado;

/// <summary>A system whose state is a list of crops, saved by their text ids.</summary>
internal sealed class Fields(params string[] crops) : ISavableState
{
    public const string Crops = "crops";

    private string[] _crops = crops;

    public string SystemId => "fields";

    public int StateVersion => 1;

    public void WriteState(ICanonicalWriter writer) => ContentIdList.Write(writer, _crops);

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        var writer = new CanonicalWriter();
        WriteState(writer);
        return new Snapshot(writer.WrittenBytes.ToArray());
    }

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        var saved = ContentIdList.Read(reader);
        context.ResolveContentIds(Crops, saved);
        _crops = saved;
    }

    public void RebuildDerived(ILoadContext context)
    {
    }
}

/// <summary>The copy a test system takes of its own bytes.</summary>
internal sealed class Snapshot(byte[] bytes) : ISaveSnapshot
{
    public void WriteState(ICanonicalWriter writer) => writer.Write(bytes.AsSpan());
}
