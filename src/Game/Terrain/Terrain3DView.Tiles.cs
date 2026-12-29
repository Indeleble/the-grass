using System;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

// The tiles of the fields drawn on the ground: the roads, what has been dug and the ditches (ADR-0017 D5).
public sealed partial class Terrain3DView
{
    private DitchTarget? _ditchTarget;

    // It follows the view through a rebuild, so whoever keeps it never writes to freed textures.
    public IDugFieldTarget Ditches => _ditchTarget ??= new DitchTarget(this);

    // What was already made is freed if these cannot be.
    private static (DugTileTextures? Dug, DugTileTextures? Ditches) CarvedFieldsFor(
        TerrainBuildSource source, RoadTileTextures? roads, GreeneryTextures? greenery)
    {
        DugTileTextures? dug = null;
        try
        {
            dug = source.Dug is { } dugSource ? DugTileTextures.OfWhatHasBeenDug(source.Layout, dugSource) : null;
            var ditches = source.Ditches is { } ditchSource ? DugTileTextures.OfDitches(source.Layout, ditchSource) : null;
            return (dug, ditches);
        }
        catch
        {
            roads?.Dispose();
            greenery?.Dispose();
            dug?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Gives the sheet of water the field of what has been dug that the ground carves (suavizado 007b): every uniform of
    /// the sheet that the field names, with the value of the ground.
    /// </summary>
    public void ShareDug(ShaderMaterial sheet) => DugBuilt().Share(sheet);

    /// <summary>The same as <see cref="ShareDug"/> with the field of the ditches: their ribbon of water is cut against it.</summary>
    public void ShareDitches(ShaderMaterial ribbon) => DitchesBuilt().Share(ribbon);

    public bool WriteDugTile(int chunkIndex, DugFieldTile tile) => DugBuilt().WriteTile(chunkIndex, tile);

    public bool RemoveDugTile(int chunkIndex) => DugBuilt().RemoveTile(chunkIndex);

    public void CommitDugTiles() => DugBuilt().CommitTiles();

    private DugTileTextures DugBuilt() => _dug ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Dug));

    private DugTileTextures DitchesBuilt() =>
        _ditches ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Ditches));

    public void WriteTile(int chunkIndex, RoadFieldTile tile) => RoadsBuilt().WriteTile(chunkIndex, tile);

    public void RemoveTile(int chunkIndex) => RoadsBuilt().RemoveTile(chunkIndex);

    public void CommitTiles() => RoadsBuilt().CommitTiles();

    private RoadTileTextures RoadsBuilt() => _roads ?? throw FieldTileSlots.NotBuiltError(viewBuilt: _data is not null, nameof(TerrainBuildSource.Roads));

    private sealed class DitchTarget(Terrain3DView view) : IDugFieldTarget
    {
        public bool WriteDugTile(int chunkIndex, DugFieldTile tile) => view.DitchesBuilt().WriteTile(chunkIndex, tile);

        public bool RemoveDugTile(int chunkIndex) => view.DitchesBuilt().RemoveTile(chunkIndex);

        public void CommitDugTiles() => view.DitchesBuilt().CommitTiles();
    }
}
