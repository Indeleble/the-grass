using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The one door to the drawn terrain: the rest of the game never names the engine of the ground (ADR-0017 D1).
/// </summary>
public interface ITerrainView : ITerrainUploadTarget, IRoadFieldTarget
{
    /// <summary>
    /// Creates the ground from the whole replica of the relief. The view must already be in the scene tree. The road
    /// tiles only work after a build with <see cref="TerrainBuildSource.Roads"/>.
    /// </summary>
    void Build(TerrainBuildSource source);
}
