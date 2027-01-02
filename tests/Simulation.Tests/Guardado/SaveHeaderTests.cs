using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 006: the header of the file and reading it without touching the state.
public class SaveHeaderTests
{
    // Mark (4), format version (4) and length of the header (4).
    private const int VersionOffset = 4;
    private const int LengthOffset = 8;
    private const int PrefixBytes = 12;
    private const int HashBytes = 8;

    [Fact]
    public void ReadHeader_GivesEveryFieldBack()
    {
        var header = Header();

        var read = SaveHeaderCodec.ReadHeader(new MemoryStream(Written(header)));

        Assert.Equal(header.GameVersion, read.GameVersion);
        Assert.Equal(header.SeedText, read.SeedText);
        Assert.Equal(header.GeneratorVersion, read.GeneratorVersion);
        Assert.Equal(header.ValleyHash, read.ValleyHash);
        Assert.Equal(header.MapSideCells, read.MapSideCells);
        Assert.Equal(header.ChunkSideCells, read.ChunkSideCells);
        Assert.Equal(header.RandomVersion, read.RandomVersion);
        Assert.Equal(header.RollPurposes, read.RollPurposes);
        Assert.Equal(header.DetMathVersion, read.DetMathVersion);
        Assert.Equal(header.DataHash, read.DataHash);
        Assert.Equal(header.SchemaVersions, read.SchemaVersions);
        Assert.Equal(header.WorldStepSeconds, read.WorldStepSeconds);
        Assert.Equal(header.SubstepsPerNaturalDay, read.SubstepsPerNaturalDay);
        Assert.Equal(header.WaterDelaySteps, read.WaterDelaySteps);
        Assert.Equal(header.Step, read.Step);
        Assert.Equal(header.Finished, read.Finished);
    }

    [Fact]
    public void ReadHeader_GivesTheModsInLoadOrderWithTheirFingerprints()
    {
        var header = Header();

        var read = SaveHeaderCodec.ReadHeader(new MemoryStream(Written(header)));

        Assert.Equal(["zeta", "alpha"], read.Mods.Select(mod => mod.Id));
        Assert.Equal(["2.0.1", "1.0.0"], read.Mods.Select(mod => mod.Version));
        Assert.Equal(Fingerprint(7), read.Mods[0].Fingerprint.ToArray());
        Assert.Equal(Fingerprint(9), read.Mods[1].Fingerprint.ToArray());
    }

    [Fact]
    public void ReadHeader_StopsAtTheEndOfTheHeader()
    {
        var written = Written(Header());
        var stream = new MemoryStream([.. written, 1, 2, 3]);

        SaveHeaderCodec.ReadHeader(stream);

        Assert.Equal(written.Length, stream.Position);
    }

    [Fact]
    public void Write_FramesTheHeaderWithMarkVersionLengthAndHash()
    {
        var written = Written(Header());

        Assert.Equal("TGSV"u8.ToArray(), written[..VersionOffset]);
        Assert.Equal(SaveHeaderCodec.FormatVersion, ReadInt32(written, VersionOffset));
        Assert.Equal(written.Length - PrefixBytes - HashBytes, ReadInt32(written, LengthOffset));
        Assert.Equal(
            XxHash64.Hash(written.AsSpan(..^HashBytes), seed: 0),
            BinaryPrimitives.ReadUInt64LittleEndian(written.AsSpan(written.Length - HashBytes)));
    }

    [Fact]
    public void Write_GivesTheSameBytesForTheSameState()
    {
        var reordered = Header() with
        {
            RollPurposes = [.. Header().RollPurposes.Reverse()],
            SchemaVersions = [.. Header().SchemaVersions.Reverse()],
            AbsentSystems = [.. Header().AbsentSystems.Reverse()],
        };

        Assert.Equal(Written(Header()), Written(Header()));
        Assert.Equal(Written(Header()), Written(reordered));
    }

    [Theory]
    [InlineData(SaveHeaderCodec.FormatVersion + 1, true)]
    [InlineData(int.MaxValue, true)]
    [InlineData(0, false)]
    public void ReadHeader_TellsAnIntactSaveOfAnotherVersionFromADamagedOne(int version, bool newer)
    {
        var bytes = Written(Header());
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(VersionOffset), version);
        Rehash(bytes);

