using System;
using System.Collections.Generic;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

internal sealed class FakeCeiling(Func<double?> underside) : IViewCeiling
{
    public double? UndersideHeightAt(WorldPoint point) => underside();
}

/// <summary>The far pitch and the ground between the camera and the pivot (camara-y-controles, rule 5; F7).</summary>
public class LineOfSightTests
{
    private const double MapSizeM = 512;
    private const double Centre = 256;
    private const double Wide = 16.0 / 9;
    private const double Tall = 9.0 / 16;

    // Cells of 2 m, those of the game: the walk of the line of sight steps half of one.
    private const int GameCells = 256;

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private static CameraRig Rig(
        CameraState initial,
        TerrainHeightSampler ground,
        double mapSizeM = MapSizeM,
        double aspect = Wide,
        IViewCeiling? ceiling = null)
    {
        var limits = new CameraConstraints(CameraFixtures.Initial, ground, new DryGround(), mapSizeM)
        {
            Ceiling = ceiling,
        };

        return new CameraRig(CameraFixtures.Initial, limits, aspect, initial);
    }

    private static TerrainHeightSampler Flat(double mapSizeM = MapSizeM) =>
        CameraFixtures.Relief(mapSizeM, (_, _) => 0);

    private static CameraState At(double distanceM, double pitchDeg) => new(Centre, Centre, distanceM, 0, pitchDeg);

    private static void Wait(CameraRig rig, double seconds)
    {
        for (var left = seconds; left > 1e-9; left -= Frame.TotalSeconds)
        {
            rig.Update(CameraMoves.None, 0, TimeSpan.FromSeconds(Math.Min(left, Frame.TotalSeconds)));
        }
    }

    [Theory]
    [InlineData(-1, 15, 18.75)]
    [InlineData(1, 15, 12)]
    public void Ca11e_AZoomStepFarAway_MovesThePitchSmoothlyInBothDirections(double steps, double fromDeg, double toDeg)
    {
        var rig = Rig(new CameraState(2000, 2000, 3000, 0, 5), Flat(4000), 4000);
        Assert.Equal(fromDeg, rig.Effective.PitchDeg, 0.1);

        var previous = rig.Effective.PitchDeg;
        var zoom = steps;
        for (var frame = 0; frame < 20; frame++)
        {
            rig.Update(CameraMoves.None, zoom, Frame);
            zoom = 0;

            Assert.InRange(Math.Abs(rig.Effective.PitchDeg - previous), 0, 1);
            previous = rig.Effective.PitchDeg;
        }

        Assert.Equal(toDeg, rig.Effective.PitchDeg, 0.1);
        Assert.Equal(5, rig.Desired.PitchDeg);
        Assert.True(rig.LimitedByDistance);
        Assert.False(rig.LimitedByGround);
    }

    [Theory]
    [InlineData(1000, 5)]
    [InlineData(3500, 17.5)]
    [InlineData(6000, 30)]
    [InlineData(8000, 30)]
    public void Ca46e_TheSmallestPitch_GrowsWithTheDistance(double distanceM, double pitchDeg)
    {
        var rig = Rig(new CameraState(2000, 2000, distanceM, 0, 5), Flat(4000), 4000, Tall);

        Assert.Equal(distanceM, rig.Effective.DistanceM, 0.001);
        Assert.Equal(pitchDeg, rig.Effective.PitchDeg, 0.1);
        Assert.Equal(pitchDeg > 5, rig.LimitedByDistance);
    }

    [Fact]
    public void Ca40_ValuesOutOfRange_AreClippedAndTheFarPitchApplies()
    {
        var rig = Rig(new CameraState(5000, 2000, 9000, 0, 2), Flat(4000), 4000);

        Wait(rig, 0.3);

        Assert.Equal((4000, 2000), (rig.Desired.PivotX, rig.Desired.PivotZ));
        Assert.Equal(6369, rig.Desired.DistanceM, 1.0);
        Assert.Equal(5, rig.Desired.PitchDeg);
        Assert.Equal(30, rig.Effective.PitchDeg, 0.1);
    }

    // A cone of 30 m, 100 m west of the pivot: the camera passes behind it half way through a turn of 180 degrees.
    private static TerrainHeightSampler Hill() => CameraFixtures.Relief(
        MapSizeM, (x, z) => Math.Max(0, 30 - (Math.Sqrt(Math.Pow(x - (Centre - 100), 2) + Math.Pow(z - Centre, 2)) / 2)), GameCells);

    // Whether the straight line from the ground at the pivot to the camera stays over the terrain.
    internal static bool Sees(TerrainHeightSampler ground, CameraRig rig, double pitchDeg, double stepM = 0.5)
    {
        var view = rig.Effective;
        var pitch = CameraFormulas.Radians(pitchDeg);
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(view.YawDeg));
        var back = view.DistanceM * Math.Cos(pitch);
        double from = ground.HeightAt(new WorldPoint((float)view.PivotX, (float)view.PivotZ));
        var to = rig.PivotHeightM + (view.DistanceM * Math.Sin(pitch));
        for (var along = stepM; along < back; along += stepM)
        {
            var point = new WorldPoint((float)(view.PivotX - (sinYaw * along)), (float)(view.PivotZ + (cosYaw * along)));
            if (ground.HeightAt(point) > from + ((to - from) * along / back) + 0.05)
            {
                return false;
            }
        }

