using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The records, masks and marks of the channels as the GPU holds them (obras hidráulicas 011; ADR-0020 D3, TFx).
/// </summary>
public sealed class GpuChannelRecordsTests
{
    private const int BedUnits = 1_000;
    private const int RecordBytes = GpuChannelRecords.RecordWords * sizeof(uint);
    private static readonly GridShape Shape = new(48, 48, 16);
    private static readonly ChannelFace Ditch = new(50, 3_000, 141, 1_000, false);

    [Fact]
    public void Record_OfAFaceOf1414Mm_HasLength141InBits0To8()
    {
        var records = NewRecords();
        var row = new FaceChannelRow(East(5, 5), 50, 3_000, 1_414, 1_000, false);

        records.Apply([], [new ChannelEdit(row.Face, ChannelQuantisation.Of(row, 100))]);

        var record = records.RecordsOf(0);
        Assert.Equal(141u, record[3] & 0x1FF);
        Assert.Equal(50u | (3_000u << 8), record[1]);
        Assert.Equal(0u, record[2]);
    }

    // The ditch of the cell: its depth below the bed in 0.1 mm and its area in cm², split in two fields.
    [Fact]
    public void Record_CarriesTheDitchOfTheCell()
    {
        var records = NewRecords();

        records.Apply([], [new ChannelEdit(East(5, 5), Ditch), new ChannelEdit(South(5, 5), Ditch)]);

        var record = records.RecordsOf(0).Take(GpuChannelRecords.RecordWords).ToArray();
        var area = ((record[0] & 0x3FF) << 9) | ((record[3] >> 18) & 0x1FF);
        Assert.Equal(3_000u, record[0] >> 10);
        Assert.Equal((uint)((2 * 50 * 141) / 2), area);
    }

    // Obras hidráulicas 054: in the last three bits of the word of the lengths, and the rest of the word stays.
    [Theory]
    [InlineData(1_000, 2)]
    [InlineData(0, 1)]
    public void Record_CarriesHowManyFacesShareTheWater(int opening, uint carriers)
    {
        var records = NewRecords();

        records.Apply(
            [],
            [
                new ChannelEdit(East(5, 5), Ditch),
                new ChannelEdit(South(5, 5), Ditch with { OpeningPermille = (ushort)opening }),
            ]);

        var lengths = records.RecordsOf(0)[3];
        Assert.Equal(carriers, lengths >> 29);
        Assert.Equal((141u, 141u), (lengths & 0x1FF, (lengths >> 9) & 0x1FF));
        Assert.Equal(opening == 0 ? 2u : 0u, (lengths >> 27) & 3);
    }

