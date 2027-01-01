using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story 023c-2: what the probe times is a built diagonal of 1 km that goes up a few tiles per frame and is taken away.
public class RoadTileMeasurementTests
{
    private const int MapChunks = 128;
    private const int TilesPerFrameMax = 2;

    private static readonly RoadFieldSettings Settings = new(32_000, 500, 2_000);

    private readonly ScriptedClock _clock = new();
    private readonly RoadTileMeasurement _measurement;
    private readonly RecordingRoadTarget _target = new();

    public RoadTileMeasurementTests() =>
        _measurement = new(Settings, (MapChunks, MapChunks), TilesPerFrameMax, _clock);

    // The clock is read when the network arrives, then before and after the upload.
    [Fact]
    public void Step_TheFirstFrame_TimesTheUploadAndTheWholeArrivalWithTheInjectedClock()
    {
        _clock.Next(100, 103, 110);

        _measurement.Step(_target);

        Assert.Equal(7, _measurement.ColdFirstUploadMs);
        Assert.Equal(10, _measurement.ArrivalMs);
    }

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
    public void Step_TheFirstFrame_UploadsOneBatchAndKeepsItOutOfTheSeries()
    {
        _clock.Next(0, 1, 2);

        var finished = _measurement.Step(_target);

        Assert.False(finished);
        Assert.Equal(TilesPerFrameMax, _target.Written.Count);
        Assert.Empty(_measurement.UploadMs);
        Assert.True(_measurement.ColdFirstUploadMs > 0);
        Assert.True(_measurement.ArrivalMs >= _measurement.ColdFirstUploadMs);
    }

    [Fact]
    public void Step_TheColdLap_EndsWithoutFinishingAndAddsNothingToTheSeries()
    {
        var finished = false;
        while (!finished && _target.Removed.Count == 0)
        {
            finished = _measurement.Step(_target);
        }

        Assert.False(finished);
        Assert.Empty(_measurement.UploadMs);
    }

    [Fact]
    public void Step_UntilItFinishes_TimesEveryFrameOfTheWarmLaps()
    {
        var warmFrames = 0;
        var finished = false;
        while (!finished)
        {
            var (written, coldLapDone) = (_target.Written.Count, _target.Removed.Count > 0);
            finished = _measurement.Step(_target);
            var uploaded = _target.Written.Count - written;
            Assert.InRange(uploaded, 0, TilesPerFrameMax);
            if (coldLapDone && uploaded > 0)
            {
                warmFrames++;
            }
        }

        Assert.True(warmFrames >= RoadTileMeasurement.WarmFramesMin);
        Assert.Equal(warmFrames, _measurement.UploadMs.Count);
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

    /// <summary>Gives the instants it was told, one per reading, and then stays at the last.</summary>
    private sealed class ScriptedClock : IRealTimeSource
    {
        private readonly Queue<int> _milliseconds = new();
        private TimeSpan _now;

        public TimeSpan Now => _now = _milliseconds.TryDequeue(out var next) ? TimeSpan.FromMilliseconds(next) : _now;

        public void Next(params int[] milliseconds)
        {
            foreach (var instant in milliseconds)
            {
                _milliseconds.Enqueue(instant);
            }
        }
    }
}
