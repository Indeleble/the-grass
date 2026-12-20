using System;
using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

internal sealed class DryGround : IWaterSurfaceView
{
    public float? CeilingAt(WorldPoint point) => null;

    public float? SurfaceAt(WorldPoint point) => null;
}

/// <summary>Water whose surface under a point is the ceiling too, unless a surface is given apart.</summary>
internal sealed class FakeWater(Func<WorldPoint, float?> ceiling, Func<WorldPoint, float?>? surface = null)
    : IWaterSurfaceView
{
    public float? CeilingAt(WorldPoint point) => ceiling(point);

    public float? SurfaceAt(WorldPoint point) => (surface ?? ceiling)(point);
}

/// <summary>The hard height limits over ground and water (camara-y-controles, rules 1 and 5; F5).</summary>
public class CameraConstraintsTests
{
    private const double MapSizeM = 512;
    private const double Centre = 256;
    private const double Wide = 16.0 / 9;

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(10);

    private static CameraRig Rig(
        double distanceM, double pitchDeg, TerrainHeightSampler? ground = null, IWaterSurfaceView? water = null)
    {
        var limits = new CameraConstraints(
            CameraFixtures.Initial, ground ?? Flat(), water ?? new DryGround(), MapSizeM);
        var initial = new CameraState(Centre, Centre, distanceM, 0, pitchDeg);

        return new CameraRig(CameraFixtures.Initial, limits, Wide, initial);
    }

    private static TerrainHeightSampler Flat() => CameraFixtures.Relief(MapSizeM, (_, _) => 0);

    // Zoom steps that take the camera from one distance to another in a single frame (F2).
    private static double Steps(double fromM, double toM) => Math.Log(fromM / toM) / Math.Log(1.25);

    private static double HeightOverPivot(CameraRig rig) =>
        rig.Effective.DistanceM * Math.Sin(rig.Effective.PitchDeg * Math.PI / 180);

    [Theory]
    [InlineData(5, 17.46)]
    [InlineData(10, 8.63)]
    [InlineData(20, 5)]
    public void F5_TheSmallestPitchOnFlatGround_DependsOnTheDistance(double distanceM, double pitchDeg)
    {
        Assert.Equal(pitchDeg, CameraFormulas.MinPitchOnFlatDeg(5, 1.5, distanceM), 0.01);
    }

    [Fact]
    public void Ca11_ComingCloserOnFlatGround_RaisesTheEffectivePitchInTheSameFrame()
    {
        var rig = Rig(20, 5);

        rig.Update(CameraMoves.None, Steps(20, 5), Frame);

        Assert.Equal(17.46, rig.Effective.PitchDeg, 0.1);
        Assert.True(HeightOverPivot(rig) >= 1.49);
        Assert.Equal(5, rig.Desired.PitchDeg);
    }

    [Fact]
    public void Ca11_TheFirstFrame_IsAlreadyWithinTheLimits()
    {
        Assert.Equal(17.46, Rig(5, 5).Effective.PitchDeg, 0.1);
    }

    // The pitch of a return at 0.1, 0.2 and 0.3 s with frames of one length.
    private static List<double> Return(double frameS)
    {
        var rig = Rig(5, 5);
        var samples = new List<double>();
        var now = 0.0;
        var previous = rig.Effective.PitchDeg;
        var zoom = Steps(5, 20);
        foreach (var instant in new[] { 0.1, 0.2, 0.3 })
        {
            while (instant - now > 1e-9)
            {
                var step = Math.Min(frameS, instant - now);
                rig.Update(CameraMoves.None, zoom, TimeSpan.FromSeconds(step));
                (zoom, now) = (0, now + step);
                Assert.True(rig.Effective.PitchDeg <= previous);
                previous = rig.Effective.PitchDeg;
            }

            samples.Add(previous);
        }

        return samples;
    }

    [Theory]
    [InlineData(0.02)]
    [InlineData(0.03)]
    public void Ca11c_TheReturn_IsMonotonicAndTheSameAtAnyFrameRate(double frameS)
    {
        var reference = Return(0.01);
        var other = Return(frameS);

        Assert.InRange(reference[0], 5.5, 17);
        Assert.Equal(5, reference[2], 0.1);
        for (var sample = 0; sample < reference.Count; sample++)
        {
            Assert.Equal(reference[sample], other[sample], 0.1);
        }
    }

    [Fact]
    public void Ca11d_TiltingAwayFromTheLimit_StartsFromTheEffectivePitch()
    {
        var rig = Rig(5, 5);
        Assert.True(rig.LimitedByGround);

        for (var frame = 0; frame < 10; frame++)
        {
            rig.Update(CameraMoves.TiltUp, 0, Frame);
        }

        Assert.Equal(23.46, rig.Effective.PitchDeg, 0.1);
        Assert.Equal(23.46, rig.Desired.PitchDeg, 0.1);
        Assert.False(rig.LimitedByGround);
    }

