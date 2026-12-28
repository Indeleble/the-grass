using System;
using System.IO;
using TheGrass.Content;
using TheGrass.Game;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Presentation.Tests.Input;

/// <summary>The controls are validated when the game starts (render-del-terreno-y-camara 044).</summary>
public sealed class ControlsBootstrapTests : IDisposable
{
    private const string PanBack = "\"action\": \"pan_back\", \"context\": \"camera\", \"input\": \"KeyS\"";

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-controls-");

    public void Dispose() => _copy.Delete(recursive: true);

    // CA-H044-3 (CA-34c): the tables of data/ with QWERTY, AZERTY and QWERTZ.
    [Fact]
    public void Validate_BaseData_HasNoFaults() =>
        ControlsBootstrap.Validate(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

    // CA-H044-1 (CA-30): the camera takes the pause key, at another level, and then moving back takes forward's.
    [Fact]
    public void Create_TwoActionsOfALevelOnOneKey_FailsNamingBothActionsAndTheKey()
    {
        Rewrite(ControlsBinding.DataPath, PanBack, PanBack.Replace("KeyS", "KeyW", StringComparison.Ordinal));

        var error = Assert.Single(FailureOfCreate().Errors);

        Assert.Equal(ControlsBinding.DataPath, error.File);
        Assert.Contains("pan_forward", error.Reason, StringComparison.Ordinal);
        Assert.Contains("pan_back", error.Reason, StringComparison.Ordinal);
        Assert.Contains("KeyW", error.Reason, StringComparison.Ordinal);
    }

    // CA-H044-2 (CA-30b).
    [Fact]
    public void Create_AnUnknownInput_FailsNamingTheAction()
    {
        Rewrite(ControlsBinding.DataPath, PanBack, PanBack.Replace("KeyS", "KeyNowhere", StringComparison.Ordinal));

        var failure = FailureOfCreate();

        Assert.Contains(failure.Errors, error => error.Reason.Contains("pan_back", StringComparison.Ordinal));
    }

    // CA-H044-2 (CA-30b).
    [Fact]
    public void Create_AnActionWithoutBindingOrButton_FailsNamingTheAction()
    {
        Rewrite(
            ControlsBinding.DataPath,
            "{ \"action\": \"north_up\", \"context\": \"global\", \"input\": \"KeyB\" },",
            string.Empty);

        var error = Assert.Single(FailureOfCreate().Errors);

        Assert.Contains("north_up", error.Reason, StringComparison.Ordinal);
    }

    // CA-H044-4.
    [Theory]
    [InlineData("\"KeyW\": \"z\"", "\"KeyNowhere\": \"z\"", "KeyNowhere")]
    [InlineData("\"KeyW\": \"z\"", "\"KeyW\": \"a\"", "letter 'a'")]
    public void Create_AFaultyKeyboardLayout_FailsNamingTheFileAndTheLayout(string from, string to, string named)
    {
        Rewrite(KeyboardLayoutBinding.DataPath, from, to);

        var failure = FailureOfCreate();

        Assert.Contains(failure.Errors, error => error.File == KeyboardLayoutBinding.DataPath
            && error.Reason.Contains("azerty", StringComparison.Ordinal)
            && error.Reason.Contains(named, StringComparison.Ordinal));
    }

    private ContentLoadException FailureOfCreate() => Assert.Throws<ContentLoadException>(
        () => HostedGame.Create(_copy.FullName, "1", new HostServices(new ManualTime())).Dispose());

    // Rewrites the first occurrence in a copy of data/.
    private void Rewrite(string dataPath, string from, string to)
    {
        DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        var path = Path.Combine(_copy.FullName, dataPath);
        var text = File.ReadAllText(path);
        var at = text.IndexOf(from, StringComparison.Ordinal);
        Assert.True(at >= 0, $"'{from}' is not in {dataPath}");
        File.WriteAllText(path, string.Concat(text.AsSpan(0, at), to, text.AsSpan(at + from.Length)));
    }
}
