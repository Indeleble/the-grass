using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>The water the camera must stay above (ADR-0017 D12).</summary>
public interface IWaterSurfaceView
{
    /// <returns>The height of the surface in metres, or null where there is no water.</returns>
    float? SurfaceHeightAt(WorldPoint point);
}
