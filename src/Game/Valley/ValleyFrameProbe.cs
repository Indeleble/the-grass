using System;
using System.Diagnostics;
using System.Globalization;
using Godot;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Valley;

/// <summary>What the probe needs from the valley once it exists: the budget, and the pieces of the upload scenario.</summary>
public sealed record ValleyProbeSetup(
    int FrameRateMedianMinHz,
    int FrameTimeP99MaxMs,
    TerrainUploadPump Pump,
    LayerId ReliefLayer,
    ITerrainUploadTarget Target,
    UploadLayout Layout,
    UploadFocus Focus,
    Vector2 ViewSize);

/// <summary>
/// Measures the whole frame of the valley along a fixed route of the camera (story 019c) and prints it against the budget
/// of the data. It exists only when the command line asks for it (<see cref="Argument"/>); the valley drives it once per
/// frame, so it is not a node. The route zooms out to the farthest distance and back to the ground with the wheel of the
/// mouse, through the input of the engine, so the camera is moved by the same path as the player's.
/// </summary>
public sealed class ValleyFrameProbe : IDisposable
{
    /// <summary>The command-line argument that creates the probe; without it nothing here runs.</summary>
    public const string Argument = "--valley-probe";

    // Technical values of the measurement protocol, not of the design (the story fixes the 600 frames).
    private const int MeasuredFrames = 600;
    private const int IdleFramesToWarm = 60;
    private const int WarmUpFramesMax = 3000;
    private const int FramesPerWheelStep = 10;
    private const int FramesPerRoutePhase = MeasuredFrames / 2;
    private const int HeightSamples = 12;
    private const double MillisecondsPerSecond = 1000.0;

    private readonly InputEventMouseButton _zoomOut = new() { ButtonIndex = MouseButton.WheelDown, Pressed = true, Factor = 1 };
    private readonly InputEventMouseButton _zoomIn = new() { ButtonIndex = MouseButton.WheelUp, Pressed = true, Factor = 1 };
    private readonly double[] _frameMs = new double[MeasuredFrames];
    private readonly Func<float> _cameraHeight;
    private readonly float[] _heights = new float[HeightSamples];
    private ValleyProbeSetup? _setup;
    private double[] _uploadFrameMs = [];
    private int _uploadFrameCount;
    private int _idleFrames;
    private int _warmUpFrames;
    private int _frame;
    private long _allocatedAtStart;
    private long _lastFrameStart;
    private Phase _phase = Phase.Warming;

    public ValleyFrameProbe(Func<float> cameraHeight) => _cameraHeight = cameraHeight;

    private enum Phase
    {
        Warming,
        Route,
        Uploads,
        Done,
    }

    public void Dispose()
    {
        _zoomOut.Dispose();
        _zoomIn.Dispose();
    }

