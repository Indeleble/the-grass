using System;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Presentation.Tests.Valley;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Camera;

/// <summary>A frame of the camera at rest reserves no memory (historia 043).</summary>
public sealed class CameraRestAllocationTests
{
    private const double MapSizeM = 4000;

    [Fact]
    public void Tick_AtRest_AllocatesNothing()
    {
        var world = new CameraWorld(
            CameraFixtures.Relief(MapSizeM, (_, _) => 0),
            CameraFixtures.Layout(MapSizeM),
            new DryGround(),
            MapSizeM,
            new CameraViewport(50, 1600, 900));
        var controller = new CameraController(CameraFixtures.Initial, ValleyFixtures.Controls, world, new ManualTime());
        var frame = TimeSpan.FromMilliseconds(16);
        controller.Tick(frame);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            controller.Tick(frame);
        }

        Assert.Equal(0, (GC.GetAllocatedBytesForCurrentThread() - before) / 100);
    }
}
