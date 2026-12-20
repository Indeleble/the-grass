using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>The water the camera must stay above and the water it can see under a point (ADR-0017 D12).</summary>
public interface IWaterSurfaceView
{
    /// <summary>The highest water that may be around a point: a safe roof for the camera, not a surface to pick.</summary>
    /// <returns>The height in metres, or null where there is no water.</returns>
    float? CeilingAt(WorldPoint point);

    /// <summary>The water surface right under a point, which the cursor can meet.</summary>
    /// <returns>The height in metres, or null where there is no water or it is not known.</returns>
    float? SurfaceAt(WorldPoint point);
}
