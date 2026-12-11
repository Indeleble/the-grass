using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 008: sections in blocks of 4 MB, each verified (ADR-0012 D7).
public class BlockFormatTests
{
    private const int BlockBytes = 4 * 1_024 * 1_024;

    // CA-GUA008-1.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(BlockBytes, 1)]
    [InlineData(BlockBytes + 1, 2)]
    public void ASection_IsReadBackAsItWasWritten(int length, int blocks)
    {
        var raw = Pattern(length);
        var stream = new MemoryStream();

        var manifest = BlockWriter.Write(stream, position: 0, raw);

        Assert.Equal(blocks, manifest.Blocks.Count);
        Assert.Equal(length, manifest.RawLength);
        Assert.Equal(length, stream.Length);
        Assert.Equal(raw, BlockReader.Read(stream, start: 0, "stock", manifest));
    }

    [Fact]
    public void ASaveFile_KeepsSectionsOfEverySize()
    {
        var content = SaveFiles.Content() with
        {
            StateSections =
            [
                new StateSection("a.empty", 1, Array.Empty<byte>()),
                new StateSection("b.whole", 1, Pattern(BlockBytes)),
                new StateSection("c.more", 1, Pattern(BlockBytes + 1)),
            ],
        };

        var read = SaveFiles.Read(SaveFiles.Written(content));

        Assert.Equal(
            content.StateSections.Select(section => Convert.ToHexString(section.State.Span)),
            read.StateSections.Select(section => Convert.ToHexString(section.State.Span)));
    }

    // CA-GUA008-2: a byte of any block.
    [Theory]
    [InlineData(0)]
    [InlineData(BlockBytes - 1)]
    [InlineData(BlockBytes)]
    public void AChangedByte_RejectsTheSectionByName(int changed)
    {
        var stream = new MemoryStream();
        var manifest = BlockWriter.Write(stream, position: 0, Pattern(BlockBytes + 1));
        stream.GetBuffer()[changed] ^= 1;

        var error = Assert.Throws<InvalidDataException>(
            () => BlockReader.Read(stream, start: 0, "stock", manifest));

        Assert.Contains("stock", error.Message, StringComparison.Ordinal);
    }

    // CA-GUA008-3.
    [Fact]
    public void ASection_DeclaresNoCompressionAndNoFilter()
    {
        var manifest = BlockWriter.Write(new MemoryStream(), position: 0, Pattern(3));

        Assert.Equal(BlockWriter.None, manifest.Compression);
        Assert.Equal(BlockWriter.None, manifest.Filter);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(255, 255)]
    public void AnUnknownCompressionOrFilter_RejectsTheSectionByName(byte compression, byte filter)
    {
        var stream = new MemoryStream();
        var manifest = BlockWriter.Write(stream, position: 0, Pattern(3)) with
        {
            Compression = compression,
            Filter = filter,
        };

        var error = Assert.Throws<InvalidDataException>(
            () => BlockReader.Read(stream, start: 0, "stock", manifest));

        Assert.Contains("stock", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BlocksThatDoNotAddUpToTheSection_AreRejected()
    {
        var stream = new MemoryStream();
        var manifest = BlockWriter.Write(stream, position: 0, Pattern(3)) with { RawLength = 4 };

        Assert.Throws<InvalidDataException>(() => BlockReader.Read(stream, start: 0, "stock", manifest));
    }

    [Fact]
    public void TheSameContent_GivesTheSameBytes()
    {
        var first = new MemoryStream();
        var second = new MemoryStream();

        BlockWriter.Write(first, position: 0, Pattern(1_000));
        BlockWriter.Write(second, position: 0, Pattern(1_000));

        Assert.Equal(first.ToArray(), second.ToArray());
    }

    private static byte[] Pattern(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
        {
            bytes[i] = (byte)(i % 251);
        }

        return bytes;
    }
}
