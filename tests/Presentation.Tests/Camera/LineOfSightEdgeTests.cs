using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>
/// The walk of the line of sight: it ends where the ground stops changing, steps half a terrain cell and looks at every
/// bend of the ground.
/// </summary>
public class LineOfSightEdgeTests
{
    // 32 cells of 2 m, the cells of the game.
    private const double MapSizeM = 64;
    private const double Centre = 32;

    private static List<WorldPoint> Queried(TerrainHeightSampler ground, double mapSizeM, CameraState wanted)
    {
        var points = new List<WorldPoint>();
        var water = new FakeWater(point =>
        {
            points.Add(point);
            return null;
        });
        var limits = new CameraConstraints(CameraFixtures.Initial, ground, water, mapSizeM);

        limits.Resolve(wanted, TimeSpan.Zero);

        return points;
    }

    private static TerrainHeightSampler Flat(double mapSizeM) => CameraFixtures.Relief(mapSizeM, (_, _) => 0);

    private static bool IsOutside(WorldPoint point) =>
        point.X < 0 || point.X > MapSizeM || point.Z < 0 || point.Z > MapSizeM;

    [Theory]
    [InlineData(90, 4, Centre)]
    [InlineData(270, 60, Centre)]
    [InlineData(0, Centre, 60)]
    [InlineData(180, Centre, 4)]
    [InlineData(45, 4, 60)]
    public void TheWalk_EndsAtTheEdgeOfTheMap(double yawDeg, double pivotX, double pivotZ)
    {
        var queried = Queried(Flat(MapSizeM), MapSizeM, new CameraState(pivotX, pivotZ, 40, yawDeg, 30));

        // Only what stands under the camera is still asked for beyond the edge.
        Assert.InRange(queried.Where(IsOutside).Distinct().Count(), 0, 1);
        Assert.InRange(queried.Count, 1, 20);
    }

    [Theory]
    [InlineData(32, 0.5)]
    [InlineData(64, 1)]
    [InlineData(512, 8)]
    public void TheWalk_StepsHalfACell(double mapSizeM, double stepM)
    {
        var centre = mapSizeM / 2;
        var queried = Queried(Flat(mapSizeM), mapSizeM, new CameraState(centre, centre, mapSizeM / 4, 0, 30));

        var nearest = queried.Where(point => point.Z > centre + 1e-3).Min(point => point.Z - centre);

        Assert.Equal(stepM, nearest, 1e-3);
    }

    // The sine of a half turn is not quite zero, and must not read as leaving the map at once.
    [Theory]
    [InlineData(0, 180)]
    [InlineData(0, 360)]
    [InlineData(64, 180)]
    public void AlongAnEdgeOfTheMap_TheWalkGoesOn(double pivotX, double yawDeg)
    {
        var queried = Queried(Flat(MapSizeM), MapSizeM, new CameraState(pivotX, Centre, 40, yawDeg, 30));

        Assert.InRange(queried.Count, 25, int.MaxValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(135)]
    [InlineData(180)]
    [InlineData(225)]
    [InlineData(270)]
    [InlineData(315)]
    public void InsideTheMap_ThePitchIsThatOfAFineWalk(double yawDeg)
    {
        const double DistanceM = 25;
        const double FromDeg = 10;
        var ground = CameraFixtures.Relief(MapSizeM, (x, z) => 4 + (3 * Math.Sin(x / 5)) + (2 * Math.Cos(z / 3)));
        var limits = new CameraConstraints(CameraFixtures.Initial, ground, new DryGround(), MapSizeM);

        limits.Resolve(new CameraState(Centre, Centre, DistanceM, yawDeg, FromDeg), TimeSpan.Zero);

        // Never under the walk of one metre there was before, and next to one too fine to miss a bend.
        var before = WalkDeg(ground, yawDeg, DistanceM, FromDeg, 1);
        var fine = WalkDeg(ground, yawDeg, DistanceM, FromDeg, 0.01);
        Assert.InRange(limits.PitchDeg, before - 1e-6, fine + 1e-3);
        Assert.Equal(fine, limits.PitchDeg, 0.05);
    }

    // The skirt is drawn at the height of the edge cell, so a ridge that reaches the edge goes on beyond it.
    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(45)]
    public void LeavingTheMapAtAnAngle_TheSkirtNeverCutsTheLineOfSight(double yawDeg)
    {
        var ground = CameraFixtures.Relief(512, (_, z) => Math.Max(0, 30 - (Math.Abs(z - 356) / 2)), 256);
        var rig = Rig(new CameraState(10, 256, 200, yawDeg, 10), ground);

        Assert.True(
            LineOfSightTests.Sees(ground, rig, rig.Effective.PitchDeg), $"cut at {rig.Effective.PitchDeg} degrees");
    }

