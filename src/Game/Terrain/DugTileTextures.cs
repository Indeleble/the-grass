using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The tiles of a carved field on the graphics card (suavizado 006; ADR-0017, note of 2026-12-28): two floats per
/// sample, the signed distance and the height of the bottom, both in metres. What has been dug and the irrigation ditches
/// each have their own (story obras-hidraulicas 017d): their own layers, cap and uniforms, named after the field.
/// </summary>
public sealed class DugTileTextures : FieldTileTextures
{
    // The uniforms of each field start with its name and an underscore, as do the warnings for the tiles left out.
    private const string DugName = "dug";
    private const string DitchName = "ditch";

    // A universal unit conversion: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    private readonly string _name;
    private readonly DugFieldSettings _field;
    private readonly int _rayStepsMax;
    private readonly int _chunkSideMm;
    // The uniform only this field has: the colour of what has been dug, the longest step over a ditch.
    private readonly (string Suffix, Variant Value) _own;

    private DugTileTextures(
        TerrainHeightLayout layout, string name, int tilesResidentMax, DugFieldSettings field, int rayStepsMax, (string, Variant) own)
        : base(layout, FormatOf(layout, name, tilesResidentMax, field.SampleMm)) =>
        (_name, _field, _rayStepsMax, _own, _chunkSideMm) = (name, field, rayStepsMax, own, FieldTileSlots.ChunkSideMm(layout));

    /// <inheritdoc cref="FieldTileTextures(TerrainHeightLayout, FieldTileFormat)"/>
    public static DugTileTextures OfWhatHasBeenDug(TerrainHeightLayout layout, TerrainDugSource dug)
    {
        ArgumentNullException.ThrowIfNull(dug);
        var colour = Color.Color8(dug.Colour.Red, dug.Colour.Green, dug.Colour.Blue);
        return new DugTileTextures(layout, DugName, dug.TilesResidentMax, dug.Field, dug.RayStepsMax, ("colour", colour));
    }

    /// <inheritdoc cref="FieldTileTextures(TerrainHeightLayout, FieldTileFormat)"/>
    public static DugTileTextures OfDitches(TerrainHeightLayout layout, TerrainDitchSource ditches)
    {
        ArgumentNullException.ThrowIfNull(ditches);
        var advanceMax = ditches.RayAdvanceMaxMm / MillimetresPerMetre;
        return new DugTileTextures(
            layout, DitchName, ditches.TilesResidentMax, ditches.Field, ditches.RayStepsMax, ("ray_advance_max_m", advanceMax));
    }

    /// <summary>Sets on the material of the terrain the textures of the tiles, the sizes of the field and the look.</summary>
    public void Bind(GodotObject material)
    {
        ArgumentNullException.ThrowIfNull(material);
        foreach (var (name, value) in Uniforms())
        {
            material.Call("set_shader_param", name, value);
        }
    }

    /// <summary>
    /// Gives another material the field the ground carves, so that both are cut against the same shape (suavizado 007b):
    /// every uniform of its shader that carries the name of this field.
    /// </summary>
    /// <exception cref="InvalidOperationException">The shader names a uniform that the field does not have.</exception>
    public void Share(ShaderMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        var values = Uniforms();
        foreach (var uniform in material.Shader.GetShaderUniformList())
        {
            var name = uniform.AsGodotDictionary()["name"].AsString();
            if (!name.StartsWith(_name + "_", StringComparison.Ordinal))
            {
                continue;
            }

            if (!values.TryGetValue(name, out var value))
            {
                // Left unset it would leave the water uncut without a word.
                throw new InvalidOperationException($"The {_name} field does not have the uniform '{name}'.");
            }

            material.SetShaderParameter(name, value);
        }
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

    // Built on demand: a kept value would hold the textures after Dispose.
    private Dictionary<string, Variant> Uniforms() => new()
    {
        [$"{_name}_layers"] = Layers,
        [$"{_name}_indirection"] = Indirection,
        [$"{_name}_chunk_side_m"] = _chunkSideMm / MillimetresPerMetre,
        [$"{_name}_sample_m"] = _field.SampleMm / MillimetresPerMetre,
        [$"{_name}_margin_m"] = _field.MarginMm / MillimetresPerMetre,
        [$"{_name}_bank_slope"] = _field.BankSlopeRatio,
        [$"{_name}_toe_m"] = _field.ToeInsetMm / MillimetresPerMetre,
        [$"{_name}_ray_steps_max"] = _rayStepsMax,
        [$"{_name}_{_own.Suffix}"] = _own.Value,
    };

    private static FieldTileFormat FormatOf(TerrainHeightLayout layout, string name, int tilesResidentMax, int sampleMm) =>
        new(name, tilesResidentMax, FieldTileSlots.ChunkSideMm(layout), sampleMm, Image.Format.Rgf, ChannelsPerSample * sizeof(float));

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