    [Fact]
    public void Length511_IsPacked_And512Throws()
    {
        var records = NewRecords();
        records.ThrowIfUnsupported([new ChannelEdit(East(1, 1), Ditch with { LengthCm = 511 })]);
        records.Apply([], [new ChannelEdit(East(1, 1), Ditch with { LengthCm = 511 })]);

        Assert.Equal(511u, records.RecordsOf(0)[3] & 0x1FF);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => records.ThrowIfUnsupported([new ChannelEdit(East(1, 1), Ditch with { LengthCm = 512 })]));
    }

    public static TheoryData<int, int, int, bool> Unsupported => new()
    {
        { 201, 3_000, 1_000, false },
        { 50, -8_388_609, 1_000, false },
        { 50, 8_388_608, 1_000, false },
        { 50, 3_000, 500, false },
        { 50, 3_000, 1_000, true },
    };

    // What the 16 bytes cannot say is refused, never dropped.
    [Theory]
    [MemberData(nameof(Unsupported))]
    public void WhatTheRecordCannotHold_IsRefused(int width, int bed, int opening, bool conduit)
    {
        var channel = new ChannelFace((ushort)width, bed, 141, (ushort)opening, conduit);

        var error = Record.Exception(() => NewRecords().ThrowIfUnsupported([new ChannelEdit(East(1, 1), channel)]));

        Assert.True(error is ArgumentOutOfRangeException or NotSupportedException, $"{error}");
    }

    // The bed of a row is negative where it lies above the cell, as in a mouth (obras hidráulicas 038).
    [Theory]
    [InlineData(-50_000)]
    [InlineData(-7_000)]
    [InlineData(0)]
    [InlineData(15_000)]
    [InlineData(30_000)]
    public void ASignedBed_GoesAndComesBackExactly(int bed)
    {
        ChannelEdit[] edits =
        [
            new(East(5, 5), Ditch with { WidthCm = 20, BedUnits = bed }),
            new(South(5, 5), Ditch with { WidthCm = 100, BedUnits = bed }),
        ];
        var records = NewRecords();

        records.ThrowIfUnsupported(edits);
        records.Apply([], edits);

        var headers = Headers(records);
        Assert.Equal(
            edits.Select(edit => (edit.Face, edit.Channel!.Value)),
            GpuChannelRecords.Decode(Shape, headers, Lay(records, headers)));
        Assert.Equal(20u | (uint)(bed << 8), records.RecordsOf(0)[1]);
    }

    [Theory]
    [InlineData(200, 3_000)]
    [InlineData(50, -8_388_608)]
    [InlineData(50, 8_388_607)]
    public void TheEdgesOfTheFaceWord_AreAccepted(int width, int bed) => NewRecords().ThrowIfUnsupported(
        [new ChannelEdit(East(1, 1), Ditch with { WidthCm = (ushort)width, BedUnits = bed })]);

    [Theory]
    [InlineData(201, 3_000, "width")]
    [InlineData(50, -8_388_609, "bed")]
    [InlineData(50, 8_388_608, "bed")]
    public void BeyondTheFaceWord_IsRefusedWithItsReason(int width, int bed, string reason)
    {
        var channel = Ditch with { WidthCm = (ushort)width, BedUnits = bed };

        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => NewRecords().ThrowIfUnsupported([new ChannelEdit(East(1, 1), channel)]));

        Assert.Contains($"The face record holds a {reason}", error.Message, StringComparison.Ordinal);
    }

    // The floor of the ditch is that of the twin (037): a hollow holds its water as before, with no capacity.
    [Fact]
    public void TheHollowCellOfAMouth_HasNoDitchBelowIt()
    {
        var bed = Enumerable.Repeat(new Elevation(BedUnits), Shape.CellCount).ToArray();
        bed[Cell(5, 5).Value] = new Elevation(BedUnits - 10_000);
        var records = new GpuChannelRecords(Shape, bed);

        records.Apply([], [new ChannelEdit(East(5, 5), Ditch with { BedUnits = -7_000 })]);

        var hollow = records.RecordsOf(0);
        Assert.Equal(0u, hollow[0] >> 10);
    }

    // The depth of the ditch has 22 bits: on flat ground it is the bed of its deepest face.
    [Fact]
    public void ADitchAtTheDeepestOfItsWord_GoesExactly_AndOneDeeperThrows()
    {
        const int deepest = 4_194_303;
        var records = NewRecords();

        records.Apply([], [new ChannelEdit(East(5, 5), Ditch with { BedUnits = deepest })]);

        Assert.Equal((uint)deepest, records.RecordsOf(0)[0] >> 10);
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => NewRecords().Apply(
            [], [new ChannelEdit(East(5, 5), Ditch with { BedUnits = deepest + 1 })]));
        Assert.Contains("The ditch record holds a depth", error.Message, StringComparison.Ordinal);
    }

    // The ground beside a ditch may still rise after it is dug.
    [Fact]
    public void ARiseThatLeavesTheDitchTooDeep_Throws()
    {
        var records = NewRecords();
        records.Apply([], [new ChannelEdit(East(5, 5), Ditch with { BedUnits = 4_194_303 })]);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => records.Apply([new BedElevationEdit(Cell(6, 5), new Elevation(BedUnits + 1))], []));
    }

    [Fact]
    public void FaceBeyondTheMap_IsRefused() => Assert.Throws<ArgumentOutOfRangeException>(
        () => NewRecords().ThrowIfUnsupported([new ChannelEdit(new FaceIndex(Shape.FaceCount), Ditch)]));

    [Fact]
    public void Masks_Marks_AndTable_MatchTheDitchCells_After100Edits()
    {
        var records = NewRecords();
        var table = new SortedDictionary<int, ChannelFace>();
        var bed = Enumerable.Repeat((long)BedUnits * 4, Shape.CellCount).ToArray();
        var ditches = new DitchCells(Shape, bed, table);
        var random = new Random(11);
        for (var i = 0; i < 100; i++)
        {
            var edit = RandomEdit(random, table);
            if (edit.Channel is { } channel)
            {
                table[edit.Face.Value] = channel;
            }
            else
            {
                table.Remove(edit.Face.Value);
            }

            ditches.UpdateFace(edit.Face);
            records.Apply([], [edit]);
        }

        var headers = Headers(records);
        for (var chunk = 0; chunk < Shape.ChunkCount; chunk++)
        {
            Assert.Equal(ditches.IsMarked(chunk) ? 1u : 0u, headers[(chunk * GpuChannelRecords.HeaderWords) + 11]);
            Assert.Equal(CellsWithDitch(ditches, chunk), MaskedCells(headers, chunk));
        }

        var decoded = GpuChannelRecords.Decode(Shape, headers, Lay(records, headers));
        Assert.Equal(table.Select(pair => (new FaceIndex(pair.Key), pair.Value)), decoded);
    }

    // Every record an edit can change is written again: the table that grew edit by edit is that built at once.
    [Fact]
    public void Records_After200EditsOfChannelsAndBed_AreThoseBuiltAtOnce()
    {
        var records = NewRecords();
        var table = new SortedDictionary<int, ChannelFace>();
        var bed = Enumerable.Repeat(new Elevation(BedUnits), Shape.CellCount).ToArray();
        var random = new Random(12);
        for (var i = 0; i < 200; i++)
        {
            var edit = RandomEdit(random, table);
            if (edit.Channel is { } channel)
            {
                table[edit.Face.Value] = channel;
            }
            else
            {
                table.Remove(edit.Face.Value);
            }

            var dug = new BedElevationEdit(
                new CellIndex(random.Next(Shape.CellCount)), new Elevation(BedUnits + random.Next(-500, 500)));
            bed[dug.Cell.Value] = dug.Bed;
            records.Apply([dug], [edit]);
        }

        var whole = new GpuChannelRecords(Shape, bed);
        whole.Apply([], [.. table.Select(pair => new ChannelEdit(new FaceIndex(pair.Key), pair.Value))]);

        Assert.All(Enumerable.Range(0, Shape.ChunkCount), chunk =>
        {
            Assert.Equal(whole.RecordsOf(chunk), records.RecordsOf(chunk));
            Assert.Equal(whole.HeaderOf(chunk)[1..], records.HeaderOf(chunk)[1..]);
        });
    }

    // CA of the upload: only the touched chunk and those within 2 cells change.
    [Fact]
    public void AnIsolatedEdit_UploadsOnlyItsChunk()
    {
        var records = NewRecords();
        records.Apply([], [.. Enumerable.Range(0, 40).Select(x => new ChannelEdit(East(x, 8), Ditch))]);

        var upload = records.Apply([], [new ChannelEdit(East(40, 40), Ditch)]);

        Assert.Equal([ChunkOf(40, 40)], upload.Blocks.Select(block => block.Chunk));
        Assert.Equal([ChunkOf(40, 40)], upload.Headers);
        Assert.Equal(2 * RecordBytes, upload.Blocks.Sum(block => block.Records * RecordBytes));
    }

    // A chunk whose cells with record change moves to another block: the flows of the others go with them.
    [Fact]
    public void ANewCell_MovesTheBlock_AndKeepsTheSlotsOfTheOthers()
    {
        var records = NewRecords();
        records.Apply([], [new ChannelEdit(East(5, 5), Ditch)]);
        var before = records.Faces().Single().Slot;

        var upload = records.Apply([], [new ChannelEdit(East(1, 1), Ditch)]);

        var block = Assert.Single(upload.Blocks);
        Assert.True(block.Moved);
        var after = records.Faces().Single(face => face.Face == East(5, 5)).Slot;
        var kept = Assert.Single(block.Kept);
        Assert.Equal(before / 2, kept.From);
        Assert.InRange(after / 2, kept.To, kept.To + kept.Count - 1);
        // The new face starts at rest with its block: nothing to still.
        var added = records.Faces().Single(face => face.Face == East(1, 1)).Slot / 2;
        Assert.False(added >= kept.To && added < kept.To + kept.Count);
        Assert.Empty(upload.StillSlots);
    }

    [Fact]
    public void RemovedAndShutFaces_AreStilled_AndAReshapedOneIsNot()
    {
        var records = NewRecords();
        records.Apply([], [new ChannelEdit(East(5, 5), Ditch), new ChannelEdit(South(5, 5), Ditch)]);
        var slot = records.Faces().First().Slot;

        var reshaped = records.Apply([], [new ChannelEdit(East(5, 5), Ditch with { LengthCm = 150 })]);
        var shut = records.Apply([], [new ChannelEdit(East(5, 5), Ditch with { OpeningPermille = 0 })]);
        var removed = records.Apply([], [ChannelEdit.Removal(South(5, 5))]);

        Assert.DoesNotContain(slot, reshaped.StillSlots);
        Assert.Contains(slot, shut.StillSlots);
        Assert.Contains(records.Faces().Single().Slot + 1, removed.StillSlots);
    }

    [Fact]
    public void ABedEdit_RewritesTheDitchesAround()
    {
        var records = NewRecords();
        records.Apply([], [new ChannelEdit(East(5, 5), Ditch)]);

        records.Apply([new BedElevationEdit(Cell(6, 5), new Elevation(BedUnits - 500))], []);

        Assert.Equal(3_500u, records.RecordsOf(0)[0] >> 10);
    }

    [Fact]
    public void Clear_ForgetsTheTable_AndUploadsEveryHeaderAgain()
    {
        var records = NewRecords();
        records.Apply([], [new ChannelEdit(East(5, 5), Ditch)]);

        records.Clear();
        var upload = records.Apply([], []);

        Assert.Empty(records.Faces());
        Assert.Equal(Enumerable.Range(0, Shape.ChunkCount), upload.Headers);
        Assert.All(Headers(records), word => Assert.Equal(0u, word));
    }

    private static GpuChannelRecords NewRecords() =>
        new(Shape, Enumerable.Repeat(new Elevation(BedUnits), Shape.CellCount).ToArray());

    private static CellIndex Cell(int x, int z) => new((z * Shape.WidthCells) + x);

    private static FaceIndex East(int x, int z) => new(Cell(x, z).Value * 2);

    private static FaceIndex South(int x, int z) => new((Cell(x, z).Value * 2) + 1);

    private static int ChunkOf(int x, int z) => Shape.ChunkOf(Cell(x, z)).Value;

    // Few faces, so that they are replaced, shut and removed too.
    private static ChannelEdit RandomEdit(Random random, SortedDictionary<int, ChannelFace> table)
    {
        var face = new FaceIndex(random.Next(64) * 61 % Shape.FaceCount);
        if (table.ContainsKey(face.Value) && random.Next(3) == 0)
        {
            return ChannelEdit.Removal(face);
        }

        return new ChannelEdit(face, new ChannelFace(
            (ushort)(random.Next(2) == 0 ? 50 : 100), random.Next(1_000, 30_000), (ushort)random.Next(1, 512),
            (ushort)(random.Next(4) == 0 ? 0 : 1_000), false));
    }

    private static uint[] Headers(GpuChannelRecords records) =>
        [.. Enumerable.Range(0, Shape.ChunkCount).SelectMany(records.HeaderOf)];

    // The records where each header says they are, as in the buffer of the GPU.
    private static uint[] Lay(GpuChannelRecords records, uint[] headers)
    {
        var buffer = new uint[Shape.CellCount * GpuChannelRecords.RecordWords * 2];
        for (var chunk = 0; chunk < Shape.ChunkCount; chunk++)
        {
            var first = (int)headers[chunk * GpuChannelRecords.HeaderWords] * GpuChannelRecords.RecordWords;
            records.RecordsOf(chunk).CopyTo(buffer, first);
        }

        return buffer;
    }

    private static int[] CellsWithDitch(DitchCells ditches, int chunk) =>
        [.. Enumerable.Range(0, Shape.CellCount).Where(cell =>
            Shape.ChunkOf(new CellIndex(cell)).Value == chunk && ditches.TryGet(new CellIndex(cell), out _))];

    private static int[] MaskedCells(uint[] headers, int chunk)
    {
        var side = Shape.ChunkSideCells;
        var origin = (((chunk / Shape.ChunksX) * side) * Shape.WidthCells) + ((chunk % Shape.ChunksX) * side);

        return [.. Enumerable.Range(0, side * side)
            .Where(local => (headers[(chunk * GpuChannelRecords.HeaderWords) + 1 + (local / 32)]
                & (1u << (local % 32))) != 0)
            .Select(local => origin + ((local / side) * Shape.WidthCells) + (local % side))];
    }
}
