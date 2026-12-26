using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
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
    Vector2 ViewSize,
    RoadTileMeasurement Roads,
    IRoadFieldTarget RoadTarget);

/// <summary>
/// Measures the whole frame of the valley along a fixed route of the camera (story 019c) and prints it against the budget
/// of the data. It exists only when the command line asks for it (<see cref="Argument"/>); the valley drives it once per
/// frame, so it is not a node. It measures the bytes allocated per frame in three phases (story 035), so the origin of a
/// reserve can be told: at rest, with the camera moved by held keys (no events), and along the route, which zooms out to the
/// farthest distance and back to the ground with the wheel of the mouse, through the input of the engine, so the camera is
/// moved by the same path as the player's.
/// </summary>
public sealed class ValleyFrameProbe : IDisposable
{
    /// <summary>The command-line argument that creates the probe; without it nothing here runs.</summary>
    public const string Argument = "--valley-probe";

    /// <summary>With the probe: the pump of the upload measurement carries no colours, so only the relief is measured (story 037-1).</summary>
    public const string ReliefOnlyArgument = "--valley-probe-relief-only";

    // Technical values of the measurement protocol, not of the design (the story fixes the 600 frames).
    private const int MeasuredFrames = 600;
    private const int IdleFramesToWarm = 60;
    private const int WarmUpFramesMax = 3000;
    private const int FramesPerWheelStep = 10;
    private const int FramesPerRoutePhase = MeasuredFrames / 2;
    private const int HeightSamples = 12;
    private const double MillisecondsPerSecond = 1000.0;
    // What a frame at rest may reserve (CA-H043-2): more than this and the probe warns.
    private const long RestMedianMaxBytes = 48;
    private const int AllocationPhases = 3;
    private const string ForwardKey = "KeyW";
    private const string BackKey = "KeyS";

    private readonly InputEventMouseButton _zoomOut = new() { ButtonIndex = MouseButton.WheelDown, Pressed = true, Factor = 1 };
    private readonly InputEventMouseButton _zoomIn = new() { ButtonIndex = MouseButton.WheelUp, Pressed = true, Factor = 1 };
    private readonly double[] _frameMs = new double[MeasuredFrames];
    private readonly long[][] _allocated = Enumerable.Range(0, AllocationPhases).Select(_ => new long[MeasuredFrames]).ToArray();
    private readonly Func<float> _cameraHeight;
    private readonly Action<string, bool> _cameraKey;
    private readonly float[] _heights = new float[HeightSamples];
    private ValleyProbeSetup? _setup;
    private double[] _uploadFrameMs = [];
    private double[] _chunkFrameMs = [];
    private double[] _mipmapFrameMs = [];
    private int _uploadFrameCount;
    private int _chunkFrameCount;
    private int _mipmapFrameCount;
    private int _idleFrames;
    private int _warmUpFrames;
    private int _frame;
    private long _lastAllocated;
    private long _lastFrameStart;
    private Phase _phase = Phase.Warming;

    /// <param name="cameraHeight">The height of the camera over the sea, for the route.</param>
    /// <param name="cameraKey">Presses (true) or releases (false) a physical key of the camera, as the player's keyboard would.</param>
    public ValleyFrameProbe(Func<float> cameraHeight, Action<string, bool> cameraKey)
    {
        _cameraHeight = cameraHeight;
        _cameraKey = cameraKey;
    }

    // The slots of the allocation series: one per measured phase.
    private enum AllocationPhase
    {
        Idle,
        Moving,
        Route,
    }

    private enum Phase
    {
        Warming,
        Idle,
        Moving,
        Route,
        Uploads,
        RoadTiles,
        Done,
    }

    /// <summary>
    /// True while the probe measures what goes to the terrain: the valley holds back the chunks of its terrain then, or
    /// its own pump would rebuild the colour mipmaps and the probe would not see the cadence of its frames. The road
    /// tiles are not held back: the measurement needs a game without roads, as the one it starts, paused.
    /// </summary>
    public bool OwnsTheTerrainUploads => _phase is Phase.Uploads or Phase.RoadTiles;

    public void Dispose()
    {
        _zoomOut.Dispose();
        _zoomIn.Dispose();
    }

    /// <summary>True when the command line asks for the probe.</summary>
    public static bool IsRequested() => IsOnCommandLine(Argument);

    /// <summary>True when the command line asks for the upload measurement without the colours.</summary>
    public static bool IsReliefOnly() => IsOnCommandLine(ReliefOnlyArgument);

    private static bool IsOnCommandLine(string argument) =>
        Array.IndexOf(OS.GetCmdlineArgs(), argument) >= 0 || Array.IndexOf(OS.GetCmdlineUserArgs(), argument) >= 0;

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

        // Frame to frame, the whole of it: what the engine and the rest of the game reserve is in the difference.
        var allocatedNow = GC.GetAllocatedBytesForCurrentThread();
        var allocatedInFrame = allocatedNow - _lastAllocated;
        _lastAllocated = allocatedNow;

        switch (_phase)
        {
            case Phase.Warming:
                Warm(uploaded);
                break;
            case Phase.Idle:
                Idle(allocatedInFrame);
                break;
            case Phase.Moving:
                Moving(allocatedInFrame);
                break;
            case Phase.Route:
                Route(allocatedInFrame);
                break;
            case Phase.Uploads:
                MeasureUploads();
                break;
            case Phase.RoadTiles:
                MeasureRoadTiles();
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
        _phase = Phase.Idle;
    }

