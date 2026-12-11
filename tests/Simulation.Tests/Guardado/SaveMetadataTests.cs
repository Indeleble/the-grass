using System;
using System.Buffers.Binary;
using System.IO;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 011: the metadata block of the list of saves, with its own check and version.
public class SaveMetadataTests
{
    private const int LengthOffset = sizeof(int);
    private const int ContentOffset = 2 * sizeof(int);
    private const int HashBytes = sizeof(ulong);

    // CA-GUA011-1.
    [Theory]
    [InlineData(SaveKind.Manual)]
    [InlineData(SaveKind.Automatic)]
    public void ABlock_IsReadBackWithoutChanges(SaveKind kind)
    {
        var metadata = Metadata() with { Kind = kind };

        Assert.Equal(metadata, SaveMetadataCodec.TryRead(SaveMetadataCodec.Write(metadata)));
    }

    [Fact]
    public void ABlock_HasVersionLengthContentAndHash()
    {
        var frame = SaveMetadataCodec.Write(Metadata());

        Assert.Equal(SaveMetadataCodec.Version, BinaryPrimitives.ReadInt32LittleEndian(frame));
        var length = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(LengthOffset));
        Assert.Equal(ContentOffset + length + HashBytes, frame.Length);
        Assert.Equal(
            XxHash64.Hash(frame.AsSpan(..^HashBytes), seed: 0),
            BinaryPrimitives.ReadUInt64LittleEndian(frame.AsSpan(frame.Length - HashBytes)));
    }

    // CA-25 (format): the fields are read from the header on, without loading the game.
    [Fact]
    public void TheList_ReadsHeaderAndMetadataAndNothingElse()
    {
        var content = SaveFiles.Content() with { Metadata = SaveMetadataCodec.Write(Metadata()) };
        var stream = new MemoryStream(SaveFiles.Written(content));

        var header = SaveHeaderCodec.ReadHeader(stream);
        var headerBytes = stream.Position;
        var metadata = SaveMetadataCodec.TryRead(stream);

        Assert.Equal("valley", header.SeedText);
        Assert.Equal(Metadata(), metadata);
        Assert.Equal(headerBytes + content.Metadata.Length, stream.Position);
    }

    // CA-31 (format): damaged data, sound rest: "no data" and the game loads.
    [Fact]
    public void DamagedMetadataInAFile_GivesNoDataAndTheGameLoads()
    {
        var frame = SaveMetadataCodec.Write(Metadata());
        var bytes = SaveFiles.Written(SaveFiles.Content() with { Metadata = frame });
        var start = bytes.AsSpan().IndexOf(frame);
        bytes[start + ContentOffset] ^= 1;

        var read = SaveFiles.Read(bytes);

        Assert.Null(SaveMetadataCodec.TryRead(read.Metadata));
        Assert.Equal(3, read.StateSections.Count);
    }

    // CA-GUA011-2.
    [Fact]
    public void AWrongHash_GivesNoData()
    {
        var frame = SaveMetadataCodec.Write(Metadata());
        frame[^1] ^= 1;

        AssertNoData(frame);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(SaveMetadataCodec.Version + 1)]
    public void AnUnknownVersion_GivesNoData(int version)
    {
        var frame = SaveMetadataCodec.Write(Metadata());
        BinaryPrimitives.WriteInt32LittleEndian(frame, version);

        AssertNoData(Rehashed(frame));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    [InlineData(10_000)]
    public void AnImpossibleLength_GivesNoData(int length)
    {
        var frame = SaveMetadataCodec.Write(Metadata());
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(LengthOffset), length);

        AssertNoData(frame);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(ContentOffset + 4)]
    public void ABlockCutShort_GivesNoData(int length)
    {
        AssertNoData(SaveMetadataCodec.Write(Metadata())[..length]);
    }

    [Fact]
    public void ContentThatTheCanonicalReaderRejects_GivesNoData()
    {
        var frame = SaveMetadataCodec.Write(Metadata());

        // The first field is the name: a length it cannot have.
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(ContentOffset), int.MaxValue);

        AssertNoData(Rehashed(frame));
    }

    [Fact]
    public void AnUnknownKind_GivesNoData()
    {
        var frame = SaveMetadataCodec.Write(Metadata() with { Kind = (SaveKind)9 });

        AssertNoData(frame);
    }

    private static void AssertNoData(byte[] frame)
    {
        Assert.Null(SaveMetadataCodec.TryRead(frame));
        Assert.Null(SaveMetadataCodec.TryRead(new MemoryStream(frame)));
    }

    private static byte[] Rehashed(byte[] frame)
    {
        var hash = XxHash64.Hash(frame.AsSpan(..^HashBytes), seed: 0);
        BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(frame.Length - HashBytes), hash);
        return frame;
    }

    private static SaveMetadata Metadata() => new()
    {
        Name = "Autumn harvest",
        Kind = SaveKind.Manual,
        GameId = "g-1",
        Year = 3,
        SeasonId = "autumn",
        Day = 7,
        SecondOfDay = (15 * 3_600) + (20 * 60),
        Population = 12,
    };
}
