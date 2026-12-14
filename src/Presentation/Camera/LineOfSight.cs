namespace TheGrass.Presentation.Camera;

/// <summary>What covers the world from above: a roof or a tall plant, which a field of heights cannot say.</summary>
public interface IViewCeiling
{
    /// <returns>The height in metres of the underside of what covers the point, or null with the sky open.</returns>
    double? UndersideHeightAt(TheGrass.Presentation.View.WorldPoint point);
}
