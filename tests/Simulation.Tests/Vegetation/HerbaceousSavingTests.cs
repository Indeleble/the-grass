using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The section of the grass in a save (vegetacion 029, CA-35).</summary>
public sealed class HerbaceousSavingTests
{
    private const int MoistureUnitsPerPercent = 600;

    private static readonly GridShape Shape = new(32, 16, 16);

    [Fact]
    public void ImportState_OfWhatWasExported_GivesEveryCellBack()
    {
        var saved = Grown();
        var loaded = new HerbaceousLayer(Shape);
        loaded.Grow(new CellIndex(3), 9);

        Import(loaded, BytesOf(((ISavableState)saved).ExportState));

        Assert.Equal(CellsOf(saved), CellsOf(loaded));
    }

    [Fact]
    public void CaptureForSave_ThenTheGrassGoesOn_KeepsWhatThereWas()
    {
        var layer = Grown();
        var before = BytesOf(layer.WriteState);

        var snapshot = layer.CaptureForSave(new SnapshotArena());
        layer.Clear(new CellIndex(7));
        layer.SetEffectiveMoisturePct(new CellIndex(7), 90);

        Assert.NotEqual(before, BytesOf(layer.WriteState));
        Assert.Equal(before, BytesOf(snapshot.WriteState));
        Assert.Equal(before, BytesOf(snapshot.ExportState));
    }

    [Fact]
    public void ImportState_OfAnotherMap_IsRefusedByName()
    {
        var other = BytesOf(new HerbaceousLayer(new GridShape(16, 16, 16)).WriteState);

        var error = Assert.Throws<InvalidDataException>(() => Import(new HerbaceousLayer(Shape), other));

        Assert.Contains("'vegetation.herbaceous'", error.Message, StringComparison.Ordinal);
    }

    // The dry biomass has no range: every number that fits is one it can have.
    [Theory]
    [InlineData(HerbaceousLayer.FullCover + 1, 0)]
    [InlineData(0, (100 * MoistureUnitsPerPercent) + 1)]
    public void ImportState_OfWhatNoGrassCanHave_IsRefusedAndChangesNothing(int cover, int moisture)
    {
        var layer = Grown();
        var before = CellsOf(layer);
        var units = new ushort[3 * Shape.CellCount];
        units[5] = (ushort)cover;
        units[(2 * Shape.CellCount) + 5] = (ushort)moisture;
        var damaged = BytesOf(writer =>
        {
            writer.WriteCount(Shape.CellCount);
            writer.WriteBlock<ushort>(units);
        });

        Assert.Throws<InvalidDataException>(() => Import(layer, damaged));

        Assert.Equal(before, CellsOf(layer));
    }

    [Fact]
    public void ImportState_OfAnotherVersion_IsRefused()
    {
        var layer = new HerbaceousLayer(Shape);
        var bytes = BytesOf(layer.WriteState);

        Assert.Throws<InvalidDataException>(
            () => layer.ImportState(new CanonicalReader(bytes), layer.StateVersion + 1, new NoContext()));
    }

    // Full values among them, so that no range is cut short.
    private static HerbaceousLayer Grown()
    {
        var layer = new HerbaceousLayer(Shape);
        for (var at = 0; at < Shape.CellCount; at++)
        {
            var cell = new CellIndex(at);
            layer.Grow(cell, HerbaceousLayer.FullCover);
            layer.Wither(cell, at);
            layer.SetEffectiveMoisturePct(cell, at % 101);
        }

        return layer;
    }

    private static (int Cover, int Dry, double Moisture)[] CellsOf(HerbaceousLayer layer) =>
        [.. Enumerable.Range(0, Shape.CellCount).Select(at => new CellIndex(at)).Select(
            cell => (layer.CoverAt(cell), layer.DryAt(cell), layer.EffectiveMoisturePctAt(cell)))];

    private static void Import(HerbaceousLayer layer, byte[] bytes) =>
        layer.ImportState(new CanonicalReader(bytes), layer.StateVersion, new NoContext());

    private static byte[] BytesOf(Action<ICanonicalWriter> write)
    {
        var writer = new CanonicalWriter();
        write(writer);

        return writer.WrittenBytes.ToArray();
    }

    // The grass asks nothing of it.
    private sealed class NoContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException();
    }
}
