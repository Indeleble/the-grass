using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// The list of content text ids that a section writes in front of the references to it, which are positions in the
/// list (ADR-0012 D1).
/// </summary>
public static class ContentIdList
{
    /// <summary>Writes the ids once each, in ordinal order and behind their count.</summary>
    public static void Write(ICanonicalWriter writer, IEnumerable<string> textIds) => throw new NotImplementedException();

    /// <summary>Reads a list, rejecting as corrupt one that is not in strictly increasing ordinal order.</summary>
    public static string[] Read(ICanonicalReader reader) => throw new NotImplementedException();

    /// <summary>
    /// The load integer of the reference saved as <paramref name="position"/>; a position outside the list is
    /// corrupt. The position of a row that names no content stays as it is.
    /// </summary>
    public static int LoadIdAt(ReadOnlySpan<int> loadIds, int position) => throw new NotImplementedException();
}
