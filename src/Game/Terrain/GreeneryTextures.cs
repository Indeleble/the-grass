using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The green and the dry grass on the graphics card (story 032): a texture array of our own, apart from the colour map of
/// the terrain engine, with one layer for each region and two bytes a cell (red the green, green the dry). The image of
/// each layer is made in the constructor and kept: a block is blitted into it (ADR-0017), so writing a chunk copies only
/// its own texels, and a commit sends the layers that changed, whole.
/// </summary>
public sealed class GreeneryTextures : IDisposable
{
    private readonly GreeneryTextureSlots _slots;
    private readonly Image[] _layerImages;
    private readonly Image _blockImage;
    private readonly Rect2I _wholeBlock;

    /// <exception cref="ArgumentException">The map or the region is not whole chunks, or the replica is of another map.</exception>
    public GreeneryTextures(TerrainHeightLayout layout, int regionSizeCells, GreeneryReplica replica)
    {
        _slots = new GreeneryTextureSlots(layout, regionSizeCells);
        // Before anything is made on the engine side, so a replica of another map leaves nothing to free.
        _slots.RequireSameMap(replica);

        var side = _slots.BlockSideCells;
        _wholeBlock = new Rect2I(0, 0, side, side);
        _blockImage = Image.CreateEmpty(side, side, false, Image.Format.Rg8);
        _layerImages = new Image[_slots.LayerCount];
        try
        {
            Layers = CreateLayers(replica);
        }
        catch
        {
            DisposeImages();
            throw;
        }
    }

    /// <summary>One layer for each region, in row-major order; the shader of story 032b reads it.</summary>
    public Texture2DArray Layers { get; }

    public void Write(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry)
    {
        var blocks = _slots.BlockCountOf(chunkIndex);
        var side = _slots.BlockSideCells;
        for (var ordinal = 0; ordinal < blocks; ordinal++)
        {
            var block = _slots.BlockOf(chunkIndex, ordinal, green, dry);
            _blockImage.SetData(side, side, false, Image.Format.Rg8, _slots.BlockTexels);
            _layerImages[block.Layer].BlitRect(_blockImage, _wholeBlock, new Vector2I(block.CellX, block.CellZ));
        }
    }

    public void Commit()
    {
        for (var layer = 0; layer < _layerImages.Length; layer++)
        {
            if (_slots.TakeChanged(layer))
            {
                Layers.UpdateLayer(_layerImages[layer], layer);
            }
        }
    }

    /// <summary>Frees the textures and images on the card now, without waiting for the collector.</summary>
    public void Dispose()
    {
        Layers.Dispose();
        DisposeImages();
    }

    // The margin of a region lies in the same region as its chunk, so writing every chunk fills every layer. The array
    // starts with what the replica holds, so nothing is left to commit.
    private Texture2DArray CreateLayers(GreeneryReplica replica)
    {
        var side = _slots.RegionSizeCells;
        var images = new Godot.Collections.Array<Image>();
        // The generic array cannot be disposed by itself: the one under it holds the references to the images.
        using var owner = (Godot.Collections.Array)images;
        for (var layer = 0; layer < _layerImages.Length; layer++)
        {
            _layerImages[layer] = Image.CreateEmpty(side, side, false, Image.Format.Rg8);
            images.Add(_layerImages[layer]);
        }

        for (var chunk = 0; chunk < _slots.ChunkCount; chunk++)
        {
            Write(chunk, replica.Green.Chunk(chunk), replica.Dry.Chunk(chunk));
        }

        for (var layer = 0; layer < _layerImages.Length; layer++)
        {
            _slots.TakeChanged(layer);
        }

        var layers = new Texture2DArray();
        var error = layers.CreateFromImages(images);
        if (error != Error.Ok)
        {
            layers.Dispose();
            throw new InvalidOperationException($"The greenery texture array could not be created: {error}.");
        }

        return layers;
    }

    // A slot is empty when the constructor failed before reaching it.
    private void DisposeImages()
    {
        foreach (var image in _layerImages)
        {
            image?.Dispose();
        }

        _blockImage.Dispose();
    }
}
