using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Game.Water;
using TheGrass.Presentation.Valley;
using TheGrass.Presentation.View;
using TheGrass.WaterGpu;

namespace TheGrass.Game.Valley;

/// <summary>
/// The water of the valley: the sheet on screen, which shares what is dug and the ditches, and the ceiling of water the
/// camera keeps above. Composition only: no rules.
/// </summary>
internal sealed class ValleyWater(WaterSurfaceView sheet, TerrainHeightLayout layout)
{
    // Null until mounted. The blocks of the water are bounded by the ground, so the sheet waits for it.
    private OnceOnBuiltGround? _sheetToConnect;

    /// <summary>What the camera keeps above, fed by the publications.</summary>
    public WaterCeilingMirror Ceiling { get; } = new(layout);

    // The sheet is cut by what is dug and by the ditches: else the river would show inside a dry one beside it.
    public void Mount(Terrain3DView terrain, TerrainHeightSampler ground, WaterViewParameters parameters) =>
        _sheetToConnect = new OnceOnBuiltGround(() =>
        {
            var material = sheet.Attach(layout, ground, parameters);
            terrain.ShareDug(material);
            terrain.ShareDitches(material);
        });

    /// <summary>Called once a frame: the texture is asked for every frame, so the water is drawn without a step and
    /// follows another game or a load (CA-H026-9).</summary>
    public void Frame(bool groundIsBuilt, WaterSurfaceTexture? surface)
    {
        _sheetToConnect?.Frame(groundIsBuilt);
        sheet.Show(surface);
    }
}
