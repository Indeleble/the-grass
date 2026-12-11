using System;
using System.IO;
using System.Linq;

namespace TheGrass.Simulation.Saving;

/// <summary>Reads back a section written by <see cref="BlockWriter"/>.</summary>
internal static class BlockReader
{
    /// <summary>
    /// The raw bytes of the section of the save that starts at <paramref name="start"/>. Throws
    /// <see cref="InvalidDataException"/>, naming the section, on a damaged block or an unknown way of storing it.
    /// </summary>
    public static byte[] Read(Stream source, long start, string sectionId, BlockManifest manifest)
    {
        ThrowIfUnreadable(sectionId, manifest);

        var raw = new byte[manifest.RawLength];
        var position = start + manifest.Position;
        var done = 0;
        foreach (var block in manifest.Blocks)
        {
            var destination = raw.AsSpan(done, block.RawLength);
            source.Position = position;
            source.ReadExactly(destination);
            if (SectionIndex.HashOf(destination) != block.Hash)
            {
                throw Damaged(sectionId, "a block does not match its hash");
            }

            position += block.StoredLength;
            done += block.RawLength;
        }

        return raw;
    }

    // Checked before anything is reserved or read.
    private static void ThrowIfUnreadable(string sectionId, BlockManifest manifest)
    {
        if (manifest.Compression != BlockWriter.None || manifest.Filter != BlockWriter.None)
        {
            throw Damaged(
                sectionId, $"unknown compression {manifest.Compression} or filter {manifest.Filter}");
        }

        var blocksFit = manifest.Blocks.All(block =>
            block.RawLength is > 0 and <= BlockWriter.BlockBytes && block.StoredLength == block.RawLength);
        if (!blocksFit || manifest.Blocks.Sum(block => (long)block.RawLength) != manifest.RawLength)
        {
            throw Damaged(sectionId, "its blocks do not add up to it");
        }
    }

    /// <summary>The key of the section id in the data of the exception, which cannot be subclassed.</summary>
    internal const string SectionKey = "section";

    private static InvalidDataException Damaged(string sectionId, string reason) =>
        new($"The section '{sectionId}' of the save cannot be read: {reason}.") { Data = { [SectionKey] = sectionId } };
}
