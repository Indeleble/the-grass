using System;
using System.Linq;
using TheGrass.Presentation.Camera;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>Camera state and keyboard movement (camara-y-controles, rules 1-5 and 9; F1, F2, F4).</summary>
public class CameraRigTests
{
    private const double MapSizeM = 4000;
    private const double Wide = 16.0 / 9;

    private static readonly CameraState Centre = new(2000, 2000, 100, 0, 45);

    private static CameraRig Rig(CameraState initial)
    {
        var flat = CameraFixtures.Relief(MapSizeM, (_, _) => 0);
        var limits = new CameraConstraints(CameraFixtures.Initial, flat, new DryGround(), MapSizeM);

        return new CameraRig(CameraFixtures.Initial, limits, Wide, initial);
    }

    // One second in frames of the same length.
    private static void Hold(CameraRig rig, CameraMoves moves, int frames = 60, double seconds = 1)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            rig.Update(moves, 0, TimeSpan.FromSeconds(seconds / frames));
        }
    }

    private static void AssertPivot(double x, double z, CameraRig rig)
    {
        Assert.Equal(x, rig.Desired.PivotX, 1.0);
        Assert.Equal(z, rig.Desired.PivotZ, 1.0);
    }

    [Theory]
    [InlineData(CameraMoves.Forward, 0, true, false, false, false)]
    [InlineData(CameraMoves.None, 1, false, true, false, false)]
    [InlineData(CameraMoves.RotateLeft, 0, false, false, true, false)]
    [InlineData(CameraMoves.TiltUp, 0, false, false, false, true)]
    public void Ca01_EachControl_ChangesOnlyItsValue(
        CameraMoves moves, double zoomSteps, bool pivot, bool distance, bool yaw, bool pitch)
    {
        var rig = Rig(Centre);

        rig.Update(moves, zoomSteps, TimeSpan.FromSeconds(0.1));

        var now = rig.Desired;
        Assert.Equal(pivot, now.PivotX != Centre.PivotX || now.PivotZ != Centre.PivotZ);
        Assert.Equal(distance, now.DistanceM != Centre.DistanceM);
        Assert.Equal(yaw, now.YawDeg != Centre.YawDeg);
        Assert.Equal(pitch, now.PitchDeg != Centre.PitchDeg);
        Assert.Equal(now, rig.Effective);
    }

    [Theory]
    [InlineData(200, 0, 2000, 1900)]
    [InlineData(20, 0, 2000, 1990)]
    [InlineData(200, 90, 2100, 2000)]
    public void Ca02_Forward_FollowsTheYawAtTheSpeedOfF1(double distanceM, double yawDeg, double x, double z)
    {
        var rig = Rig(Centre with { DistanceM = distanceM, YawDeg = yawDeg });

        Hold(rig, CameraMoves.Forward);

        AssertPivot(x, z, rig);
    }

    [Theory]
    [InlineData(CameraMoves.Back, 2000, 2100)]
    [InlineData(CameraMoves.Left, 1900, 2000)]
    [InlineData(CameraMoves.Right, 2100, 2000)]
    public void Ca02_TheOtherDirections_AreRelativeToTheYaw(CameraMoves moves, double x, double z)
    {
        var rig = Rig(Centre with { DistanceM = 200 });

        Hold(rig, moves);

        AssertPivot(x, z, rig);
    }

    [Fact]
    public void Ca02b_ADiagonal_IsNoFasterThanOneDirection()
    {
        var rig = Rig(Centre with { DistanceM = 200 });

        Hold(rig, CameraMoves.Forward | CameraMoves.Right);

        AssertPivot(2070.7, 1929.3, rig);
    }

    [Fact]
    public void Ca02b_TwoKeysOfTheSameDirection_DoNotAdd()
    {
        var rig = Rig(Centre with { DistanceM = 200 });

        // W and the up arrow are bound to the same move, so holding both sets it once.
        Hold(rig, CameraMoves.Forward | CameraMoves.Forward);

        AssertPivot(2000, 1900, rig);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(144)]
    public void PanningWhileRotating_GivesTheSameResultAtAnyFrameRate(int frames)
    {
        var rig = Rig(Centre with { DistanceM = 200 });

        Hold(rig, CameraMoves.Forward | CameraMoves.RotateRight, frames);

        // A quarter circle of 100 m of arc: its chord is 2r/pi to each side.
        Assert.Equal(2000 + (200 / Math.PI), rig.Desired.PivotX, 0.001);
        Assert.Equal(2000 - (200 / Math.PI), rig.Desired.PivotZ, 0.001);
        Assert.Equal(90, rig.Desired.YawDeg, 0.001);
    }

    [Theory]
    [InlineData(CameraMoves.TiltDown, 5)]
    [InlineData(CameraMoves.TiltUp, 90)]
    public void Ca07_TheDesiredPitch_StaysBetweenTheMinimumAndTheZenith(CameraMoves moves, double pitchDeg)
    {
        var rig = Rig(Centre with { PitchDeg = 10 });

        Hold(rig, moves, seconds: 3);

        Assert.Equal(pitchDeg, rig.Desired.PitchDeg, 0.001);
    }

    [Theory]
    [InlineData(CameraMoves.RotateLeft, 270)]
    [InlineData(CameraMoves.RotateRight, 90)]
    public void Ca07_Rotating_TurnsAtItsSpeed(CameraMoves moves, double yawDeg)
    {
        var rig = Rig(Centre);

        Hold(rig, moves);

        Assert.Equal(yawDeg, rig.Desired.YawDeg, 1.0);
    }

    [Theory]
    [InlineData(6, 3, 5, 0.001)]
    [InlineData(6000, -1, 6369, 1)]
    [InlineData(100, 0.5, 89.44, 0.01)]
    [InlineData(100, 1, 80, 0.001)]
    [InlineData(100, -1, 125, 0.001)]
    public void Ca09_Zoom_GoesByStepsBetweenTheLimits(double fromM, double steps, double toM, double toleranceM)
    {
        var rig = Rig(Centre with { DistanceM = fromM });

        rig.Update(CameraMoves.None, steps, TimeSpan.Zero);

        Assert.Equal(toM, rig.Desired.DistanceM, toleranceM);
    }

    [Fact]
    public void Ca35_ZoomWithoutAPointUnderTheCursor_KeepsThePivot()
    {
        var rig = Rig(Centre);

        rig.Update(CameraMoves.None, 1, TimeSpan.Zero);

        Assert.Equal(Centre with { DistanceM = 80 }, rig.Desired);
    }

    [Theory]
    [InlineData(CameraMoves.Right, 2000)]
    [InlineData(CameraMoves.Forward | CameraMoves.Right, 1929.3)]
    public void Ca10_AtTheEdgeOfTheMap_ThePivotStopsAndSlides(CameraMoves moves, double z)
    {
        var rig = Rig(Centre with { PivotX = 3990, DistanceM = 200 });

        Hold(rig, moves);

        AssertPivot(MapSizeM, z, rig);
    }

    [Theory]
    [InlineData(CameraMoves.Left, 0, 2000)]
    [InlineData(CameraMoves.Back, 10, MapSizeM)]
    public void Ca10_ThePivot_NeverLeavesAnyEdge(CameraMoves moves, double x, double z)
    {
        var rig = Rig(Centre with { PivotX = 10, PivotZ = z, DistanceM = 200 });

        Hold(rig, moves);

        AssertPivot(x, z, rig);
    }

    [Theory]
    [InlineData(CameraMoves.Forward | CameraMoves.Back)]
    [InlineData(CameraMoves.Left | CameraMoves.Right)]
    [InlineData(CameraMoves.RotateLeft | CameraMoves.RotateRight)]
    [InlineData(CameraMoves.TiltUp | CameraMoves.TiltDown)]
    public void Ca39_OppositeKeys_CancelOut(CameraMoves moves)
    {
        var rig = Rig(Centre);

        Hold(rig, moves);

        Assert.Equal(Centre, rig.Desired);
    }

    [Fact]
    public void Ca19_TheRig_TakesNothingFromTheSimulationOrItsClock()
    {
        var taken = typeof(CameraRig).GetConstructors().SelectMany(constructor => constructor.GetParameters())
            .Concat(typeof(CameraRig).GetMethods().SelectMany(method => method.GetParameters()))
            .Select(parameter => parameter.ParameterType.Namespace ?? string.Empty);

        Assert.DoesNotContain(taken, name => name.StartsWith("TheGrass.Simulation", StringComparison.Ordinal)
            || name == "TheGrass.Presentation.Time");
    }

    [Theory]
    [InlineData(4000, 50, 16.0 / 9, 6369)]
    [InlineData(4000, 50, 21.0 / 9, 6369)]
    [InlineData(4000, 50, 4.0 / 3, 6369)]
    [InlineData(8000, 50, 16.0 / 9, 12_738)]
    [InlineData(4000, 30, 16.0 / 9, 11_084)]
    [InlineData(4000, 90, 16.0 / 9, 2970)]
    [InlineData(8000, 30, 16.0 / 9, 15_000)]
    [InlineData(4000, 30, 9.0 / 16, 15_000)]
    public void Ca46d_F4_GivesTheValuesOfTheCaseTable(double mapM, double fovDeg, double aspect, double expectedM)
    {
        var minFov = CameraFormulas.MinFieldOfViewDeg(fovDeg, aspect);

        Assert.Equal(expectedM, CameraFormulas.MaxDistanceM(mapM, 1.05, minFov, 15_000), 1.0);
    }

    [Fact]
    public void Ca46d_ChangingTheWindow_ClampsOnlyTheEffectiveDistance()
    {
        var rig = Rig(Centre with { DistanceM = 6000 });
        rig.ViewAspect = 9.0 / 16;
        rig.Update(CameraMoves.None, -10, TimeSpan.Zero);
        var far = rig.Desired.DistanceM;

        rig.ViewAspect = Wide;

        Assert.Equal(far, rig.Desired.DistanceM);
        Assert.Equal(6369, rig.Effective.DistanceM, 1.0);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0)]
    public void WithTheWindowMinimised_TheCameraIsFrozen(double aspect)
    {
        var rig = Rig(Centre);

        rig.ViewAspect = aspect;
        rig.Update(CameraMoves.Forward | CameraMoves.RotateRight, 1, TimeSpan.FromSeconds(1));

        Assert.Equal(Centre, rig.Desired);
        Assert.Equal(Centre, rig.Effective);
    }

    [Fact]
    public void ZoomAndPan_AfterAClamp_StartFromTheEffectiveDistance()
    {
        var rig = Rig(Centre with { DistanceM = 10_000 });

        Hold(rig, CameraMoves.Forward, frames: 1, seconds: 0.1);
        AssertPivot(2000, 2000 - 318.4, rig);
        rig.Update(CameraMoves.None, 1, TimeSpan.Zero);

        Assert.Equal(6369 * 0.8, rig.Desired.DistanceM, 1.0);
    }
}
