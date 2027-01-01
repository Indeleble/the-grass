using System;
using System.Buffers.Binary;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The road tiles on the graphics card (story 023b): two half floats per sample, the distance in metres and the kind.
/// </summary>
public sealed class RoadTileTextures : FieldTileTextures
{
    private const int BytesPerHalf = 2;

    /// <inheritdoc cref="FieldTileTextures(TerrainHeightLayout, FieldTileFormat)"/>
    public RoadTileTextures(TerrainHeightLayout layout, TerrainRoadSource roads)
        : base(layout, FormatOf(roads))
    {
    }

    public void WriteTile(int chunkIndex, RoadFieldTile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        var bytes = Reserve(chunkIndex, tile.SamplesPerSide, out var layer);
        if (bytes.IsEmpty)
        {
            return;
        }

        FillSamples(tile, bytes);
        Upload(chunkIndex, layer);
    }

    private static FieldTileFormat FormatOf(TerrainRoadSource roads)
    {
        ArgumentNullException.ThrowIfNull(roads);
        return new FieldTileFormat(
            "road", roads.TilesResidentMax, roads.Field.ChunkSideMm, roads.Field.CellMm, Image.Format.Rgh, ChannelsPerSample * BytesPerHalf);
    }

    private void FillSamples(RoadFieldTile tile, Span<byte> bytes)
    {
        var offset = 0;
        for (var z = 0; z < SamplesPerSide; z++)
        {
            for (var x = 0; x < SamplesPerSide; x++)
            {
                BinaryPrimitives.WriteHalfLittleEndian(bytes[offset..], (Half)(tile.DistanceMm(x, z) / MillimetresPerMetre));
                BinaryPrimitives.WriteHalfLittleEndian(bytes[(offset + BytesPerHalf)..], (Half)(int)tile.KindAt(x, z));
                offset += ChannelsPerSample * BytesPerHalf;
            }
        }
    }
}
