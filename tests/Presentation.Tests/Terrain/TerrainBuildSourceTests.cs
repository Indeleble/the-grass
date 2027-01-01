using System;
using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Terrain;

// What the view is given to build the ground: the colours come with the source, or not at all.
public class TerrainBuildSourceTests
{
    private const int ChunkSide = 16;
    private const int RegionSizeCells = 32;

    private static readonly TerrainHeightLayout Layout = new(32, 32, ChunkSide, 2f);

    [Fact]
    public void ASourceWithoutColours_HasNoFeed()
    {
        var source = new TerrainBuildSource(Layout, new MirrorLayer<int>(new LayerId(1), 4), RegionSizeCells);

        Assert.Null(source.Colours);
    }

    [Fact]
    public void ASourceWithColours_CarriesTheFeedItWasGiven()
    {
        var palette = new SubstratePalette(["clay"], new Dictionary<string, PaintColour> { ["clay"] = new(1, 2, 3) });
        var feed = new TerrainColourFeed(new MirrorLayer<byte>(new LayerId(2), 4), palette, new NoTarget());

        var source = new TerrainBuildSource(Layout, new MirrorLayer<int>(new LayerId(1), 4), RegionSizeCells) { Colours = feed };

        Assert.Same(feed, source.Colours);
    }

    [Fact]
    public void ADitchSource_TakesTheFieldAndTheCapsFromTheDataOfTheDitches()
    {
        var view = new DitchView(
            FieldCellMm: 250, FieldMarginMm: 1_000, BankSlopeRatio: 2, ToeInsetMm: 150,
            RayStepsMax: 64, RayAdvanceMaxMm: 100, TilesPerFrameMax: 2, TilesResidentMax: 512,
            ToeInsetWidthFraction: 0.3, RayAdvanceWidthFraction: 0.25);

        var ditches = TerrainDitchSource.From(view);

        Assert.Equal(new TerrainDitchSource(512, new DugFieldSettings(250, 1_000, 2, 150), 64, 100), ditches);
    }

    [Fact]
    public void ASourceWithDitches_KeepsThemApartFromWhatHasBeenDug()
    {
        var ditches = new TerrainDitchSource(512, new DugFieldSettings(250, 1_000, 2, 150), 64, 100);

        var source = new TerrainBuildSource(Layout, new MirrorLayer<int>(new LayerId(1), 4), RegionSizeCells) { Ditches = ditches };

        Assert.Same(ditches, source.Ditches);
        Assert.Null(source.Dug);
    }

    private sealed class NoTarget : ITerrainColourTarget
    {
        public bool HasStaleColourMipmaps => false;

        public void RefreshColourMipmaps(int regionsMax)
        {
        }

        public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
        {
        }
    }
}
