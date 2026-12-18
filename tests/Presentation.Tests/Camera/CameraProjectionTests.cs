using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>Projection, cursor ray, F3 and clipping planes (camara-y-controles, rule 10; CA-20, CA-46).</summary>
public class CameraProjectionTests
{
    private const double MapSizeM = 4000;
    private const double PivotHeightM = 12;

    private static readonly CameraViewport Screen = new(50, 1920, 1080);

    private static CameraProjection Look(CameraState state, double pivotHeightM = PivotHeightM) =>
        new(state, pivotHeightM, Screen, CameraClipping.For(CameraFixtures.Initial, state.DistanceM));

    private static Vector3 PivotOf(CameraState state) =>
        new((float)state.PivotX, (float)PivotHeightM, (float)state.PivotZ);

    [Theory]
    [InlineData(100, 0, 45)]
    [InlineData(5, 137, 17.5)]
    [InlineData(6369, 45, 90)]
    [InlineData(1000, 270, 5)]
    public void ThePivot_ProjectsOnTheCentreOfTheView(double distanceM, double yawDeg, double pitchDeg)
    {
        var state = new CameraState(2000, 1500, distanceM, yawDeg, pitchDeg);

        var pixel = Look(state).Project(PivotOf(state));

        Assert.NotNull(pixel);
        Assert.Equal(960, pixel.Value.X, 0.5);
        Assert.Equal(540, pixel.Value.Y, 0.5);
    }

    // North is -Z and the yaw turns clockwise: the camera stands behind the pivot, opposite to where it looks.
    [Theory]
    [InlineData(0, 2000, 2070.71)]
    [InlineData(90, 1929.29, 2000)]
    [InlineData(180, 2000, 1929.29)]
    public void ThePosition_ComesFromTheFourValues(double yawDeg, double x, double z)
    {
        var position = Look(new CameraState(2000, 2000, 100, yawDeg, 45)).Position;

        Assert.Equal(x, position.X, 0.01);
        Assert.Equal(PivotHeightM + 70.71, position.Y, 0.01);
        Assert.Equal(z, position.Z, 0.01);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(90)]
    public void WithNorthUp_EastIsToTheRightAndNorthIsAbove(double pitchDeg)
    {
        var state = new CameraState(2000, 2000, 100, 0, pitchDeg);
        var view = Look(state);

        var east = view.Project(PivotOf(state) + new Vector3(10, 0, 0));
        var north = view.Project(PivotOf(state) + new Vector3(0, 0, -10));

        Assert.True(east!.Value.X > 961);
        Assert.True(north!.Value.Y < 539);
    }

    [Fact]
    public void TheMatrices_PutThePivotAheadOfTheCameraAtItsDistance()
    {
        var state = new CameraState(2000, 2000, 100, 30, 45);
        var view = Look(state);

        var inCamera = Vector3.Transform(PivotOf(state), view.View);
        var clip = Vector4.Transform(new Vector4(inCamera, 1), view.Projection);

        // Single precision two kilometres from the origin: a few millimetres.
        Assert.Equal(0, inCamera.X, 0.01);
        Assert.Equal(0, inCamera.Y, 0.01);
        Assert.Equal(-100, inCamera.Z, 0.01);
        Assert.Equal(100, clip.W, 0.01);
        Assert.Equal(100, view.DepthOf(PivotOf(state)), 0.001);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(20, 3, -15)]
    [InlineData(-35, -2, 25)]
    [InlineData(40, 0, 40)]
    public void TheRayOfAProjectedPixel_PassesThroughThePoint(float x, float y, float z)
    {
        var state = new CameraState(2000, 2000, 100, 63, 40);
        var view = Look(state);
        var point = PivotOf(state) + new Vector3(x, y, z);

        var ray = view.RayThrough(view.Project(point)!.Value);

        var along = Vector3.Dot(point - ray.Origin, ray.Direction);
        Assert.Equal(1, ray.Direction.Length(), 0.0001);
        Assert.True(along > 0);
        Assert.True(Vector3.Distance(point, ray.Origin + (ray.Direction * along)) <= 0.1f);
    }

