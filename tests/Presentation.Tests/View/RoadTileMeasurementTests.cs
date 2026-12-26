using System;
using System.Linq;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story 023c-2: what the probe times is a built diagonal of 1 km that goes up a few tiles per frame and is taken away.
public class RoadTileMeasurementTests
{
    private const int MapChunks = 128;
    private const int TilesPerFrameMax = 2;

    private static readonly RoadFieldSettings Settings = new(32_000, 500, 2_000);

    private readonly RoadTileMeasurement _measurement = new(Settings, MapChunks, MapChunks, TilesPerFrameMax);
    private readonly RecordingRoadTarget _target = new();

    [Fact]
    public void Sample_IsABuiltDiagonalOfAKilometreInTheMiddleOfTheMap()
    {
        var sample = _measurement.Sample;
        var (start, end) = (sample.Axis[0], sample.Axis[^1]);
        var length = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Z - start.Z, 2));
        var middle = MapChunks * Settings.ChunkSideMm / 2;

        Assert.Equal(RoadFieldKind.Built, sample.Kind);
        Assert.Equal(end.X - start.X, end.Z - start.Z);
        Assert.InRange(length, 999_998, 1_000_002);
        Assert.InRange((start.X + end.X) / 2, middle - 1, middle + 1);
        Assert.InRange((start.Z + end.Z) / 2, middle - 1, middle + 1);
    }

    [Fact]
    public void Step_TheFirstFrame_UploadsOneBatchAndKeepsTheArrivalApart()
    {
        var finished = _measurement.Step(_target);

        Assert.False(finished);
        Assert.Equal(TilesPerFrameMax, _target.Written.Count);
        var upload = Assert.Single(_measurement.UploadMs);
        Assert.True(_measurement.ArrivalMs >= upload);
    }

    [Fact]
    public void Step_UntilItFinishes_TimesEveryFrameThatUploaded()
    {
        var steps = 0;
        while (!_measurement.Step(_target))
        {
            steps++;
            Assert.True(_target.Written.Count <= steps * TilesPerFrameMax);
        }

        Assert.True(steps > 1);
        Assert.Equal(steps, _measurement.UploadMs.Count);
        Assert.Equal((_target.Written.Count + TilesPerFrameMax - 1) / TilesPerFrameMax, steps);
    }

    [Fact]
    public void Step_WhenItFinishes_LeavesNoTileOfTheSample()
    {
        while (!_measurement.Step(_target))
        {
        }

        Assert.NotEmpty(_target.Written);
        Assert.Equal(_target.Written.Order(), _target.Removed.Order());
    }
}