        var error = Assert.Throws<UnsupportedSaveVersionException>(() => Read(bytes));

        Assert.Equal(version, error.SavedVersion);
        Assert.Equal(newer, error.IsNewer);
    }

    // The mark, the version, the length, the header and the hash itself.
    [Theory]
    [InlineData(0)]
    [InlineData(VersionOffset)]
    [InlineData(LengthOffset)]
    [InlineData(PrefixBytes)]
    [InlineData(-1)]
    public void ReadHeader_RejectsAChangedByteAsDamaged(int offset)
    {
        var bytes = Written(Header());
        bytes[offset < 0 ? bytes.Length + offset : offset] ^= 0x01;

        Assert.Throws<InvalidDataException>(() => Read(bytes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(PrefixBytes - 1)]
    [InlineData(PrefixBytes + 1)]
    public void ReadHeader_RejectsATruncatedFileAsDamaged(int length) =>
        Assert.Throws<InvalidDataException>(() => Read(Written(Header())[..length]));

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void ReadHeader_RejectsAnImpossibleLength(int length)
    {
        var bytes = Written(Header());
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(LengthOffset), length);

        Assert.Throws<InvalidDataException>(() => Read(bytes));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(32)]
    public void ReadHeader_RejectsAnotherChunkSide(int side)
    {
        var bytes = HandWrittenHeader.Frame(Header() with { ChunkSideCells = side });

        Assert.Throws<InvalidDataException>(() => Read(bytes));
    }

    // guardado-y-carga 021: what a load needs to mount the same game.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadHeader_GivesBackTheRiverAndTheAbsentSystemsInOrdinalOrder(bool river)
    {
        var header = Header() with { River = river, AbsentSystems = ["alerts", "Work", "climate"] };

        var read = Read(Written(header));

        Assert.Equal(river, read.River);
        Assert.Equal(["Work", "alerts", "climate"], read.AbsentSystems);
    }

    [Fact]
    public void ReadHeader_GivesBackAnEmptyListOfAbsentSystems()
    {
        var read = Read(Written(Header() with { AbsentSystems = [] }));

        Assert.Empty(read.AbsentSystems);
        Assert.True(read.River);
    }

    // guardado-y-carga 018: the codec does not write what it would reject.
    [Theory]
    [MemberData(nameof(OutOfRange))]
    public void Write_RejectsAFieldOutOfRangeAndWritesNothing(string field)
    {
        var destination = new MemoryStream();

        var error = Assert.Throws<ArgumentException>(
            () => SaveHeaderCodec.Write(destination, With(field)));

        Assert.Contains(field, error.Message, StringComparison.Ordinal);
        Assert.Equal(0, destination.Length);
    }

    // guardado-y-carga 018: an intact header with an impossible value is damaged. The chunk side is above.
    [Theory]
    [InlineData(nameof(SaveHeader.Step))]
    [InlineData(nameof(SaveHeader.MapSideCells))]
    [InlineData(nameof(SaveHeader.WorldStepSeconds))]
    [InlineData(nameof(SaveHeader.SubstepsPerNaturalDay))]
    [InlineData(nameof(SaveHeader.WaterDelaySteps))]
    public void ReadHeader_RejectsAFieldOutOfRange(string field)
    {
        var bytes = HandWrittenHeader.Frame(With(field));

        var error = Assert.Throws<InvalidDataException>(() => Read(bytes));

        Assert.Contains(field, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadHeader_TakesTheLowestValuesInRange()
    {
        var lowest = Header() with
        {
            Step = 0,
            MapSideCells = 1,
            WorldStepSeconds = 1,
            SubstepsPerNaturalDay = 1,
            WaterDelaySteps = 1,
        };

        var read = Read(Written(lowest));

        Assert.Equal((0L, 1, 1), (read.Step, read.MapSideCells, read.WorldStepSeconds));
        Assert.Equal((1, 1), (read.SubstepsPerNaturalDay, read.WaterDelaySteps));
    }

    // guardado-y-carga 018: a header is read whole, as a section is.
    [Fact]
    public void ReadHeader_RejectsBytesLeftAfterTheLastField()
    {
        var written = Written(Header());
        byte[] longer = [.. written[..^HashBytes], 0, .. new byte[HashBytes]];
        BinaryPrimitives.WriteInt32LittleEndian(
            longer.AsSpan(LengthOffset), ReadInt32(written, LengthOffset) + 1);
        Rehash(longer);

        Assert.Throws<InvalidDataException>(() => Read(longer));
    }

    public static TheoryData<string> OutOfRange() => new(
        nameof(SaveHeader.ChunkSideCells),
        nameof(SaveHeader.Step),
        nameof(SaveHeader.MapSideCells),
        nameof(SaveHeader.WorldStepSeconds),
        nameof(SaveHeader.SubstepsPerNaturalDay),
        nameof(SaveHeader.WaterDelaySteps));

    // The first value past the limit of each field.
    private static SaveHeader With(string field) => field switch
    {
        nameof(SaveHeader.ChunkSideCells) => Header() with { ChunkSideCells = 32 },
        nameof(SaveHeader.Step) => Header() with { Step = -1 },
        nameof(SaveHeader.MapSideCells) => Header() with { MapSideCells = 0 },
        nameof(SaveHeader.WorldStepSeconds) => Header() with { WorldStepSeconds = 0 },
        nameof(SaveHeader.SubstepsPerNaturalDay) => Header() with { SubstepsPerNaturalDay = 0 },
        nameof(SaveHeader.WaterDelaySteps) => Header() with { WaterDelaySteps = 0 },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
    };

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    [InlineData(33)]
    public void Write_RejectsAFingerprintOfAnotherSize(int size)
    {
        var header = Header() with { Mods = [new SavedMod("zeta", "1.0.0", new byte[size])] };
        var destination = new MemoryStream();

        Assert.Throws<ArgumentException>(() => SaveHeaderCodec.Write(destination, header));
        Assert.Equal(0, destination.Length);
    }

    // The autonomous terrain flag is the last byte of the header.
    [Fact]
    public void Header_SaysTheTerrainIsNotStandalone()
    {
        var bytes = Written(Header());
        var flag = bytes.Length - HashBytes - 1;
        Assert.Equal(0, bytes[flag]);

        bytes[flag] = 1;
        Rehash(bytes);

        Assert.Throws<InvalidDataException>(() => Read(bytes));
    }

    private static SaveHeader Header() => new()
    {
        GameVersion = "0.1.0",
        SeedText = "valle del río",
        GeneratorVersion = 3,
        ValleyHash = 0xFEDC_BA98_7654_3210,
        MapSideCells = 2048,
        ChunkSideCells = 16,
        RandomVersion = 1,
        RollPurposes = ["game.founder", "lifecycle.death@2"],
        DetMathVersion = 1,
        DataHash = "ab12",
        SchemaVersions = [new("crops", 2), new("world_time", 1)],
        Mods = [new("zeta", "2.0.1", Fingerprint(7)), new("alpha", "1.0.0", Fingerprint(9))],
        WorldStepSeconds = 60,
        SubstepsPerNaturalDay = 1440,
        WaterDelaySteps = 8,
        Step = 123_456_789_012,
        Finished = true,
        River = true,
        AbsentSystems = ["campsite", "founders"],
    };

    private static byte[] Fingerprint(byte value) => Enumerable.Repeat(value, 32).ToArray();

    private static byte[] Written(SaveHeader header)
    {
        var stream = new MemoryStream();
        SaveHeaderCodec.Write(stream, header);
        return stream.ToArray();
    }

    private static SaveHeader Read(byte[] bytes) => SaveHeaderCodec.ReadHeader(new MemoryStream(bytes));

    private static int ReadInt32(byte[] bytes, int offset) =>
        BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));

    private static void Rehash(byte[] bytes) => BinaryPrimitives.WriteUInt64LittleEndian(
        bytes.AsSpan(bytes.Length - HashBytes), XxHash64.Hash(bytes.AsSpan(..^HashBytes), seed: 0));
}