    [Fact]
    public void WithPivotsByTheFourEdges_TheTerrainNeverCutsTheLineOfSight()
    {
        const double SideM = 512;
        var random = new Random(20261226);
        var ground = CameraFixtures.Relief(
            SideM, (x, z) => 20 + (15 * Math.Sin(x / 37)) + (12 * Math.Cos(z / 23)), 256);

        for (var sample = 0; sample < 400; sample++)
        {
            var across = random.NextDouble() * 10;
            var along = random.NextDouble() * SideM;
            var (x, z) = (sample % 4) switch
            {
                0 => (across, along),
                1 => (SideM - across, along),
                2 => (along, across),
                _ => (along, SideM - across),
            };
            var view = new CameraState(
                x, z, 5 + (random.NextDouble() * 300), random.NextDouble() * 360, 5 + (random.NextDouble() * 40));
            var rig = Rig(view, ground);

            Assert.True(LineOfSightTests.Sees(ground, rig, rig.Effective.PitchDeg), $"{rig.Effective}");
        }
    }

    private static CameraRig Rig(CameraState initial, TerrainHeightSampler ground) =>
        new(CameraFixtures.Initial, new CameraConstraints(CameraFixtures.Initial, ground, new DryGround(), 512), 16.0 / 9, initial);

    // A ridge one cell wide, whose crest a walk of fixed steps passes by.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 0.25)]
    [InlineData(0, 0.5)]
    [InlineData(0, 0.75)]
    [InlineData(27, 0)]
    [InlineData(27, 0.25)]
    [InlineData(27, 0.5)]
    [InlineData(27, 0.75)]
    public void ARidgeOneCellWide_DoesNotSlipBetweenTwoSamples(double yawDeg, double shiftM)
    {
        // The cell whose centre is at z = 297, some 40 m ahead of the pivot.
        var ground = CameraFixtures.Relief(512, (_, z) => Math.Abs(z - 297) < 0.5 ? 5 : 0, 256);
        var rig = Rig(new CameraState(256, 256 + shiftM, 200, yawDeg, 5), ground);

        Assert.True(
            LineOfSightTests.Sees(ground, rig, rig.Effective.PitchDeg, 0.05), $"cut at {rig.Effective.PitchDeg} degrees");
    }

    // With a pivot microns short of a line of centres, the rounding of single precision must not read as a slope.
    [Fact]
    public void APivotAgainstALineOfCentres_ThePitchIsThatOfTheSlope()
    {
        const double SideM = 2048;
        const double FallPerM = 0.3;
        var ground = CameraFixtures.Relief(SideM, (x, _) => FallPerM * (2000 - x), 1024);
        var limits = new CameraConstraints(CameraFixtures.Initial, ground, new DryGround(), SideM);
        var x = 2000.5 + Math.Pow(2, -14) + 0.000002;

        limits.Resolve(new CameraState(x, 2001 - 0.00001, 100, 30, 5), TimeSpan.Zero);

        // At a yaw of 30 degrees the ground climbs half its fall towards the camera, which stays some metres over it:
        // less than one degree more at this distance.
        var slopeDeg = Math.Atan(FallPerM / 2) * 180 / Math.PI;
        Assert.InRange(limits.PitchDeg, slopeDeg - 0.1, slopeDeg + 1);
    }

    // A walk of fixed steps: the pivot on its ground, so that nothing lags behind it.
    private static double WalkDeg(
        TerrainHeightSampler ground, double yawDeg, double distanceM, double fromDeg, double stepM)
    {
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(yawDeg));
        double seenM = ground.HeightAt(new WorldPoint((float)Centre, (float)Centre));
        var from = CameraFormulas.Radians(fromDeg);
        var pitch = from;
        for (var along = stepM; along < distanceM * Math.Cos(pitch); along += stepM)
        {
            var point = new WorldPoint((float)(Centre - (sinYaw * along)), (float)(Centre + (cosYaw * along)));
            var slope = Math.Atan2(ground.HeightAt(point) - seenM - 1e-6, along);
            pitch = Math.Max(pitch, Math.Min(slope, Math.Acos(along / distanceM)));
        }

        return pitch > from ? pitch * 180 / Math.PI : fromDeg;
    }
}
