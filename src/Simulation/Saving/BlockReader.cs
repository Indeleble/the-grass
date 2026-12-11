using System;
using System.IO;

namespace TheGrass.Simulation.Saving;

/// <summary>Reads back a section written by <see cref="BlockWriter"/>.</summary>
internal static class BlockReader
{
    /// <summary>
    /// The raw bytes of the section of the save that starts at <paramref name="start"/>. Throws
    /// <see cref="InvalidDataException"/>, naming the section, on a damaged block or an unknown way of storing it.
    /// </summary>
    public static byte[] Read(Stream source, long start, string sectionId, BlockManifest manifest) =>
        throw new NotImplementedException();
}