    /// <summary>True when the command line asks for the probe.</summary>
    public static bool IsRequested() =>
        Array.IndexOf(OS.GetCmdlineArgs(), Argument) >= 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), Argument) >= 0;

    /// <summary>The valley exists: the measurement can start.</summary>
    public void Attach(ValleyProbeSetup setup)
    {
        _setup = setup;
        // The frame, not the screen, is what is measured: no synchronisation and no cap.
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        _zoomOut.Position = setup.ViewSize / 2;
        _zoomIn.Position = setup.ViewSize / 2;
    }

    /// <summary>Call once per frame, after the terrain of the valley is built.</summary>
    /// <returns>True when the probe has printed its report and the game can quit.</returns>
    public bool Frame(int uploaded)
    {
        if (_setup is null)
        {
            return false;
        }

        switch (_phase)
        {
            case Phase.Warming:
                Warm(uploaded);
                break;
            case Phase.Route:
                Route();
                break;
            case Phase.Uploads:
                MeasureUploads();
                break;
        }

        return _phase == Phase.Done;
    }

    private void Warm(int uploaded)
    {
        _warmUpFrames++;
        _idleFrames = uploaded == 0 ? _idleFrames + 1 : 0;
        if (_idleFrames < IdleFramesToWarm && _warmUpFrames < WarmUpFramesMax)
        {
            return;
        }

        GD.Print($"probe: warm after {_warmUpFrames} frames (idle {_idleFrames})");
        _allocatedAtStart = GC.GetAllocatedBytesForCurrentThread();
        _lastFrameStart = Stopwatch.GetTimestamp();
        _phase = Phase.Route;
    }

    private void Route()
    {
        // The clock, not the delta of the engine: that one is smoothed to multiples of the refresh rate.
        var now = Stopwatch.GetTimestamp();
        _frameMs[_frame] = Stopwatch.GetElapsedTime(_lastFrameStart, now).TotalMilliseconds;
        _lastFrameStart = now;
        if (_frame % (MeasuredFrames / HeightSamples) == 0)
        {
            _heights[_frame / (MeasuredFrames / HeightSamples)] = _cameraHeight();
        }

        if (_frame % FramesPerWheelStep == 0)
        {
            Godot.Input.ParseInputEvent(_frame < FramesPerRoutePhase ? _zoomOut : _zoomIn);
        }

        if (++_frame < MeasuredFrames)
        {
            return;
        }

        PrintRoute(GC.GetAllocatedBytesForCurrentThread() - _allocatedAtStart);
        StartUploads();
    }

    // A big work site dirties every chunk of one region: the frames it takes to drain them are the ones measured.
    private void StartUploads()
    {
        var setup = _setup!;
        var side = setup.Layout.RegionSideChunks;
        for (var z = 0; z < side; z++)
        {
            for (var x = 0; x < side; x++)
            {
                setup.Pump.OnChunkApplied(setup.ReliefLayer, (z * setup.Layout.ChunksX) + x);
            }
        }

        _uploadFrameMs = new double[(side * side) + 1];
        _phase = Phase.Uploads;
    }

    private void MeasureUploads()
    {
        var setup = _setup!;
        var focus = setup.Focus;
        var start = Stopwatch.GetTimestamp();
        var uploaded = setup.Pump.UploadFrame(in focus, setup.Target);
        var elapsed = Stopwatch.GetElapsedTime(start);
        if (uploaded > 0)
        {
            _uploadFrameMs[_uploadFrameCount++] = elapsed.TotalMilliseconds;
            return;
        }

        PrintUploads();
        _phase = Phase.Done;
    }

    private void PrintRoute(long allocatedBytes)
    {
        var setup = _setup!;
        var p50 = Percentile(_frameMs, 0.50);
        var p99 = Percentile(_frameMs, 0.99);
        var fps = MillisecondsPerSecond / p50;
        var first = Percentile(_frameMs.AsSpan(0, FramesPerRoutePhase), 0.99);
        var second = Percentile(_frameMs.AsSpan(FramesPerRoutePhase), 0.99);
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: view {setup.ViewSize.X}x{setup.ViewSize.Y}, vsync {DisplayServer.WindowGetVsyncMode()}, frames {MeasuredFrames}"));
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: frame p50 {p50:F3} ms, p99 {p99:F3} ms (zoom out {first:F3}, zoom in {second:F3}), median rate {fps:F1} Hz"));
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: rate {Verdict(fps >= setup.FrameRateMedianMinHz)} (>= {setup.FrameRateMedianMinHz} Hz), p99 {Verdict(p99 <= setup.FrameTimeP99MaxMs)} (<= {setup.FrameTimeP99MaxMs} ms)"));
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: allocated {allocatedBytes / (double)MeasuredFrames:F1} B per frame on the main thread"));
        GD.Print("probe: camera height (m) along the route: " + string.Join(' ', Array.ConvertAll(_heights, h => h.ToString("F0", CultureInfo.InvariantCulture))));
    }

    private void PrintUploads()
    {
        var times = _uploadFrameMs.AsSpan(0, _uploadFrameCount);
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: UploadFrame over {_uploadFrameCount} frames of a region dirty at once: first {times[0]:F3} ms, p50 {Percentile(times, 0.50):F3} ms, p99 {Percentile(times, 0.99):F3} ms, max {Percentile(times, 1.0):F3} ms"));
    }

    private static string Verdict(bool met) => met ? "met" : "NOT met";

    // Nearest rank over a copy: the measured series keeps its order.
    private static double Percentile(ReadOnlySpan<double> series, double fraction)
    {
        Span<double> sorted = series.Length <= 1024 ? stackalloc double[series.Length] : new double[series.Length];
        series.CopyTo(sorted);
        sorted.Sort();
        var rank = (int)Math.Ceiling(fraction * sorted.Length);
        return sorted[Math.Clamp(rank - 1, 0, sorted.Length - 1)];
    }
}
