using System;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// The hard limits of one camera (rule 5): it never goes under its height over the ground or the water below it, and
/// it comes back smoothly to what was asked once a limit stops acting. It also gives the height of the pivot.
/// </summary>
public sealed class CameraConstraints
{
    private const double ZenithDeg = 90;

    // Technical values of the search of the first clear pitch, not design ones.
    private const double SearchStepDeg = 1;
    private const int Halvings = 20;
    private const double RoundingM = 1e-6;

    private readonly CameraSettings _settings;
    private readonly TerrainHeightSampler _ground;
    private readonly IWaterSurfaceView _water;

    private Return _pivot;
    private Return _pitch;
    private double _pivotLevelM = double.NaN;

    public CameraConstraints(CameraSettings settings, TerrainHeightSampler ground, IWaterSurfaceView water, double mapSizeM)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(water);

        _settings = settings;
        _ground = ground;
        _water = water;
        MapSizeM = mapSizeM;
    }

    /// <summary>The side of the map, that the pivot never leaves.</summary>
    public double MapSizeM { get; }

    /// <summary>The effective pitch of the last resolution.</summary>
    public double PitchDeg { get; private set; }

    public double PivotHeightM { get; private set; }

    /// <summary>What may cover a point from above; none by default, the ground alone cannot (rule 5).</summary>
    public IViewCeiling? Ceiling { get; init; }

    /// <summary>Forgets the movements in course: the next resolution is where it has to be, without gliding.</summary>
    public void Jump()
    {
        (_pivot, _pitch) = (default, default);
        _pivotLevelM = double.NaN;
    }

    /// <summary>
    /// While the ground is held under the cursor the pivot keeps its height, or the grabbed point would slide away; it
    /// goes back to the ground smoothly afterwards.
    /// </summary>
    public bool HoldPivotHeight { get; set; }

    /// <summary>The next resolution puts the pivot on its ground at once: the view was built over that point.</summary>
    public void SnapPivot()
    {
        _pivot = default;
        _pivotLevelM = double.NaN;
    }

    /// <param name="wanted">The desired camera, with the distance already within its limits.</param>
    /// <param name="elapsed">The real time since the last resolution.</param>
    public void Resolve(CameraState wanted, TimeSpan elapsed)
    {
        var seconds = elapsed.TotalSeconds;
        FollowPivot(wanted, seconds);

        var candidate = _pitch.Towards(wanted.PitchDeg, seconds, _settings.SmoothingSeconds, onlyFromAbove: true);
        var floor = CameraFormulas.MinPitchOnFlatDeg(
            _settings.MinPitchDeg, _settings.MinHeightAboveGroundM, wanted.DistanceM);
        PitchDeg = FirstClearPitch(wanted, Math.Max(candidate, floor));
        if (PitchDeg > candidate)
        {
            _pitch.Restart(PitchDeg);
        }
    }

    // The pivot follows the ground smoothly, but never so far below it that the camera could not clear it looking
    // straight down.
    private void FollowPivot(CameraState wanted, double seconds)
    {
        var level = LevelAt(wanted.PivotX, wanted.PivotZ);
        if (double.IsNaN(_pivotLevelM))
        {
            PivotHeightM = level;
        }
        else if (HoldPivotHeight || level != _pivotLevelM)
        {
            _pivot.Restart(PivotHeightM);
        }

        _pivotLevelM = level;
        var followed = HoldPivotHeight
            ? PivotHeightM
            : _pivot.Towards(level, seconds, _settings.SmoothingSeconds, onlyFromAbove: false);
        PivotHeightM = Math.Max(followed, level - (wanted.DistanceM - _settings.MinHeightAboveGroundM));
    }

    // Relief is not monotonic along the arc, so it walks up to the first clear pitch and then narrows it down.
    private double FirstClearPitch(CameraState wanted, double fromDeg)
    {
        if (IsClear(wanted, fromDeg))
        {
            return fromDeg;
        }

        var (blocked, clear) = (fromDeg, Math.Min(fromDeg + SearchStepDeg, ZenithDeg));
        while (clear < ZenithDeg && !IsClear(wanted, clear))
        {
            (blocked, clear) = (clear, Math.Min(clear + SearchStepDeg, ZenithDeg));
        }

        for (var halving = 0; halving < Halvings; halving++)
        {
            var middle = (blocked + clear) / 2;
            (blocked, clear) = IsClear(wanted, middle) ? (blocked, middle) : (middle, clear);
        }

        return clear;
    }

    private bool IsClear(CameraState wanted, double pitchDeg)
    {
        var (sinPitch, cosPitch) = Math.SinCos(CameraFormulas.Radians(pitchDeg));
        var (sinYaw, cosYaw) = Math.SinCos(CameraFormulas.Radians(wanted.YawDeg));
        var back = wanted.DistanceM * cosPitch;
        var level = LevelAt(wanted.PivotX - (sinYaw * back), wanted.PivotZ + (cosYaw * back));
        var height = PivotHeightM + (wanted.DistanceM * sinPitch);

        return height - level >= _settings.MinHeightAboveGroundM - RoundingM;
    }

    private double LevelAt(double x, double z)
    {
        var point = new WorldPoint((float)x, (float)z);
        double ground = _ground.HeightAt(point);

        return _water.SurfaceHeightAt(point) is { } surface ? Math.Max(ground, surface) : ground;
    }

    /// <summary>
    /// A smooth way back to a target: the gap closes without overshooting and ends exactly after the smoothing time,
    /// with the same values at any frame rate.
    /// </summary>
    private struct Return
    {
        private double? _from;
        private double _elapsedS;

        public void Restart(double from) => (_from, _elapsedS) = (from, 0);

        public double Towards(double target, double seconds, double durationS, bool onlyFromAbove)
        {
            if (_from is not { } from || (onlyFromAbove && from <= target))
            {
                _from = null;
                return target;
            }

            _elapsedS += seconds;
            var left = 1 - (_elapsedS / durationS);
            if (left <= 0)
            {
                _from = null;
                return target;
            }

            return target + ((from - target) * left * left);
        }
    }
}
