using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The green and the dry grass on the graphics card (story 032): a texture array of our own, apart from the colour map of
/// the terrain engine, with one layer for each region and two bytes a cell (red the green, green the dry). Every image and
/// buffer is made in the constructor, so writing a chunk never allocates; a commit sends the layers that changed, whole.
/// </summary>
public sealed class GreeneryTextures : IDisposable
{
    private readonly GreeneryTextureSlots _slots;
    private readonly Image _scratchLayer;

    /// <exception cref="ArgumentException">The map or the region is not whole chunks, or the replica is of another map.</exception>
    public GreeneryTextures(TerrainHeightLayout layout, int regionSizeCells, GreeneryReplica replica)
    {
        _slots = new GreeneryTextureSlots(layout, regionSizeCells);
        _slots.WriteAll(replica);
        // No mipmaps: the shader of story 032b decides how it samples them.
        _scratchLayer = Image.CreateEmpty(regionSizeCells, regionSizeCells, false, Image.Format.Rg8);
        Layers = CreateLayers();
    }

    /// <summary>One layer for each region, in row-major order; the shader of story 032b reads it.</summary>
    public Texture2DArray Layers { get; }

    public void Write(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry) => _slots.Write(chunkIndex, green, dry);

    public void Commit()
    {
        for (var layer = 0; layer < _slots.LayerCount; layer++)
        {
            if (_slots.TakeChanged(layer))
            {
                Layers.UpdateLayer(ImageOf(layer), layer);
            }
        }
    }

    /// <summary>Frees the textures and images on the card now, without waiting for the collector.</summary>
    public void Dispose()
    {
        Layers.Dispose();
        _scratchLayer.Dispose();
    }

    private Image ImageOf(int layer)
    {
        var side = _slots.RegionSizeCells;
        _scratchLayer.SetData(side, side, false, Image.Format.Rg8, _slots.TexelsOf(layer));
        return _scratchLayer;
    }

    // The array starts with what the replica holds, so nothing is left to commit.
    private Texture2DArray CreateLayers()
    {
        var images = new Godot.Collections.Array<Image>();
        for (var layer = 0; layer < _slots.LayerCount; layer++)
        {
            _slots.TakeChanged(layer);
            var side = _slots.RegionSizeCells;
            images.Add(Image.CreateFromData(side, side, false, Image.Format.Rg8, _slots.TexelsOf(layer)));
        }

        var layers = new Texture2DArray();
        var error = layers.CreateFromImages(images);
        foreach (var image in images)
        {
            image.Dispose();
        }

        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The greenery texture array could not be created: {error}.");
        }

        return layers;
    }
}