    [Fact]
    public void Ca11d_TiltingTowardsTheLimit_ChangesOnlyTheDesiredPitch()
    {
        var rig = Rig(5, 10);
        var before = rig.Effective.PitchDeg;

        for (var frame = 0; frame < 10; frame++)
        {
            rig.Update(CameraMoves.TiltDown, 0, Frame);
        }

        Assert.Equal(5, rig.Desired.PitchDeg, 0.001);
        Assert.Equal(before, rig.Effective.PitchDeg, 0.001);
        Assert.True(rig.LimitedByGround);
    }

    [Fact]
    public void WithoutALimit_TiltingDown_ActsAtOnce()
    {
        var rig = Rig(100, 45);

        rig.Update(CameraMoves.TiltDown, 0, TimeSpan.FromSeconds(0.1));

        Assert.Equal(39, rig.Effective.PitchDeg, 0.001);
        Assert.False(rig.LimitedByGround);
    }

    [Fact]
    public void Ca13_OverWater_TheLimitAndThePivotUseTheSurface()
    {
        var rig = Rig(5, 5, water: new FakeWater(_ => 0.8f));

        rig.Update(CameraMoves.None, 0, Frame);

        Assert.Equal(0.8, rig.PivotHeightM, 0.001);
        Assert.True(rig.PivotHeightM + HeightOverPivot(rig) - 0.8 >= 1.49);
    }

    [Fact]
    public void Ca13b_WhenTheWaterRises_TheCameraIsNeverTooCloseToIt()
    {
        var surfaceM = 0f;
        var rig = Rig(5, 5, water: new FakeWater(_ => surfaceM));

        for (var frame = 1; frame <= 60; frame++)
        {
            surfaceM = Math.Min(1, frame * 0.1f);
            rig.Update(CameraMoves.None, 0, Frame);

            Assert.True(rig.PivotHeightM + HeightOverPivot(rig) - surfaceM >= 1.49);
        }

        Assert.Equal(1, rig.PivotHeightM, 0.001);
    }

    [Fact]
    public void WhenTheGroundDrops_ThePivotFollowsItSmoothlyAndArrivesInTheSmoothingTime()
    {
        var surfaceM = 10f;
        var rig = Rig(100, 45, water: new FakeWater(_ => surfaceM));

        surfaceM = 2;
        rig.Update(CameraMoves.None, 0, TimeSpan.FromSeconds(0.1));
        var halfway = rig.PivotHeightM;
        rig.Update(CameraMoves.None, 0, TimeSpan.FromSeconds(0.2));

        Assert.InRange(halfway, 2.5, 9.5);
        Assert.Equal(2, rig.PivotHeightM, 0.001);
    }

    [Fact]
    public void Ca11b_RandomSequencesOverRelief_NeverBreakTheLimits()
    {
        var random = new Random(20261213);
        var (phaseX, phaseZ) = (random.NextDouble() * 7, random.NextDouble() * 7);
        var ground = CameraFixtures.Relief(
            MapSizeM, (x, z) => 20 + (15 * Math.Sin((x / 37) + phaseX)) + (12 * Math.Cos((z / 23) + phaseZ)));
        var water = new FakeWater(point => ground.HeightAt(point) < 12 ? 12 : null);

        for (var sequence = 0; sequence < 1000; sequence++)
        {
            var rig = Rig(5 + (random.NextDouble() * random.NextDouble() * 400), 5 + (random.NextDouble() * 85), ground, water);
            for (var frame = 0; frame < 30; frame++)
            {
                var moves = (CameraMoves)random.Next(256);
                var zoom = random.Next(4) == 0 ? (random.NextDouble() * 12) - 6 : 0;
                rig.Update(moves, zoom, TimeSpan.FromMilliseconds(5 + random.Next(100)));

                AssertWithinLimits(rig, ground, water);
            }
        }
    }

    // The position is the one of the projection, so that both agree on where the camera stands.
    private static void AssertWithinLimits(CameraRig rig, TerrainHeightSampler ground, FakeWater water)
    {
        var effective = rig.Effective;
        var position = new CameraProjection(
            effective, rig.PivotHeightM, new CameraViewport(50, 1920, 1080), new ClipPlanes(0.1, 20_000)).Position;
        var below = new WorldPoint(position.X, position.Z);
        var levelM = Math.Max(ground.HeightAt(below), water.CeilingAt(below) ?? float.MinValue);

        Assert.True(position.Y - levelM >= 1.49, $"{effective} at {position}: {position.Y - levelM} m over {levelM}");
        Assert.True(effective.DistanceM >= 5 - 1e-9);
        Assert.InRange(effective.PitchDeg, 5, 90);
    }
}
