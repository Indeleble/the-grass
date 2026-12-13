using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>The ground under the cursor (camara-y-controles, rule 10; CA-20, CA-21, CA-43).</summary>
public class TerrainPickerTests
{
    private const double MapSizeM = 1000;
    private const double GrazingDeg = 2;
    private const double MaxDistanceM = 15_000;

    private static readonly CameraViewport View = new(50, 1920, 1080);
    private static readonly Vector2 Middle = new(960, 540);

    private static TerrainPicker Picker(TerrainHeightSampler ground) =>
        new(ground, CameraFixtures.Layout(MapSizeM), GrazingDeg);

    private static TerrainPicker Flat() => Picker(CameraFixtures.Relief(MapSizeM, (_, _) => 0));

    private static CameraProjection Camera(CameraState state, double pivotHeightM = 0) =>
        new(state, pivotHeightM, View, new ClipPlanes(0.1, 20_000));

    private static void AssertPoint(double x, double y, double z, double tolerance, Vector3? picked)
    {
        var point = Assert.NotNull(picked);
        Assert.Equal(x, point.X, tolerance);
        Assert.Equal(y, point.Y, tolerance);
        Assert.Equal(z, point.Z, tolerance);
    }

    [Fact]
    public void Ca20_TheMiddleOfTheView_IsThePivot()
    {
        var camera = Camera(new CameraState(500, 500, 100, 30, 45));

        var picked = Flat().PointUnder(camera.RayThrough(Middle), MaxDistanceM);

        AssertPoint(500, 0, 500, 0.1, picked);
    }

    [Fact]
    public void Ca21_TheSky_IsOutsideTheMap()
    {
        var camera = Camera(new CameraState(500, 500, 100, 0, 5));

        Assert.Null(Flat().PointUnder(camera.RayThrough(new Vector2(960, 0)), MaxDistanceM));
    }

    [Fact]
    public void Ca21_GroundOutsideTheMap_IsOutsideTheMap()
    {
        var camera = Camera(new CameraState(0, 500, 100, 0, 60));

        Assert.Null(Flat().PointUnder(camera.RayThrough(new Vector2(0, 540)), MaxDistanceM));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, true)]
    public void Ca21_ARayBelowTheGrazingAngle_IsOutsideTheMap(double pitchDeg, bool found)
    {
        var camera = Camera(new CameraState(500, 500, 200, 0, pitchDeg));

        var picked = Flat().PointUnder(camera.RayThrough(Middle), MaxDistanceM);

        Assert.Equal(found, picked is not null);
    }

    [Fact]
    public void Ca21_TheGrazingAngle_IsMeasuredAgainstTheSlope()
    {
        // A ray one degree under the horizontal that meets a hill side rising towards it hits it well above 2 degrees.
        var rising = Picker(CameraFixtures.Relief(MapSizeM, (_, z) => Math.Max(0, 500 - z)));
        var down = (float)CameraFormulas.Radians(1);
        var ray = new CameraRay(new Vector3(500, 100, 700), new Vector3(0, -MathF.Sin(down), -MathF.Cos(down)));

        Assert.NotNull(rising.PointUnder(ray, MaxDistanceM));
    }

    [Fact]
    public void ARayBeyondTheReach_FindsNothing()
    {
        var camera = Camera(new CameraState(500, 500, 100, 0, 45));

        Assert.Null(Flat().PointUnder(camera.RayThrough(Middle), 50));
    }

    [Fact]
    public void ARayStraightDown_HitsTheGroundBelow()
    {
        var picker = Picker(CameraFixtures.Relief(MapSizeM, (_, _) => 12));
        var ray = new CameraRay(new Vector3(321, 100, 654), -Vector3.UnitY);

        AssertPoint(321, 12, 654, 0.01, picker.PointUnder(ray, MaxDistanceM));
    }

    [Fact]
    public void ARayFromOutsideTheMap_HitsTheGroundInside()
    {
        var down = new Vector3(1, -0.5f, 0);
        var ray = new CameraRay(new Vector3(-100, 100, 500), Vector3.Normalize(down));

        AssertPoint(100, 0, 500, 0.01, Flat().PointUnder(ray, MaxDistanceM));
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(1700, 300)]
    [InlineData(960, 900)]
    public void Ca43_APickedPoint_IsTheOneThatWasProjected(float x, float y)
    {
        var relief = CameraFixtures.Relief(MapSizeM, (east, south) => 5 * Math.Sin(east / 60) * Math.Cos(south / 80));
        var height = relief.HeightAt(new WorldPoint(500, 500));
        var camera = Camera(new CameraState(500, 500, 100, 20, 40), height);
        var picker = Picker(relief);

        var first = Assert.NotNull(picker.PointUnder(camera.RayThrough(new Vector2(x, y)), MaxDistanceM));
        var pixel = Assert.NotNull(camera.Project(first));
        var again = picker.PointUnder(camera.RayThrough(pixel), MaxDistanceM);

        Assert.Equal(relief.HeightAt(new WorldPoint(first.X, first.Z)), first.Y, 0.01);
        AssertPoint(first.X, first.Y, first.Z, 0.1, again);
    }

    [Fact]
    public void AHillInFront_GivesTheFirstCut()
    {
        // A ridge 60 m high across z = 600; the ray from the south would go on to the flat ground behind it.
        var ridge = CameraFixtures.Relief(MapSizeM, (_, z) => Math.Max(0, 60 - Math.Abs(z - 600)));
        var ray = new CameraRay(new Vector3(500, 80, 900), Vector3.Normalize(new Vector3(0, -80, -500)));

        var point = Assert.NotNull(Picker(ridge).PointUnder(ray, MaxDistanceM));

        Assert.InRange(point.Z, 600, 660);
        Assert.True(point.Y > 1);
    }

    [Fact]
    public void APick_AllocatesNothing()
    {
        var picker = Flat();
        var ray = Camera(new CameraState(500, 500, 900, 0, 20)).RayThrough(Middle);
        picker.PointUnder(ray, MaxDistanceM);
        var before = GC.GetAllocatedBytesForCurrentThread();

        picker.PointUnder(ray, MaxDistanceM);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