    [Fact]
    public void APointBehindTheCamera_HasNoPixel()
    {
        var state = new CameraState(2000, 2000, 100, 0, 5);

        Assert.Null(Look(state).Project(PivotOf(state) + new Vector3(0, 0, 500)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4000, 0)]
    [InlineData(0, 4000)]
    [InlineData(4000, 4000)]
    public void Ca46_AtTheFarthestDistance_EveryCornerOfTheMapIsInView(float x, float z)
    {
        var maxDistanceM = CameraFormulas.MaxDistanceM(
            MapSizeM, 1.05, CameraFormulas.MinFieldOfViewDeg(50, 16.0 / 9), 15_000);
        var view = Look(new CameraState(2000, 2000, maxDistanceM, 45, 90), pivotHeightM: 0);

        var pixel = view.Project(new Vector3(x, 0, z));

        Assert.NotNull(pixel);
        Assert.InRange(pixel.Value.X, 0, 1920);
        Assert.InRange(pixel.Value.Y, 0, 1080);
    }

    [Theory]
    [InlineData(50, 0.086, 0.002)]
    [InlineData(30, 0.0496, 0.001)]
    [InlineData(90, 0.185, 0.002)]
    public void Ca20_F3_GivesTheMetresPerPixelAtADepth(double fieldOfViewDeg, double expected, double tolerance)
    {
        Assert.Equal(expected, CameraProjection.MetresPerPixel(100, fieldOfViewDeg, 1080), tolerance);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(1000)]
    public void Clipping_TheNearPlane_GrowsWithTheDistance(double distanceM)
    {
        var near = CameraClipping.For(CameraFixtures.Initial, distanceM).NearM;
        var twice = CameraClipping.For(CameraFixtures.Initial, 2 * distanceM).NearM;

        Assert.Equal(2 * near, twice, 0.0001);
        Assert.InRange(near, 0, distanceM / 10);
    }

    // Up to the distance where F7 starts, the pitch may stay low and a hill may leave the camera at its minimum
    // height: a near plane farther than that height would cut the ground in front of it.
    [Theory]
    [InlineData(5)]
    [InlineData(150)]
    [InlineData(1000)]
    public void Clipping_WhereTheCameraMayBeLow_TheNearPlaneStaysUnderItsMinimumHeight(double distanceM)
    {
        var near = CameraClipping.For(CameraFixtures.Initial, distanceM).NearM;

        Assert.True(near <= CameraFixtures.Initial.MinHeightAboveGroundM);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(150)]
    [InlineData(15_000)]
    public void Clipping_TheFarPlane_IsTheViewDistanceWithinTheRatioCap(double distanceM)
    {
        var planes = CameraClipping.For(CameraFixtures.Initial, distanceM);

        Assert.Equal(20_000, planes.FarM);
        Assert.True(planes.NearM > 0);
        Assert.True(planes.FarM / planes.NearM <= CameraClipping.MaxFarToNearRatio);
    }

    [Fact]
    public void VisibleGround_TopDownOverTheCentre_IsACentredBoxOfKnownSide()
    {
        var (min, max) = Look(new CameraState(2000, 2000, 100, 0, 90)).VisibleGround(MapSizeM);

        var halfHeight = 100 * Math.Tan(25 * Math.PI / 180);
        var halfWidth = halfHeight * 1920 / 1080;
        Assert.Equal(2000 - halfWidth, min.X, 0.01);
        Assert.Equal(2000 - halfHeight, min.Z, 0.01);
        Assert.Equal(2000 + halfWidth, max.X, 0.01);
        Assert.Equal(2000 + halfHeight, max.Z, 0.01);
    }

    [Fact]
    public void VisibleGround_WithTheHorizonInView_IsClippedToTheMap()
    {
        var (min, max) = Look(new CameraState(2000, 2000, 100, 0, 5)).VisibleGround(MapSizeM);

        Assert.Equal(0, min.Z);
        Assert.InRange(min.X, 0, 2000);
        Assert.InRange(max.X, 2000, MapSizeM);
        Assert.InRange(max.Z, 2000, MapSizeM);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(MapSizeM, MapSizeM, 180)]
    [InlineData(0, MapSizeM, 90)]
    public void VisibleGround_FromACorner_StaysInTheMapWithTheMinimumUnderTheMaximum(double x, double z, double yawDeg)
    {
        var (min, max) = Look(new CameraState(x, z, 300, yawDeg, 30)).VisibleGround(MapSizeM);

        Assert.InRange(min.X, 0, MapSizeM);
        Assert.InRange(min.Z, 0, MapSizeM);
        Assert.InRange(max.X, 0, MapSizeM);
        Assert.InRange(max.Z, 0, MapSizeM);
        Assert.True(min.X <= max.X && min.Z <= max.Z);
    }

    [Fact]
    public void VisibleGround_AllocatesNothing()
    {
        var view = Look(new CameraState(2000, 2000, 100, 63, 40));
        _ = view.VisibleGround(MapSizeM);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 600; frame++)
        {
            _ = view.VisibleGround(MapSizeM);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void ProjectingAndCasting_AllocateNothing()
    {
        var state = new CameraState(2000, 2000, 100, 63, 40);
        var point = PivotOf(state);
        _ = Look(state).RayThrough(Look(state).Project(point)!.Value);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            var view = Look(state);
            _ = view.RayThrough(view.Project(point)!.Value);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
