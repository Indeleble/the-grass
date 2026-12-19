using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Content;

namespace TheGrass.Presentation.Tests.Valley;

/// <summary>The real data of the camera and the controls, as the game loads them.</summary>
internal static class ValleyFixtures
{
    public static readonly string Profile = ToolSelector.NoToolProfileId;

    public static ControlsData ControlsData { get; } =
        BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

    public static CameraParameters CameraData { get; } =
        BaseGameContent.Camera(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

    public static ConvertedControls Controls { get; } = ControlsDataConversion.Convert(ControlsData);
}
