using System;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 007: the layout of the save file (ADR-0012 D4), on a stream in memory.
public class SaveFileLayoutTests
{
    // CA-GUA007-1: the order and the content of D4, and the footer with the total and per system hashes.
    [Fact]
    public void WrittenAndRead_KeepsTheContentAndTheHashes()
    {
        var content = SaveFiles.Content();

        var read = SaveFiles.Read(SaveFiles.Written(content));

        Assert.Equal(content.Header.SeedText, read.Header.SeedText);
        Assert.Equal(content.Header.Step, read.Header.Step);
        Assert.Equal(SaveFiles.Metadata, Text(read.Metadata));
        Assert.Equal(["commands", "loop.clock", "stock"], read.StateSections.Select(section => section.SystemId));
        Assert.Equal(["queue", "clock", "grain"], read.StateSections.Select(section => Text(section.State)));
        Assert.Equal([2, 1, 3], read.StateSections.Select(section => section.StateVersion));
        Assert.Equal("orders", Text(read.CommandLog!.State));
        Assert.Equal("camera", Text(read.Presentation!.State));
        Assert.Equal(content.Hash.Total, read.Hash.Total);
        Assert.Equal(content.Hash.Systems, read.Hash.Systems);
        Assert.Empty(read.Warnings);
    }

    [Fact]
    public void Written_FollowsTheOrderOfTheDecision()
    {
        var bytes = SaveFiles.Written(SaveFiles.Content());

        int[] positions =
        [
            .. new[] { SaveFiles.Metadata, "queue", "clock", "grain", "orders", "camera" }
                .Select(text => SaveFiles.PositionOf(bytes, text)),
        ];

        Assert.All(positions, position => Assert.True(position > 0));
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public void ADestinationThatCannotSeek_IsWrittenInOnePass()
    {
        var destination = new AppendOnlyStream();

        SaveFileWriter.Write(destination, SaveFiles.Content());

        Assert.Equal(SaveFiles.Written(SaveFiles.Content()), destination.Bytes);
    }

    [Fact]
    public void ASaveThatDoesNotStartAtTheBeginningOfTheStream_IsRead()
    {
        var stream = new MemoryStream();
        stream.Write("before"u8);
        SaveFileWriter.Write(stream, SaveFiles.Content());
        stream.Position = "before"u8.Length;

        var read = SaveFileReader.Read(stream);

        Assert.Equal("grain", Text(read.StateSections[2].State));
    }

    // CA-GUA007-2: without a valid tail the file is cut short.
    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(40)]
    public void ATruncatedFile_IsRejected(int missing)
    {
        var bytes = SaveFiles.Written(SaveFiles.Content());

        Assert.Throws<InvalidDataException>(() => SaveFiles.Read(bytes[..^missing]));
    }

    [Fact]
    public void ADamagedIndex_IsRejected()
    {
        var bytes = SaveFiles.Written(SaveFiles.Content());
        bytes[^20] ^= 1;

        Assert.Throws<InvalidDataException>(() => SaveFiles.Read(bytes));
    }

    [Theory]
    [InlineData("queue", "commands")]
    [InlineData("grain", "stock")]
    public void ADamagedStateSection_IsRejectedByName(string content, string section)
    {
        var bytes = SaveFiles.Damaged(content);

        var error = Assert.Throws<InvalidDataException>(() => SaveFiles.Read(bytes));

        Assert.Contains(section, error.Message, StringComparison.Ordinal);
    }

    // CA-GUA007-3: what is outside the hash never stops the load.
    [Fact]
    public void ADamagedPresentation_IsLeftOutAndReported()
    {
        var read = SaveFiles.Read(SaveFiles.Damaged("camera"));

        Assert.Null(read.Presentation);
        Assert.Equal([SaveWarning.PresentationLost], read.Warnings);
        Assert.Equal("orders", Text(read.CommandLog!.State));
    }

    [Fact]
    public void ADamagedCommandLog_IsLeftOutAndReported()
    {
        var read = SaveFiles.Read(SaveFiles.Damaged("orders"));

        Assert.Null(read.CommandLog);
        Assert.Equal([SaveWarning.CommandLogLost], read.Warnings);
        Assert.Equal("camera", Text(read.Presentation!.State));
    }