        return true;
    }

    [Fact]
    public void Ca12_TurningPastAHill_RaisesThePitchOnceAndBringsItBackOnce()
    {
        var ground = Hill();
        var rig = Rig(At(200, 10), ground);
        var pitches = new List<double> { rig.Effective.PitchDeg };
        var falling = false;

        for (var frame = 0; frame < 160; frame++)
        {
            var turning = rig.Desired.YawDeg < 180;
            rig.Update(turning ? CameraMoves.RotateRight : CameraMoves.None, 0, Frame);
            var now = rig.Effective.PitchDeg;

            if (!falling && now < pitches[^1] - 1e-6)
            {
                falling = true;
                Assert.True(Sees(ground, rig, 8), $"started to come down at yaw {rig.Desired.YawDeg}");
            }

            Assert.False(falling && now > pitches[^1] + 1e-6, $"rose again at yaw {rig.Desired.YawDeg}");
            Assert.True(Sees(ground, rig, now), $"cut at yaw {rig.Desired.YawDeg}");
            Assert.Equal(200, rig.Effective.DistanceM, 0.001);
            pitches.Add(now);
        }

        Assert.True(falling);
        Assert.Contains(pitches, pitch => pitch > 12);
        Assert.Equal(10, pitches[^1], 0.1);
    }

    [Fact]
    public void Ca12_WithRandomMovesOverRelief_TheTerrainNeverCutsTheLineOfSight()
    {
        var random = new Random(20261214);
        var ground = CameraFixtures.Relief(
            MapSizeM, (x, z) => 20 + (15 * Math.Sin(x / 37)) + (12 * Math.Cos(z / 23)), GameCells);

        for (var sequence = 0; sequence < 100; sequence++)
        {
            var rig = Rig(At(5 + (random.NextDouble() * 300), 5 + (random.NextDouble() * 40)), ground);
            for (var frame = 0; frame < 30; frame++)
            {
                rig.Update((CameraMoves)random.Next(256), 0, TimeSpan.FromMilliseconds(5 + random.Next(100)));

                Assert.True(Sees(ground, rig, rig.Effective.PitchDeg), $"{rig.Effective}");
            }
        }
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(2, 5)]
    public void Ca12b_UnderSomethingThatHidesThePivotFromAbove_TheDistanceShortens(double underside, double distanceM)
    {
        var rig = Rig(At(200, 45), Flat(), ceiling: new FakeCeiling(() => underside));

        Assert.Equal(distanceM, rig.Effective.DistanceM, 0.001);
        Assert.Equal(200, rig.Desired.DistanceM);
        Assert.True(rig.LimitedByGround);
    }

    [Fact]
    public void Ca12b_WhenAHillWouldLiftTheViewOverTheCover_TheCameraStaysUnderIt()
    {
        var rig = Rig(At(200, 5) with { YawDeg = 90 }, Hill(), ceiling: new FakeCeiling(() => 20));

        var view = rig.Effective;
        var heightM = rig.PivotHeightM + (view.DistanceM * Math.Sin(CameraFormulas.Radians(view.PitchDeg)));

        Assert.True(heightM <= 20, $"{heightM} m, over the cover: {view}");
    }

    [Fact]
    public void Ca12b_OnceUncovered_TheDistanceComesBackSmoothly()
    {
        double? underside = 20;
        var rig = Rig(At(200, 45), Flat(), ceiling: new FakeCeiling(() => underside));

        underside = null;
        Wait(rig, 0.1);
        var halfway = rig.Effective.DistanceM;
        Wait(rig, 0.2);

        Assert.InRange(halfway, 30, 190);
        Assert.Equal(200, rig.Effective.DistanceM, 0.001);
        Assert.False(rig.LimitedByGround);
    }

    [Fact]
    public void Ca38_TerraformingUnderTheCamera_NeverLeavesItTooCloseAndThePivotFollows()
    {
        const double SmallMapM = 64;
        var relief = new CameraFixtures.EditableRelief(SmallMapM, (_, _) => 0);
        var rig = Rig(new CameraState(32, 32, 17.21, 0, 5), relief.Sampler, SmallMapM);

        relief.Set((_, z) => z > 40 ? 3 : 0);
        for (var frame = 0; frame < 20; frame++)
        {
            rig.Update(CameraMoves.None, 0, Frame);
            var view = rig.Effective;
            var pitch = CameraFormulas.Radians(view.PitchDeg);
            var below = new WorldPoint(32, (float)(32 + (view.DistanceM * Math.Cos(pitch))));
            var overM = rig.PivotHeightM + (view.DistanceM * Math.Sin(pitch)) - relief.Sampler.HeightAt(below);

            Assert.True(overM >= 1.49, $"{overM} m over the ground");
            Assert.Equal((32, 32), (view.PivotX, view.PivotZ));
        }

        relief.Set((_, _) => -3);
        Wait(rig, 0.3);

        Assert.Equal(-3, rig.PivotHeightM, 0.001);
    }
}
