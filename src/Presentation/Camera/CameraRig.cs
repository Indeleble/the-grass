using System;

namespace TheGrass.Presentation.Camera;

/// <summary>Moves the camera with the keyboard and the zoom steps, in real time (rules 2 to 5 and 9).</summary>
public sealed class CameraRig
{
    private const double ZenithDeg = 90;
    private const double FullTurnDeg = 360;

    private readonly CameraSettings _settings;
    private readonly double _mapSizeM;
    private CameraState _desired;
    private double _viewAspect;
    private bool _minimised;

    public CameraRig(CameraSettings settings, double mapSizeM, double viewAspect, CameraState initial)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _mapSizeM = mapSizeM;
        ViewAspect = viewAspect;
        _desired = initial;
    }

    /// <summary>
    /// Width over height of the world view. A minimised window has none (zero height): the camera freezes on the
    /// last one until it comes back.
    /// </summary>
    public double ViewAspect
    {
        get => _viewAspect;
        set
        {
            _minimised = !(double.IsFinite(value) && value > 0);
            if (!_minimised)
            {
                _viewAspect = value;
            }
        }
    }

    /// <summary>What the player last asked for.</summary>
    public CameraState Desired => _desired;

    /// <summary>What is seen: the desired values within the limits.</summary>
    public CameraState Effective => _desired with { DistanceM = Math.Min(_desired.DistanceM, MaxDistanceM()) };

    public void Update(CameraMoves moves, double zoomSteps, TimeSpan elapsed)
    {
        if (_minimised)
        {
            return;
        }

        var seconds = elapsed.TotalSeconds;
        Zoom(zoomSteps);
        Tilt(moves, seconds);

        // Panning and turning happen at once, so the turn is applied after the pan has used where it started.
        var turnDeg = Axis(moves, CameraMoves.RotateRight, CameraMoves.RotateLeft)
            * _settings.RotationSpeedDegPerS * seconds;
        Pan(moves, turnDeg, seconds);
        _desired = _desired with { YawDeg = Wrap(_desired.YawDeg + turnDeg) };
    }

    private void Zoom(double steps)
    {
        if (steps == 0)
        {
            return;
        }

        var zoomed = CameraFormulas.ZoomedDistanceM(Effective.DistanceM, _settings.ZoomFactor, steps);
        _desired = _desired with { DistanceM = Math.Clamp(zoomed, _settings.MinDistanceM, MaxDistanceM()) };
    }

    private void Tilt(CameraMoves moves, double seconds)
    {
        var tiltDeg = Axis(moves, CameraMoves.TiltUp, CameraMoves.TiltDown) * _settings.PitchSpeedDegPerS * seconds;
        _desired = _desired with { PitchDeg = Math.Clamp(_desired.PitchDeg + tiltDeg, _settings.MinPitchDeg, ZenithDeg) };
    }

    private void Pan(CameraMoves moves, double turnDeg, double seconds)
    {
        var ahead = Axis(moves, CameraMoves.Forward, CameraMoves.Back);
        var aside = Axis(moves, CameraMoves.Right, CameraMoves.Left);
        if (ahead == 0 && aside == 0)
        {
            return;
        }

        // While turning at a constant rate the path is an arc: its chord points at the middle yaw and is shorter
        // than the arc by sin(x)/x, which gives the same result at any frame rate.
        var halfTurn = CameraFormulas.Radians(turnDeg) / 2;
        var chord = halfTurn == 0 ? 1 : Math.Sin(halfTurn) / halfTurn;
        var length = _settings.PanSpeedFactor * Effective.DistanceM * seconds * chord / Math.Sqrt((ahead * ahead) + (aside * aside));
        var yaw = CameraFormulas.Radians(_desired.YawDeg) + halfTurn;
        var (sin, cos) = Math.SinCos(yaw);

        _desired = _desired with
        {
            PivotX = Math.Clamp(_desired.PivotX + (((ahead * sin) + (aside * cos)) * length), 0, _mapSizeM),
            PivotZ = Math.Clamp(_desired.PivotZ + (((aside * sin) - (ahead * cos)) * length), 0, _mapSizeM),
        };
    }

    private double MaxDistanceM() => CameraFormulas.MaxDistanceM(
        _mapSizeM,
        _settings.FullViewMargin,
        CameraFormulas.MinFieldOfViewDeg(_settings.FieldOfViewDeg, ViewAspect),
        _settings.MaxDistanceCapM);

    // Two opposite keys cancel each other out.
    private static int Axis(CameraMoves moves, CameraMoves positive, CameraMoves negative) =>
        (moves.HasFlag(positive) ? 1 : 0) - (moves.HasFlag(negative) ? 1 : 0);

    private static double Wrap(double degrees) => ((degrees % FullTurnDeg) + FullTurnDeg) % FullTurnDeg;
}
