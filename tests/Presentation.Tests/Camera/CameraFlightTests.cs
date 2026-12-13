using System;
using TheGrass.Presentation.Camera;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>Start, load, flight to a point and north up (camara-y-controles, rules 6 and 7; F6; compass).</summary>
public class CameraFlightTests
{
    private const double MapSizeM = 4000;
    private const double Wide = 16.0 / 9;
    private const double Frame = 1.0 / 60;

    private static readonly CameraState West = new(1000, 2000, 100, 30, 45);

    private static CameraRig Rig(CameraState initial, Func<double, double, double>? heightM = null)
    {
        var ground = CameraFixtures.Relief(MapSizeM, heightM ?? ((_, _) => 0));
        var limits = new CameraConstraints(CameraFixtures.Initial, ground, new DryGround(), MapSizeM);

        return new CameraRig(CameraFixtures.Initial, limits, Wide, initial);
    }

    private static void Wait(CameraRig rig, double seconds)
    {
        for (var left = seconds; left > 0; left -= Frame)
        {
            rig.Update(CameraMoves.None, 0, TimeSpan.FromSeconds(Math.Min(Frame, left)));
        }
    }

    [Fact]
    public void Ca14_NewGame_LooksAtTheStartPointWithTheInitialValues()
    {
        var start = CameraRig.NewGame(CameraFixtures.Initial, 1800, 2100);

        Assert.Equal(new CameraState(1800, 2100, 150, 0, 45), Rig(start).Desired);
    }

    [Fact]
    public void Ca15_Load_RestoresTheFourDesiredValues()
    {
        var saved = new CameraState(321, 3210, 700, 215, 62);

        Assert.Equal(saved, Rig(saved).Desired);
    }

    [Fact]
    public void Ca15_Load_ClipsEveryValueToItsRange()
    {
        var rig = Rig(new CameraState(-50, 9000, 1, 370, 120));

        Assert.Equal(new CameraState(0, MapSizeM, 5, 10, 90), rig.Desired);
    }

    [Theory]
    [InlineData(0, 0.3)]
    [InlineData(1000, 0.65)]
    [InlineData(3000, 1.0)]
    public void Ca16_Flight_LastsWhatF6GivesAndKeepsTheOtherValues(double travelM, double durationS)
    {
        var rig = Rig(West);

        rig.FlyTo(West.PivotX + travelM, West.PivotZ, reduceMotion: false);
        Wait(rig, durationS - 0.02);
        Assert.True(rig.Flying);
        Wait(rig, 0.04);

        Assert.False(rig.Flying);
        Assert.Equal(West with { PivotX = West.PivotX + travelM }, rig.Desired);
    }

    [Theory]
    [InlineData(CameraMoves.Forward, 0)]
    [InlineData(CameraMoves.RotateLeft, 0)]
    [InlineData(CameraMoves.TiltUp, 0)]
    [InlineData(CameraMoves.None, 1)]
    public void Ca17_MovingTheCamera_StopsTheFlightWhereItIs(CameraMoves moves, double zoomSteps)
    {
        var rig = Rig(West);
        rig.FlyTo(3000, 2000, reduceMotion: false);
        Wait(rig, 0.3);
        var there = rig.Desired;

        rig.Update(moves, zoomSteps, TimeSpan.Zero);
        Wait(rig, 1);

        Assert.False(rig.Flying);
        Assert.Equal(there.PivotX, rig.Desired.PivotX, 0.001);
        Assert.Equal(there.PivotZ, rig.Desired.PivotZ, 0.001);
    }

    // A drag of the mouse is not a move of Update: the gestures stop the flight by themselves.
    [Fact]
    public void Ca17_StopFlight_LeavesThePivotWhereItIs()
    {
        var rig = Rig(West);
        rig.FlyTo(3000, 2000, reduceMotion: false);
        Wait(rig, 0.3);
        var there = rig.Desired;

        rig.StopFlight();
        Wait(rig, 1);

        Assert.False(rig.Flying);
        Assert.Equal(there, rig.Desired);
    }

    [Fact]
    public void Ca36_SecondRequest_WinsWithoutAJumpAndLastsFromWhereItIs()
    {
        var rig = Rig(West);
        rig.FlyTo(3000, 2000, reduceMotion: false);
        Wait(rig, 0.3);
        var there = rig.Desired;

        rig.FlyTo(there.PivotX, there.PivotZ + 1000, reduceMotion: false);

        Assert.Equal(there, rig.Desired);
        Wait(rig, 0.63);
        Assert.True(rig.Flying);
        Wait(rig, 0.04);
        Assert.False(rig.Flying);
        Assert.Equal(there with { PivotZ = there.PivotZ + 1000 }, rig.Desired);
    }

    [Fact]
    public void Ca36b_Destination_IsClippedToTheMap()
    {
        var rig = Rig(West);

        rig.FlyTo(5000, 2000, reduceMotion: false);
        Wait(rig, 2);

        Assert.Equal(MapSizeM, rig.Desired.PivotX);
        Assert.Equal(2000, rig.Desired.PivotZ);
    }

    [Theory]
    [InlineData(135, 90)]
    [InlineData(350, 360)]
    public void Ca48_North_TurnsTheShortWayWithoutMovingThePivot(double fromDeg, double pastDeg)
    {
        var rig = Rig(West with { YawDeg = fromDeg });

        rig.TurnNorth();
        Wait(rig, 0.1);
        var middle = rig.Desired.YawDeg;
        Wait(rig, 0.22);

        Assert.InRange(middle, Math.Min(fromDeg, pastDeg), Math.Max(fromDeg, pastDeg));
        Assert.Equal(West with { YawDeg = 0 }, rig.Desired);
    }

    [Fact]
    public void Ca48_MovingTheCamera_StopsTheTurnToNorth()
    {
        var rig = Rig(West with { YawDeg = 135 });
        rig.TurnNorth();
        Wait(rig, 0.1);

        rig.Update(CameraMoves.None, 1, TimeSpan.Zero);
        var yawDeg = rig.Desired.YawDeg;
        Wait(rig, 1);

        Assert.Equal(yawDeg, rig.Desired.YawDeg);
    }

    [Fact]
    public void Ca53f_ReducedMotion_ArrivesInTheSameFrame()
    {
        static double Step(double x, double z) => x < 2000 ? 0 : 80;
        var rig = Rig(West, Step);

        rig.FlyTo(3000, 2000, reduceMotion: true);

        Assert.False(rig.Flying);
        Assert.Equal(West with { PivotX = 3000 }, rig.Desired);
        Assert.Equal(80, rig.PivotHeightM, 0.001);
    }
}
