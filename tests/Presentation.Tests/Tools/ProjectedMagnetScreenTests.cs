using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 045: the screen of the magnet over the projection of the camera, in metres.</summary>
public class ProjectedMagnetScreenTests
{
    private const float TerrainM = 7f;

    private readonly Projection _projection = new();
    private readonly ProjectedMagnetScreen _screen;

    public ProjectedMagnetScreenTests()
    {
        _screen = new ProjectedMagnetScreen(_projection, (_, _) => TerrainM);
        _screen.Aim(new ScreenPoint(100, 100), new Vector3(10, TerrainM, 10));
    }

    // A point of the network is measured at its own height (rule 11: each candidate at its height).
    [Fact]
    public void PixelsFromCursor_WithAHeight_ProjectsThePointAtThatHeight()
    {
        var pixels = _screen.PixelsFromCursor(new Mm2(13_000, 14_000), heightTenthMm: 25_000);

        Assert.Equal(new Vector3(13, 2.5f, 14), _projection.LastProjected);
        Assert.Equal(50, pixels!.Value, precision: 6);
    }

    // Without a height, the terrain under it.
    [Fact]
    public void PixelsFromCursor_WithoutAHeight_ProjectsThePointOnTheTerrain()
    {
        _screen.PixelsFromCursor(new Mm2(13_000, 14_000), heightTenthMm: null);

        Assert.Equal(new Vector3(13, TerrainM, 14), _projection.LastProjected);
    }

    // Behind the camera there is no distance on screen.
    [Fact]
    public void PixelsFromCursor_BehindTheCamera_IsNull()
    {
        _projection.Behind = true;

        Assert.Null(_screen.PixelsFromCursor(new Mm2(13_000, 14_000), heightTenthMm: null));
    }

    // F3 at the cursor is at the ground it aims at; at a point, at that point on the terrain.
    [Fact]
    public void MetresPerPixel_AtTheCursorAndAtAPoint_AreMeasuredWhereTheyAre()
    {
        Assert.Equal(10 + TerrainM + 10, _screen.MetresPerPixelAtCursor, precision: 6);
        Assert.Equal(1 + TerrainM + 2, _screen.MetresPerPixelAt(new Mm2(1_000, 2_000)), precision: 6);
    }

    // Seen from straight above, ten pixels a metre; the scale says where it was asked, as the sum of the coordinates.
    private sealed class Projection : IMagnetProjection
    {
        public bool Behind { get; set; }

        public Vector3 LastProjected { get; private set; }

        public Vector2? ToScreen(Vector3 world)
        {
            LastProjected = world;
            return Behind ? null : new Vector2(world.X * 10, world.Z * 10);
        }

        public double MetresPerPixelAt(Vector3 world) => world.X + world.Y + world.Z;
    }
}
