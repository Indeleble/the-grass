using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 012: a newer save, an older one that is no longer admitted and a damaged one.
public class FormatVersionTests
{
    // The frame of the header: mark, version, length, header and hash.
    private const int VersionOffset = 4;
    private const int LengthOffset = 8;
    private const int PrefixBytes = 12;
    private const int HashBytes = 8;

    [Fact]
    public void ASaveOfThisVersion_IsRead()
    {
        var result = Read(SaveFiles.Written(SaveFiles.Content()));

        Assert.Equal(LoadStatus.Read, result.Status);
        Assert.Equal("valley", result.File!.Header.SeedText);
        Assert.Null(result.Detail);
    }

    // CA-35 and CA-GUA012-2: an intact frame of another number, whose header is not looked into.
    [Theory]
    [InlineData(SaveHeaderCodec.FormatVersion + 1, LoadStatus.NewerVersion)]
    [InlineData(int.MaxValue, LoadStatus.NewerVersion)]
    [InlineData(SaveHeaderCodec.FormatVersion - 1, LoadStatus.OlderVersionUnsupported)]
    [InlineData(int.MinValue, LoadStatus.OlderVersionUnsupported)]
    public void AnotherVersionWithAnIntactFrame_IsNotCalledDamaged(int version, LoadStatus expected)
    {
        var bytes = OfVersion(version, intact: true);

        var result = Read(bytes);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.File);
        Assert.False(string.IsNullOrEmpty(result.Detail));
    }

    // guardado-y-carga 021: the header of version 1 says neither the river nor the absent systems.
    [Fact]
    public void ASaveOfVersionOne_IsAnOlderOneAndNotADamagedOne() =>
        Assert.Equal(LoadStatus.OlderVersionUnsupported, Read(OfVersion(1, intact: true)).Status);

    [Theory]
    [InlineData(SaveHeaderCodec.FormatVersion + 1)]
    [InlineData(SaveHeaderCodec.FormatVersion)]
    [InlineData(SaveHeaderCodec.FormatVersion - 1)]
    public void AWrongHash_IsDamagedWhateverTheNumber(int version)
    {
        var result = Read(OfVersion(version, intact: false));

        Assert.Equal(LoadStatus.Damaged, result.Status);
        Assert.Null(result.File);
    }

    [Fact]
    public void ADamagedSection_IsDamaged()
    {
        var result = Read(SaveFiles.Damaged("grain"));

        Assert.Equal(LoadStatus.Damaged, result.Status);
        Assert.Contains("stock", result.Detail, StringComparison.Ordinal);
    }

    // CA-GUA012-1.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ASectionOfAnotherStateVersion_IsRejectedByNameAndNothingIsImported(int version)
    {
        var source = new FakeWorld();
        source.RunTo(3);
        var save = source.Save();
        var changed = new StateSectionSet(
            save.Step,
            save.Sections.Select(section => section.SystemId == "stock"
                ? section with { StateVersion = version }
                : section).ToList(),
            save.Hash);
        var target = new FakeWorld();
        var before = target.Runner.HashState();

        var error = Assert.Throws<InvalidDataException>(
            () => SaveCoordinator.Restore(changed, target.World, new FakeWorld.NoContext()));

        Assert.Contains("stock", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, target.Runner.HashState());
    }

    private static LoadResult Read(byte[] bytes) => FormatVersionCheck.Read(new MemoryStream(bytes));

    /// <summary>A save whose frame says another version and whose header no version could understand.</summary>
    private static byte[] OfVersion(int version, bool intact)
    {
        var bytes = SaveFiles.Written(SaveFiles.Content());
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(LengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(VersionOffset), version);
        bytes.AsSpan(PrefixBytes, length).Fill(0xAB);
        var hash = XxHash64.Hash(bytes.AsSpan(0, PrefixBytes + length), seed: 0);
        BinaryPrimitives.WriteUInt64LittleEndian(
            bytes.AsSpan(PrefixBytes + length, HashBytes), intact ? hash : hash ^ 1);
        return bytes;
    }
}
