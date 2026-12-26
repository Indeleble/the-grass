using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 139: the Delete key of Editar in the real controls (herramientas-de-trazado, rule 2).</summary>
public sealed class RoadEditControlsDataTests
{
    private const string EditProfileId = "roads_edit";

    private const string DeleteActionId = "edit_delete";

    private static readonly ConvertedControls Controls =
        ControlsDataConversion.Convert(BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

    private static readonly ActionResolver Resolver = new(Controls.Catalogue, Controls.Bindings, Controls.MovementKeys);

    // CA-H139-2
    [Fact]
    public void BaseData_DeleteKeyInEditar_ResolvesTheDeleteAction()
    {
        Assert.True(Resolver.TryResolve(Profile(EditProfileId), Delete(), InputGesture.Press, Always.Met, out var action));
        Assert.Equal(DeleteActionId, action);
    }

    // CA-H139-2: Shift+Delete deletes too (camara-y-controles, rule 19).
    [Fact]
    public void BaseData_ShiftDeleteInEditar_ResolvesTheDeleteAction()
    {
        Assert.True(Resolver.TryResolve(Profile(EditProfileId), Delete(KeyModifiers.Shift), InputGesture.Press, Always.Met, out var action));
        Assert.Equal(DeleteActionId, action);
    }

    // CA-H139-2: with any other profile the keys do nothing.
    [Theory]
    [InlineData(KeyModifiers.None)]
    [InlineData(KeyModifiers.Shift)]
    public void BaseData_DeleteKeyInAnyOtherProfile_DoesNothing(KeyModifiers modifiers)
    {
        var others = Controls.Catalogue.Profiles.Where(profile => profile.Id != EditProfileId).ToList();

        Assert.NotEmpty(others);
        Assert.All(
            others,
            profile => Assert.False(Resolver.TryResolve(profile, Delete(modifiers), InputGesture.Press, Always.Met, out _), profile.Id));
    }

    private static KeyPress Delete(KeyModifiers modifiers = KeyModifiers.None) => new("Delete", string.Empty, modifiers);

    private static InputProfile Profile(string id) => Controls.Catalogue.Profiles.Single(profile => profile.Id == id);

    private sealed class Always : IActionConditions
    {
        public static readonly Always Met = new();

        public bool IsMet(string action) => true;
    }
}
