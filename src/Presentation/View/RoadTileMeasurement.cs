using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace TheGrass.Presentation.View;

/// <summary>
/// The road tiles phase of the probe of the valley (story 023c-2): a built diagonal of 1 km, marked by a tracker and
/// taken to the drawn terrain by a pump of its own, one frame per call, with the time of each. It takes its tiles away
/// when it finishes, so it must not run over a game that already has roads there.
/// </summary>
public sealed class RoadTileMeasurement(RoadFieldSettings settings, int chunksX, int chunksZ, int tilesPerFrameMax)
{
    // Technical values of the measurement protocol, not of the design: the story fixes the length, and the width is
    // that of a dirt road, which only changes how many cells of a tile are near it.
    private const int SampleLengthMm = 1_000_000;
    private const int SampleWidthMm = 3_000;

    private readonly RoadFieldTracker _tracker = new(settings, chunksX, chunksZ);
    private readonly RoadFieldUploadPump _pump = new(settings, chunksX, chunksZ, tilesPerFrameMax);
    private readonly List<double> _uploadMs = [];
    private bool _arrived;

    /// <summary>The frames of warm laps the series gathers before the phase ends.</summary>
    public const int WarmFramesMin = 300;

    /// <summary>The milliseconds of the first upload, cold.</summary>
    public double ColdFirstUploadMs { get; private set; }

    /// <summary>The road the phase draws.</summary>
    public RoadFieldSection Sample { get; } = DiagonalIn(settings.ChunkSideMm, chunksX, chunksZ);

    /// <summary>The milliseconds of each frame that uploaded tiles.</summary>
    public IReadOnlyList<double> UploadMs => _uploadMs;

    /// <summary>The milliseconds of the frame the network arrived in: the marking and the first upload.</summary>
    public double ArrivalMs { get; private set; }

    /// <summary>Spends one frame of the phase.</summary>
    /// <returns>True when the queue is empty and the sample has been taken away.</returns>
    public bool Step(IRoadFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var arriving = !_arrived;
        var arrival = Stopwatch.GetTimestamp();
        if (arriving)
        {
            _pump.Mark(_tracker.Update([Sample]));
            _arrived = true;
        }

        var start = Stopwatch.GetTimestamp();
        var uploaded = _pump.UploadFrame([Sample], target);
        var end = Stopwatch.GetTimestamp();
        if (uploaded == 0)
        {
            Withdraw(target);
            return true;
        }

        _uploadMs.Add(Stopwatch.GetElapsedTime(start, end).TotalMilliseconds);
        if (arriving)
        {
            ArrivalMs = Stopwatch.GetElapsedTime(arrival, end).TotalMilliseconds;
        }

        return false;
    }

    // Not timed: it is the clean-up, not part of the measurement.
    private void Withdraw(IRoadFieldTarget target)
    {
        _pump.Mark(_tracker.Update([]));
        while (_pump.UploadFrame([], target) > 0)
        {
        }
    }

    private static RoadFieldSection DiagonalIn(int chunkSideMm, int chunksX, int chunksZ)
    {
        var half = (int)Math.Round(SampleLengthMm / Math.Sqrt(2) / 2);
        var (x, z) = (chunksX * chunkSideMm / 2, chunksZ * chunkSideMm / 2);

        return RoadFieldSection.Straight(1, SampleWidthMm, RoadFieldKind.Built, (x - half, z - half), (x + half, z + half));
    }
}
