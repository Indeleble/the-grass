using System;
using System.Linq;
using TheGrass.Presentation.Camera;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>Start-up validation of the camera data (camara-y-controles, parameters; CA-30e).</summary>
public class CameraSettingsValidatorTests
{
    private const double MapSizeM = 4000;

    [Fact]
    public void InitialValuesOfTheSpecification_WithA4kmMap_AreAccepted() =>
        Assert.Empty(CameraSettingsValidator.Validate(CameraFixtures.Initial, MapSizeM));

    [Fact]
    public void Ca30e_MinHeightOfHalfTheMinDistance_IsAccepted() => Assert.Empty(CameraSettingsValidator.Validate(
        CameraFixtures.Initial with { MinHeightAboveGroundM = 2.5 }, MapSizeM));

    public static TheoryData<string, CameraSettings> OneBadValue => new()
    {
        { "min_height_above_ground_m", CameraFixtures.Initial with { MinHeightAboveGroundM = 3 } },
        { "min_flight_duration_s", CameraFixtures.Initial with { MinFlightDurationS = 1.5 } },
        { "initial_pitch_deg", CameraFixtures.Initial with { InitialPitchDeg = 4 } },
        { "far_min_pitch_deg", CameraFixtures.Initial with { FarMinPitchDeg = 4 } },
        { "initial_distance_m", CameraFixtures.Initial with { InitialDistanceM = 3000 } },
        { "initial_distance_m", CameraFixtures.Initial with { InitialDistanceM = 4 } },
        { "initial_distance_m", CameraFixtures.Initial with { InitialDistanceM = 5, InitialPitchDeg = 15 } },
        { "view_distance_m", CameraFixtures.Initial with { ViewDistanceM = 14_000 } },
        { "pitch_ref_distance_m", CameraFixtures.Initial with { PitchRefDistanceM = 6000 } },
        {
            "initial_pitch_deg",
            CameraFixtures.Initial with { PitchRefDistanceM = 100, PitchFarDistanceM = 1000, InitialPitchDeg = 6 }
        },
    };

    [Theory]
    [MemberData(nameof(OneBadValue))]
    public void Ca30e_ABadValue_FailsNamingTheParameter(string parameter, CameraSettings settings)
    {
        var errors = CameraSettingsValidator.Validate(settings, MapSizeM);

        Assert.NotEmpty(errors);
        Assert.All(errors, error =>
        {
            Assert.Equal(parameter, error.Parameter);
            Assert.Contains(parameter, error.Message, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData(2828, true)]
    [InlineData(2829, false)]
    public void InitialDistance_IsCheckedAgainstTheSmallestMaxDistanceOfTheMap(double distanceM, bool accepted)
    {
        // Pitch above F7 at that distance, so that only the upper bound can fail.
        var settings = CameraFixtures.Initial with { InitialDistanceM = distanceM };

        var errors = CameraSettingsValidator.Validate(settings, MapSizeM);

        Assert.Equal(accepted, !errors.Any());
    }
}
