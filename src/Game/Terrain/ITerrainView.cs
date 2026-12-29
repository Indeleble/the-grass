using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The one door to the drawn terrain: the rest of the game never names the engine of the ground (ADR-0017 D1).
/// </summary>
public interface ITerrainView : ITerrainUploadTarget, IRoadFieldTarget, IDugFieldTarget
{
    /// <summary>
    /// Where the tiles of the irrigation ditches go: apart from those of what has been dug, with their own layers and cap.
    /// It only works after a build with <see cref="TerrainBuildSource.Ditches"/>.
    /// </summary>
    IDugFieldTarget Ditches { get; }

    /// <summary>
    /// Creates the ground from the whole replica of the relief. The view must already be in the scene tree. The road
    /// tiles only work after a build with <see cref="TerrainBuildSource.Roads"/>, and the dug ones after a build with
    /// <see cref="TerrainBuildSource.Dug"/>.
    /// </summary>
    void Build(TerrainBuildSource source);
}
