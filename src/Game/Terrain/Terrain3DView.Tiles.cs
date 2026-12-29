using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

// The tiles of the fields drawn on the ground: the roads and what has been dug (ADR-0017 D5).
public sealed partial class Terrain3DView
{
    // The names of the uniforms of dug_field.gdshaderinc start so.
    private const string DugUniformPrefix = "dug_";

    public IDugFieldTarget Ditches => throw new NotImplementedException();

    // As with the grass: what was already made is freed if this cannot be.
    private static DugTileTextures? DugFor(TerrainBuildSource source, RoadTileTextures? roads, GreeneryTextures? greenery)
    {
        try
        {
            return source.Dug is { } dug ? new DugTileTextures(source.Layout, dug) : null;
        }
        catch
        {
            roads?.Dispose();
            greenery?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Gives the sheet of water the field of what has been dug that the ground carves, so that both are cut against the
    /// same shape (suavizado 007b): every uniform of the sheet that the field names, with the value of the ground.
    /// </summary>
    public void ShareDug(ShaderMaterial sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        _ = DugBuilt();
        var ground = _terrain!.Get("material").As<GodotObject>();
        foreach (var uniform in sheet.Shader.GetShaderUniformList())
        {
            var name = uniform.AsGodotDictionary()["name"].AsString();
            if (name.StartsWith(DugUniformPrefix, StringComparison.Ordinal))
            {
                var value = ground.Call("get_shader_param", name);
                if (value.VariantType == Variant.Type.Nil)
                {
                    // A uniform of the field the ground does not set would leave the water uncut without a word.
                    throw new InvalidOperationException($"The ground does not set the uniform '{name}' of the dug field.");
                }

                sheet.SetShaderParameter(name, value);
            }
        }
    }

    public bool WriteDugTile(int chunkIndex, DugFieldTile tile) => DugBuilt().WriteTile(chunkIndex, tile);

    public bool RemoveDugTile(int chunkIndex) => DugBuilt().RemoveTile(chunkIndex);

    public void CommitDugTiles() => DugBuilt().CommitTiles();

    private DugTileTextures DugBuilt() => _dug ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Dug));

    public void WriteTile(int chunkIndex, RoadFieldTile tile) => RoadsBuilt().WriteTile(chunkIndex, tile);

    public void RemoveTile(int chunkIndex) => RoadsBuilt().RemoveTile(chunkIndex);

    public void CommitTiles() => RoadsBuilt().CommitTiles();

    private RoadTileTextures RoadsBuilt() => _roads ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Roads));
}
