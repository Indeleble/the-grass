using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>The camera parameters, written as data (render-del-terreno-y-camara 015a; CA-30e).</summary>
public sealed class CameraDataTests : IDisposable
{
    // The map of the base game (mundo/generacion-del-mapa): the 'initial_distance_m' must fit in it.
    private const double MapSizeM = 4000;

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-camera-");

    public void Dispose() => _copy.Delete(recursive: true);

    [Fact]
    public void BaseData_Camera_PassesTheValidatorOnA4000MetreMap()
    {
        var settings = SettingsOf(BaseGameContent.Camera(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

        Assert.Empty(CameraSettingsValidator.Validate(settings, MapSizeM));
    }

    [Fact]
    public void BaseData_Camera_HasTheInitialValuesOfTheSpecification()
    {
        var camera = BaseGameContent.Camera(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));

        Assert.Equal(
            (0.5, 1.25, 5.0, 15_000.0, 2.0, false),
            (camera.PanSpeedFactor, camera.ZoomFactor, camera.MinDistanceM, camera.MaxDistanceCapM, camera.SightHysteresisDeg, camera.EdgeScroll));
    }

    [Theory]
    [InlineData("\"zoom_factor\": 1.25", "\"zoom_factor\": 1.01", "zoom_factor")]
    [InlineData("\"sight_hysteresis_deg\": 2", "\"sight_hysteresis_deg\": 0.4", "sight_hysteresis_deg")]
    [InlineData("\"sight_hysteresis_deg\": 2", "\"sight_hysteresis_deg\": 5.1", "sight_hysteresis_deg")]
    public void Load_ValueOutOfItsRange_FailsNamingTheFileAndTheParameter(string from, string to, string parameter)
    {
        Rewrite(from, to);

        var failure = Assert.Throws<ContentLoadException>(() => BaseGameContent.LoadWithPresentation(_copy.FullName));

        Assert.Contains(
            failure.Errors,
            error => error.File == CameraBinding.DataPath && error.Key.EndsWith(parameter, StringComparison.Ordinal));
    }

    [Fact]
    public void Camera_StaysOutOfTheHashOfTheData()
    {
        var before = BaseGameContent.Load(RepositoryData.Find()).Hash;
        Rewrite("\"zoom_factor\": 1.25", "\"zoom_factor\": 1.5");

        Assert.Equal(before, BaseGameContent.Load(_copy.FullName).Hash);
    }

    private void Rewrite(string from, string to)
    {
        DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        var path = Path.Combine(_copy.FullName, CameraBinding.DataPath);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }

    // The conversion that Game does, field by field: Content does not reference Presentation.
    private static CameraSettings SettingsOf(CameraParameters data) => new()
    {
        PanSpeedFactor = data.PanSpeedFactor,
        ZoomFactor = data.ZoomFactor,
        MinDistanceM = data.MinDistanceM,
        MaxDistanceCapM = data.MaxDistanceCapM,
        FullViewMargin = data.FullViewMargin,
        FieldOfViewDeg = data.FieldOfViewDeg,
        RotationSpeedDegPerS = data.RotationSpeedDegPerS,
        PitchSpeedDegPerS = data.PitchSpeedDegPerS,
        MinPitchDeg = data.MinPitchDeg,
        InitialPitchDeg = data.InitialPitchDeg,
        InitialDistanceM = data.InitialDistanceM,
        InitialYawDeg = data.InitialYawDeg,
        MinHeightAboveGroundM = data.MinHeightAboveGroundM,
        ViewDistanceM = data.ViewDistanceM,
        FarMinPitchDeg = data.FarMinPitchDeg,
        PitchRefDistanceM = data.PitchRefDistanceM,
        PitchFarDistanceM = data.PitchFarDistanceM,
        MinFlightDurationS = data.MinFlightDurationS,
        MaxFlightDurationS = data.MaxFlightDurationS,
        FlightRefDistanceM = data.FlightRefDistanceM,
        OrbitSensitivityDegPerPx = data.OrbitSensitivityDegPerPx,
        MinGrazingAngleDeg = data.MinGrazingAngleDeg,
        EdgeScroll = data.EdgeScroll,
        EdgeMarginPx = data.EdgeMarginPx,
        SmoothingSeconds = data.SmoothingSeconds,
        SightHysteresisDeg = data.SightHysteresisDeg,
    };
}
