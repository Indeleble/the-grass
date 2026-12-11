using System.Collections.Generic;
using System.IO;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// Tells apart a save of another version from a damaged one (ADR-0012 D10). Until the vertical slice no
/// compatibility is promised: only what has the current versions is read.
/// </summary>
public static class FormatVersionCheck
{
    /// <summary>Reads a save as <see cref="SaveFileReader.Read"/> does, giving a rejection as a result.</summary>
    public static LoadResult Read(Stream source)
    {
        try
        {
            return new LoadResult(LoadStatus.Read, SaveFileReader.Read(source), Detail: null);
        }
        catch (UnsupportedSaveVersionException error)
        {
            var status = error.IsNewer ? LoadStatus.NewerVersion : LoadStatus.OlderVersionUnsupported;
            return new LoadResult(status, File: null, error.Message);
        }
        catch (InvalidDataException error)
        {
            return new LoadResult(LoadStatus.Damaged, File: null, error.Message)
            {
                Section = error.Data[BlockReader.SectionKey] as string,
            };
        }
    }

    /// <summary>
    /// Throws <see cref="InvalidDataException"/>, naming the section, unless each one has the state version of its
    /// system. Both lists are in the same order.
    /// </summary>
    internal static void ThrowIfStateVersionsDiffer(
        IReadOnlyList<StateSection> sections, IReadOnlyList<ISavableState> systems)
    {
        for (var i = 0; i < systems.Count; i++)
        {
            if (sections[i].StateVersion != systems[i].StateVersion)
            {
                throw new InvalidDataException(
                    $"The section '{sections[i].SystemId}' has state version {sections[i].StateVersion}; " +
                    $"this game reads {systems[i].StateVersion}.");
            }
        }
    }
}
