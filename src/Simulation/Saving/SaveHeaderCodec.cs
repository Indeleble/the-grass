using System;
using System.IO;

namespace TheGrass.Simulation.Saving;

/// <summary>A save that is intact but was written with a format this game does not read.</summary>
public sealed class UnsupportedSaveVersionException(int savedVersion)
    : Exception($"The save has format version {savedVersion}; this game reads {SaveHeaderCodec.FormatVersion}.")
{
    public int SavedVersion { get; } = savedVersion;

    /// <summary>Written by a newer game; otherwise, by an older one whose saves are no longer admitted.</summary>
    public bool IsNewer => SavedVersion > SaveHeaderCodec.FormatVersion;
}

/// <summary>
/// The frame at the start of a save, the same in every version of the format: mark, version, length of the header,
/// header and the xxHash64 of all of them (ADR-0012 D3).
/// </summary>
public static class SaveHeaderCodec
{
    public const int FormatVersion = 1;

    public static void Write(Stream destination, SaveHeader header) => throw new NotImplementedException();

    /// <summary>
    /// Reads the header and not one byte more. Throws <see cref="InvalidDataException"/> on a damaged file and
    /// <see cref="UnsupportedSaveVersionException"/> on an intact one of another version.
    /// </summary>
    public static SaveHeader ReadHeader(Stream source) => throw new NotImplementedException();
}
