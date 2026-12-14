using System;
using TheGrass.Presentation.View;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// The limits of one camera (rule 5). The hard ones act in the same frame: it never goes under its height over the
/// ground or the water below it, and it always sees the pivot. The far pitch (F7) is a soft one. Once a limit stops
/// acting it comes back smoothly to what was asked. It also gives the height of the pivot.
/// </summary>
public sealed class CameraConstraints
{
    private const double ZenithDeg = 90;

    // Technical values of the search of the first clear pitch, not design ones.
    private const double SearchStepDeg = 1;
    private const int Halvings = 20;
    private const double RoundingM = 1e-6;

    private readonly CameraSettings _settings;
    private readonly LineOfSight _sight;

    private Return _pivot;
    private Return _pitch;
    private Return _shortfall;
    private Return _farFloor;
    private double _pivotLevelM = double.NaN;
    private double _farTargetDeg = double.NaN;
    private double _farFloorDeg;
    private bool _behindHill;

    public CameraConstraints(CameraSettings settings, TerrainHeightSampler ground, IWaterSurfaceView water, double mapSizeM)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(water);

        _settings = settings;
        _sight = new LineOfSight(ground, water);
        MapSizeM = mapSizeM;
    }

    /// <summary>The side of the map, that the pivot never leaves.</summary>
    public double MapSizeM { get; }

    /// <summary>The effective pitch of the last resolution.</summary>
    public double PitchDeg { get; private set; }

    /// <summary>How much closer than asked the camera is in the last resolution.</summary>
    public double ShortfallM { get; private set; }

    /// <summary>The view is higher or closer than asked because of a hard limit.</summary>
    public bool LimitedByGround { get; private set; }

    /// <summary>The far view holds the pitch above what was asked (F7).</summary>
    public bool LimitedByDistance { get; private set; }

    public double PivotHeightM { get; private set; }

    /// <summary>What may cover a point from above; none by default, the ground alone cannot (rule 5).</summary>
    public IViewCeiling? Ceiling { get; init; }

    /// <summary>Forgets the movements in course: the next resolution is where it has to be, without gliding.</summary>
    public void Jump()
    {
        (_pivot, _pitch, _shortfall, _farFloor) = (default, default, default, default);
        (_pivotLevelM, _farTargetDeg) = (double.NaN, double.NaN);
        _behindHill = false;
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
        var view = wanted with { DistanceM = Shorten(wanted, seconds) };
        PivotHeightM = Math.Max(PivotHeightM, LowestPivotM(view));
        FollowFarFloor(view.DistanceM, seconds);

        var soft = Math.Max(wanted.PitchDeg, _farFloorDeg);
        var candidate = _pitch.Towards(soft, seconds, _settings.SmoothingSeconds, onlyFromAbove: true);
        if (_behindHill)
        {
            candidate = StayBehindHill(view, soft, candidate);
        }

        var floor = CameraFormulas.MinPitchOnFlatDeg(
            _settings.MinPitchDeg, _settings.MinHeightAboveGroundM, view.DistanceM);
        var from = Math.Max(candidate, floor);
        var seeing = _sight.ClearPitchDeg(view, PivotHeightM, from);
        _behindHill |= seeing > from;
        PitchDeg = FirstClearPitch(view, seeing);
        if (PitchDeg > candidate)
        {
            _pitch.Restart(PitchDeg);
        }

        LimitedByDistance = _farFloorDeg > wanted.PitchDeg;
        LimitedByGround = PitchDeg > soft || ShortfallM > RoundingM;
    }

    // What covers the pivot cannot be overcome by looking more from above: the camera goes under it (rule 5).
    private double Shorten(CameraState wanted, double seconds)
    {
        var allowedM = wanted.DistanceM;
        var point = new WorldPoint((float)wanted.PivotX, (float)wanted.PivotZ);
        if (Ceiling?.UndersideHeightAt(point) is { } undersideM)
        {
            var pitchDeg = Math.Max(wanted.PitchDeg, CameraFormulas.FarPitchFloorDeg(_settings, wanted.DistanceM));
            var headroomM = undersideM - PivotHeightM;
            if (wanted.DistanceM * Math.Sin(CameraFormulas.Radians(pitchDeg)) > headroomM)
            {
                allowedM = Math.Clamp(headroomM, _settings.MinDistanceM, wanted.DistanceM);
            }
        }

        var needed = wanted.DistanceM - allowedM;
        ShortfallM = _shortfall.Towards(needed, seconds, _settings.SmoothingSeconds, onlyFromAbove: true);
        if (needed > 0 && ShortfallM == needed)
        {
            _shortfall.Restart(needed);
        }

        return Math.Max(_settings.MinDistanceM, wanted.DistanceM - ShortfallM);
    }

    // F7 is soft: its floor moves to each new target instead of jumping to it, up and down.
    private void FollowFarFloor(double distanceM, double seconds)
    {
        var target = CameraFormulas.FarPitchFloorDeg(_settings, distanceM);
        if (double.IsNaN(_farTargetDeg))
        {
            _farFloorDeg = target;
        }
        else
        {
            if (target != _farTargetDeg)
            {
                _farFloor.Restart(_farFloorDeg);
            }

            _farFloorDeg = _farFloor.Towards(target, seconds, _settings.SmoothingSeconds, onlyFromAbove: false);
        }

        _farTargetDeg = target;
    }

    // Coming down from a hill waits until the view would be clear a little below where it is going, or it would
    // waver while turning around it.
    private double StayBehindHill(CameraState view, double softDeg, double candidateDeg)
    {
        var belowDeg = Math.Max(0, softDeg - _settings.SightHysteresisDeg);
        if (_sight.ClearPitchDeg(view, PivotHeightM, belowDeg) <= belowDeg)
        {
            _behindHill = false;
            return candidateDeg;
        }

        var held = Math.Max(PitchDeg, softDeg);
        _pitch.Restart(held);
        return held;
    }

    // The pivot follows the ground smoothly, but never so far below it that the camera could not clear it looking
    // straight down.
    private void FollowPivot(CameraState wanted, double seconds)
    {
        var level = _sight.LevelAt(wanted.PivotX, wanted.PivotZ);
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
        PivotHeightM = Math.Max(followed, LowestPivotM(wanted));
    }

    private double LowestPivotM(CameraState view) =>
        _sight.LevelAt(view.PivotX, view.PivotZ) - (view.DistanceM - _settings.MinHeightAboveGroundM);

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
        var level = _sight.LevelAt(wanted.PivotX - (sinYaw * back), wanted.PivotZ + (cosYaw * back));
        var height = PivotHeightM + (wanted.DistanceM * sinPitch);

        return height - level >= _settings.MinHeightAboveGroundM - RoundingM;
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
