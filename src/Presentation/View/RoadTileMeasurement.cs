using System;
using System.Collections.Generic;
using System.Diagnostics;
using TheGrass.Presentation.Time;

namespace TheGrass.Presentation.View;

/// <summary>
/// The road tiles phase of the probe of the valley (story 023c-2): a built diagonal of 1 km, marked by a tracker and
/// taken to the drawn terrain by a pump of its own, one frame per call, with the time of each. The first lap runs cold
/// (the code is not compiled yet), so it is kept apart; the diagonal then goes up and is taken away again until the
/// series has <see cref="WarmFramesMin"/> frames. No tile is left at the end, so it must not run over a game that
/// already has roads there.
/// </summary>
public sealed class RoadTileMeasurement(
    RoadFieldSettings settings, (int X, int Z) chunks, int tilesPerFrameMax, IRealTimeSource clock)
{
    private readonly IRealTimeSource _clock = clock;
    // Technical values of the measurement protocol, not of the design: the story fixes the length, and the width is
    // that of a dirt road, which only changes how many cells of a tile are near it.
    private const int SampleLengthMm = 1_000_000;
    private const int SampleWidthMm = 3_000;

    private readonly RoadFieldTracker _tracker = new(settings, chunks.X, chunks.Z);
    private readonly RoadFieldUploadPump _pump = new(settings, chunks.X, chunks.Z, tilesPerFrameMax);
    private readonly List<double> _uploadMs = [];
    private bool _inLap;
    private bool _coldLapDone;

    /// <summary>The frames of warm laps the series gathers before the phase ends.</summary>
    public const int WarmFramesMin = 300;

    /// <summary>The milliseconds of the first upload, cold.</summary>
    public double ColdFirstUploadMs { get; private set; }

    /// <summary>The road the phase draws.</summary>
    public RoadFieldSection Sample { get; } = DiagonalIn(settings.ChunkSideMm, chunks.X, chunks.Z);

    /// <summary>The milliseconds of each frame of the warm laps that uploaded tiles.</summary>
    public IReadOnlyList<double> UploadMs => _uploadMs;

    /// <summary>The milliseconds of the frame the network arrived in, cold: the marking and the first upload.</summary>
    public double ArrivalMs { get; private set; }

    /// <summary>Spends one frame of the phase.</summary>
    /// <returns>True when the series is complete and the sample has been taken away.</returns>
    public bool Step(IRoadFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        var arriving = !_inLap;
        var arrival = Stopwatch.GetTimestamp();
        if (arriving)
        {
            _pump.Mark(_tracker.Update([Sample]));
            _inLap = true;
        }

        var start = Stopwatch.GetTimestamp();
        var uploaded = _pump.UploadFrame([Sample], target);
        var end = Stopwatch.GetTimestamp();
        if (uploaded == 0)
        {
            return EndLap(target);
        }

        var uploadMs = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
        if (_coldLapDone)
        {
            _uploadMs.Add(uploadMs);
        }
        else if (arriving)
        {
            ColdFirstUploadMs = uploadMs;
            ArrivalMs = Stopwatch.GetElapsedTime(arrival, end).TotalMilliseconds;
        }

        return false;
    }

    private bool EndLap(IRoadFieldTarget target)
    {
        Withdraw(target);
        _inLap = false;
        _coldLapDone = true;
        return _uploadMs.Count >= WarmFramesMin;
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
