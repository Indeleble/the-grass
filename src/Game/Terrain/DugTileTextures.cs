using System;
using System.Buffers.Binary;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The tiles of what has been dug on the graphics card (suavizado 006; ADR-0017, note of 2026-12-28): two floats per
/// sample, the signed distance and the height of the bottom, both in metres.
/// </summary>
public sealed class DugTileTextures : FieldTileTextures
{
    // A universal unit conversion: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    private readonly TerrainDugSource _dug;
    private readonly int _chunkSideMm;

    /// <inheritdoc cref="FieldTileTextures(TerrainHeightLayout, FieldTileFormat)"/>
    public DugTileTextures(TerrainHeightLayout layout, TerrainDugSource dug)
        : base(layout, FormatOf(layout, dug)) => (_dug, _chunkSideMm) = (dug, FieldTileSlots.ChunkSideMm(layout));

    /// <summary>Sets on the material of the terrain the textures of the tiles, the sizes of the field and the look.</summary>
    public void Bind(GodotObject material)
    {
        ArgumentNullException.ThrowIfNull(material);
        var colour = _dug.Colour;

        Set(material, "dug_layers", Layers);
        Set(material, "dug_indirection", Indirection);
        Set(material, "dug_chunk_side_m", _chunkSideMm / MillimetresPerMetre);
        Set(material, "dug_sample_m", _dug.Field.SampleMm / MillimetresPerMetre);
        Set(material, "dug_margin_m", _dug.Field.MarginMm / MillimetresPerMetre);
        Set(material, "dug_bank_slope", _dug.Field.BankSlopeRatio);
        Set(material, "dug_toe_m", _dug.Field.ToeInsetMm / MillimetresPerMetre);
        Set(material, "dug_ray_steps_max", _dug.RayStepsMax);
        Set(material, "dug_colour", Color.Color8(colour.Red, colour.Green, colour.Blue));
    }

    /// <returns>False when every layer is taken by another chunk.</returns>
    public bool WriteTile(int chunkIndex, DugFieldTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        var bytes = Reserve(chunkIndex, tile.SamplesPerSide, out var layer);
        if (bytes.IsEmpty)
        {
            return false;
        }

        FillSamples(tile, bytes);
        Upload(chunkIndex, layer);
        return true;
    }

    private static FieldTileFormat FormatOf(TerrainHeightLayout layout, TerrainDugSource dug)
    {
        ArgumentNullException.ThrowIfNull(dug);
        return new FieldTileFormat(
            "dug", dug.TilesResidentMax, FieldTileSlots.ChunkSideMm(layout), dug.Field.SampleMm, Image.Format.Rgf, ChannelsPerSample * sizeof(float));
    }

    private static void Set(GodotObject material, string parameter, Variant value) =>
        material.Call("set_shader_param", parameter, value);

    private void FillSamples(DugFieldTile tile, Span<byte> bytes)
    {
        var offset = 0;
        for (var z = 0; z < SamplesPerSide; z++)
        {
            for (var x = 0; x < SamplesPerSide; x++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(bytes[offset..], tile.DistanceMm(x, z) / MillimetresPerMetre);
                BinaryPrimitives.WriteSingleLittleEndian(bytes[(offset + sizeof(float))..], tile.BottomUnits(x, z) / ElevationUnitsPerMetre);
                offset += ChannelsPerSample * sizeof(float);
            }
        }
    }
}
