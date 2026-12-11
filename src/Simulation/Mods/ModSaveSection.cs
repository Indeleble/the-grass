using System;
using System.IO;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Mods;

/// <summary>A mod could not write its state, so the save that was asked for is cancelled (ADR-0021 D8).</summary>
public sealed class ModSaveFailedException(string modId, Exception inner)
    : InvalidOperationException($"Mod '{modId}' could not save its state: {inner?.Message}", inner)
{
    public string ModId { get; } = modId;
}

/// <summary>What the host gives the section of a mod.</summary>
/// <param name="Open">Opens a call of the mod.</param>
/// <param name="Failed">Tells that the mod failed.</param>
internal sealed record ModSectionHost(Func<ModCommandScope> Open, Action Failed);

/// <summary>
/// The section <c>mod:&lt;id&gt;</c> of a mod with state (ADR-0021 D9): the version of the mod, the version of its
/// state and the bytes its hook wrote. It enters the hash like the section of any system. A hook runs inside a call
/// of its mod that is never committed, so that neither hashing nor loading can change the game.
/// </summary>
// [PREGUNTA: aplicada la recomendada — commands sent from Save or Load are dropped]
// [PREGUNTA: aplicada la recomendada — a Save that fails while hashing leaves a mark in the hash and the game goes on]
internal sealed class ModSaveSection(string modId, string modVersion, IModSaveHook hook, ModSectionHost host)
    : ISavableState
{
    // Of the layout of the section; the version of the state of the mod travels inside it.
    private const int FormatVersion = 1;

    public string SystemId => "mod:" + modId;

    public int StateVersion => FormatVersion;

    public void WriteState(ICanonicalWriter writer) => Write(writer, out _);

    /// <summary>Throws <see cref="ModSaveFailedException"/> when the hook cannot write its state.</summary>
    public void ExportState(ICanonicalWriter writer)
    {
        Write(writer, out var failure);
        if (failure is not null)
        {
            throw new ModSaveFailedException(modId, failure);
        }
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);
        var writer = new CanonicalWriter();
        ExportState(writer);
        return new Snapshot(arena.Copy<byte>(writer.WrittenBytes));
    }

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, FormatVersion);

        // The version of the mod is checked with the header, before anything is imported.
        reader.ReadString();
        if (!reader.ReadBoolean())
        {
            throw new InvalidDataException($"The save has no state of mod '{modId}'.");
        }

        var stateVersion = reader.ReadInt32();
        var data = new byte[reader.ReadCount()];
        reader.ReadBytes(data);
        Load(stateVersion, data);
    }

    public void RebuildDerived(ILoadContext context)
    {
    }

    private void Write(ICanonicalWriter writer, out Exception? failure)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(modVersion);
        var (stateVersion, data) = Save(out failure);
        writer.Write(data is not null);
        if (data is null)
        {
            return;
        }

        writer.Write(stateVersion);
        writer.WriteCount(data.Length);
        writer.Write(data.AsSpan());
    }

    private (int StateVersion, byte[]? Data) Save(out Exception? failure)
    {
        using var call = host.Open();
        try
        {
            var stateVersion = hook.StateVersion;
            var data = hook.Save() ?? throw new InvalidOperationException("Save returned no bytes.");
            failure = null;
            return (stateVersion, data);
        }
#pragma warning disable CA1031 // A mod may throw anything and the game goes on (ADR-0021 D12).
        catch (Exception error)
#pragma warning restore CA1031
        {
            host.Failed();
            failure = error;
            return (0, null);
        }
    }

    private void Load(int stateVersion, byte[] data)
    {
        using var call = host.Open();
        try
        {
            hook.Load(stateVersion, data);
        }
#pragma warning disable CA1031 // Whatever a mod throws refuses the load.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            throw new InvalidDataException(
                $"Mod '{modId}' could not load state version {stateVersion}: {failure.Message}", failure);
        }
    }

    private sealed class Snapshot(ReadOnlyMemory<byte> state) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => writer.Write(state.Span);
    }
}
