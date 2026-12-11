using System;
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
    public static LoadResult Read(Stream source) => throw new NotImplementedException();

    /// <summary>
    /// Throws <see cref="InvalidDataException"/>, naming the section, unless each one has the state version of its
    /// system. Both lists are in the same order.
    /// </summary>
    internal static void ThrowIfStateVersionsDiffer(
        IReadOnlyList<StateSection> sections, IReadOnlyList<ISavableState> systems) =>
        throw new NotImplementedException();
}