    [Fact]
    public void AMissingPresentation_IsReported()
    {
        var read = SaveFiles.Read(SaveFiles.Written(SaveFiles.Content() with { Presentation = null }));

        Assert.Null(read.Presentation);
        Assert.Equal([SaveWarning.PresentationLost], read.Warnings);
    }

    // CA-GUA007-4.
    [Theory]
    [InlineData("stock")]
    [InlineData(SideSectionIds.Presentation)]
    public void TwoSectionsWithTheSameId_CannotBeWritten(string repeated)
    {
        var content = SaveFiles.Content();
        content = content with
        {
            StateSections = [.. content.StateSections, SaveFiles.Section(repeated, 1, "again")],
        };
        var destination = new MemoryStream();

        Assert.Throws<InvalidOperationException>(() => SaveFileWriter.Write(destination, content));
        Assert.Equal(0, destination.Length);
    }

    // CA-GUA007-5: the index gives absolute positions, so the metadata is nobody's way to the rest.
    [Fact]
    public void ADamagedMetadataBlock_DoesNotHideTheSections()
    {
        var bytes = SaveFiles.Written(SaveFiles.Content());
        var metadata = SaveFiles.PositionOf(bytes, SaveFiles.Metadata);
        bytes.AsSpan(metadata, SaveFiles.Metadata.Length).Fill(0xFF);

        var read = SaveFiles.Read(bytes);

        Assert.Equal("grain", Text(read.StateSections[2].State));
        Assert.NotEqual(SaveFiles.Metadata, Text(read.Metadata));
    }

    [Fact]
    public void TwoSavesOfTheSameContent_GiveTheSameBytes()
    {
        var first = SaveFiles.Written(SaveFiles.Content());

        Assert.Equal(first, SaveFiles.Written(SaveFiles.Content()));
    }

    private static string Text(ReadOnlyMemory<byte> bytes) => Encoding.UTF8.GetString(bytes.Span);

    private sealed class AppendOnlyStream : Stream
    {
        private readonly MemoryStream _written = new();

        public byte[] Bytes => _written.ToArray();

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => _written.Write(buffer, offset, count);
    }
}

/// <summary>A small save file, with texts as content so that its parts can be found in the bytes.</summary>
internal static class SaveFiles
{
    public const string Metadata = "menu data";

    public static SaveFileContent Content() => new()
    {
        Header = new SaveHeader
        {
            GameVersion = "0.1.0",
            SeedText = "valley",
            GeneratorVersion = 1,
            ValleyHash = 42,
            MapSideCells = 1_024,
            ChunkSideCells = 16,
            RandomVersion = 1,
            RollPurposes = [],
            DetMathVersion = 1,
            DataHash = "abc",
            SchemaVersions = [],
            Mods = [],
            WorldStepSeconds = 60,
            SubstepsPerNaturalDay = 24,
            WaterDelaySteps = 8,
            Step = 20,
            Finished = false,
            River = true,
            AbsentSystems = [],
        },
        Metadata = Encoding.UTF8.GetBytes(Metadata),

        // Out of order on purpose: the writer puts them in ordinal order.
        StateSections = [Section("stock", 3, "grain"), Section("commands", 2, "queue"), Section("loop.clock", 1, "clock")],
        Hash = new StateHash(7, [new SystemHash("commands", 1), new SystemHash("loop.clock", 2), new SystemHash("stock", 3)]),
        CommandLog = Section(SideSectionIds.CommandLog, 1, "orders"),
        Presentation = Section(SideSectionIds.Presentation, 1, "camera"),
    };

    public static StateSection Section(string id, int version, string content) =>
        new(id, version, Encoding.UTF8.GetBytes(content));

    public static byte[] Written(SaveFileContent content)
    {
        var stream = new MemoryStream();
        SaveFileWriter.Write(stream, content);
        return stream.ToArray();
    }

    public static SaveFile Read(byte[] bytes) => SaveFileReader.Read(new MemoryStream(bytes));

    public static int PositionOf(byte[] bytes, string text) => bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text));

    /// <summary>The usual file with one byte changed where <paramref name="content"/> is.</summary>
    public static byte[] Damaged(string content)
    {
        var bytes = Written(Content());
        bytes[PositionOf(bytes, content)] ^= 1;
        return bytes;
    }
}
