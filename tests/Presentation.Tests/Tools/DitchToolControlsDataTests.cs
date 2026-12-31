using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Tests.Hosting;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story water works 015b: the input profile of the ditch tool in the real controls.</summary>
public sealed class DitchToolControlsDataTests
{
    // CA-H015b-4
    [Fact]
    public void BaseData_DitchProfile_HasTheGlobalCameraAndDrawContexts()
    {
        var controls = ControlsDataConversion.Convert(
            BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

        var profile = Assert.Single(controls.Catalogue.Profiles, candidate => candidate.Id == "ditches_ditch");

        Assert.Equal(["global", "camera", "draw"], profile.Contexts.ToArray());
    }
}