    // (a) Rest: no camera in motion and no events.
    private void Idle(long allocatedInFrame)
    {
        _allocated[(int)AllocationPhase.Idle][_frame] = allocatedInFrame;
        if (++_frame < MeasuredFrames)
        {
            return;
        }

        PrintAllocations("rest", AllocationPhase.Idle);
        _frame = 0;
        _cameraKey(ForwardKey, true);
        _phase = Phase.Moving;
    }

    // (b) The camera moves by held keys, straight into the controller: no input events of the engine.
    private void Moving(long allocatedInFrame)
    {
        _allocated[(int)AllocationPhase.Moving][_frame] = allocatedInFrame;
        if (++_frame == FramesPerRoutePhase)
        {
            _cameraKey(ForwardKey, false);
            _cameraKey(BackKey, true);
        }

        if (_frame < MeasuredFrames)
        {
            return;
        }

        _cameraKey(BackKey, false);
        PrintAllocations("camera by keys, no events", AllocationPhase.Moving);
        _frame = 0;
        _lastFrameStart = Stopwatch.GetTimestamp();
        _phase = Phase.Route;
    }

    // (c) The route with the events of the wheel, through the input of the engine.
    private void Route(long allocatedInFrame)
    {
        _allocated[(int)AllocationPhase.Route][_frame] = allocatedInFrame;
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
            // What sending the event reserves is the probe's: the game never calls this, and the first call costs some 15 KB.
            var before = GC.GetAllocatedBytesForCurrentThread();
            Godot.Input.ParseInputEvent(_frame < FramesPerRoutePhase ? _zoomOut : _zoomIn);
            _lastAllocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        if (++_frame < MeasuredFrames)
        {
            return;
        }

        PrintRoute();
        PrintAllocations("route with wheel events", AllocationPhase.Route);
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

        // At most one chunk frame per chunk and, between chunk frames, a mipmap frame: twice the chunks bounds both.
        _uploadFrameMs = new double[2 * side * side];
        _chunkFrameMs = new double[2 * side * side];
        _mipmapFrameMs = new double[2 * side * side];
        _phase = Phase.Uploads;
    }

    private void MeasureUploads()
    {
        var setup = _setup!;
        if (!setup.Pump.HasPendingWork)
        {
            PrintUploads();
            _phase = Phase.RoadTiles;
            return;
        }

        var focus = setup.Focus;
        var start = Stopwatch.GetTimestamp();
        var uploaded = setup.Pump.UploadFrame(in focus, setup.Target);
        var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _uploadFrameMs[_uploadFrameCount++] = elapsedMs;
        // The valley does not upload meanwhile, so the mipmap frames are those the pump itself asks for (CA-H037-2-6).
        if (uploaded > 0)
        {
            _chunkFrameMs[_chunkFrameCount++] = elapsedMs;
        }
        else
        {
            _mipmapFrameMs[_mipmapFrameCount++] = elapsedMs;
        }
    }

    private void MeasureRoadTiles()
    {
        var setup = _setup!;
        if (!setup.Roads.Step(setup.RoadTarget))
        {
            return;
        }

        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: road tiles cold lap: network arrival (marking and first upload) {setup.Roads.ArrivalMs:F3} ms, first upload {setup.Roads.ColdFirstUploadMs:F3} ms"));
        PrintUploadSeries("road tiles UploadFrame, 1 km diagonal, warm laps", setup.Roads.UploadMs.ToArray());
        _phase = Phase.Done;
    }

    private void PrintRoute()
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
        GD.Print("probe: camera height (m) along the route: " + string.Join(' ', Array.ConvertAll(_heights, h => h.ToString("F0", CultureInfo.InvariantCulture))));
    }

    private void PrintAllocations(string label, AllocationPhase phase)
    {
        var bytes = _allocated[(int)phase];
        var sorted = bytes.OrderBy(b => b).ToArray();
        var median = sorted[sorted.Length / 2];
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: allocated per frame ({label}), main thread: median {median} B, max {sorted[^1]} B, mean {bytes.Average():F1} B"));
        if (phase == AllocationPhase.Idle && median > RestMedianMaxBytes)
        {
            GD.PushWarning(string.Create(
                CultureInfo.InvariantCulture,
                $"probe: a frame at rest reserves {median} B, over the {RestMedianMaxBytes} B allowed"));
        }

        // What the report itself reserves is not part of the first frame of the next phase.
        _lastAllocated = GC.GetAllocatedBytesForCurrentThread();
    }

    private void PrintUploads()
    {
        PrintUploadSeries("UploadFrame, all frames", _uploadFrameMs.AsSpan(0, _uploadFrameCount));
        PrintUploadSeries("UploadFrame, chunk frames", _chunkFrameMs.AsSpan(0, _chunkFrameCount));
        PrintUploadSeries("UploadFrame, mipmap frames", _mipmapFrameMs.AsSpan(0, _mipmapFrameCount));
        var stale = (_setup!.Target as ITerrainColourTarget)?.HasStaleColourMipmaps;
        GD.Print($"probe: colour mipmaps stale at the end: {stale?.ToString() ?? "no colour"}");
    }

    private static void PrintUploadSeries(string label, ReadOnlySpan<double> times)
    {
        if (times.IsEmpty)
        {
            GD.Print($"probe: {label}: no frames");
            return;
        }

        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"probe: {label} over {times.Length} frames: first {times[0]:F3} ms, p50 {Percentile(times, 0.50):F3} ms, p99 {Percentile(times, 0.99):F3} ms, max {Percentile(times, 1.0):F3} ms"));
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
