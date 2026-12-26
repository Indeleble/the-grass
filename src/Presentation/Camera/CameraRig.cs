using System;

namespace TheGrass.Presentation.Camera;

/// <summary>Moves the camera with the keyboard, the zoom steps and by itself, in real time (rules 2 to 7 and 9).</summary>
public sealed class CameraRig
{
    private const double ZenithDeg = 90;
    private const double FullTurnDeg = 360;

    private readonly CameraSettings _settings;
    private readonly CameraConstraints _limits;
    private CameraState _desired;
    private double _viewAspect;
    private bool _minimised;
    private CameraFlight? _flight;
    private NorthTurn? _northTurn;

    public CameraRig(CameraSettings settings, CameraConstraints limits, double viewAspect, CameraState initial)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(limits);

        _settings = settings;
        _limits = limits;
        ViewAspect = viewAspect;
        _desired = WithinRanges(initial);
        Constrain(TimeSpan.Zero);
    }

    /// <summary>The camera of a new game: over the start point, with the initial values (rule 6).</summary>
    public static CameraState NewGame(CameraSettings settings, double startX, double startZ)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new CameraState(
            startX, startZ, settings.InitialDistanceM, settings.InitialYawDeg, settings.InitialPitchDeg);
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
    public CameraState Effective => _desired with
    {
        DistanceM = Math.Max(_settings.MinDistanceM, ReachableDistanceM() - _limits.ShortfallM),
        PitchDeg = _limits.PitchDeg,
    };

    /// <summary>The height of the pivot, in metres: that of the ground or of the water over it.</summary>
    public double PivotHeightM => _limits.PivotHeightM;

    /// <summary>The view is higher or closer than asked because of the ground, the water or what covers the pivot.</summary>
    public bool LimitedByGround => _limits.LimitedByGround;

    /// <summary>The far view holds the pitch above what was asked (F7).</summary>
    public bool LimitedByDistance => _limits.LimitedByDistance;

    /// <summary>The camera is flying to a point; the turn to north is not a flight.</summary>
    public bool Flying => _flight is not null;

    /// <summary>
    /// Takes the view to a point of the map (rule 7), from where the camera is. With reduced motion it is there at once.
    /// </summary>
    public void FlyTo(double x, double z, bool reduceMotion)
    {
        var (toX, toZ) = (Math.Clamp(x, 0, _limits.MapSizeM), Math.Clamp(z, 0, _limits.MapSizeM));
        if (reduceMotion)
        {
            _flight = null;
            _desired = _desired with { PivotX = toX, PivotZ = toZ };
            _limits.Jump();
            Constrain(TimeSpan.Zero);
            return;
        }

        _flight = new CameraFlight(_settings, _desired, toX, toZ);
    }

    /// <summary>The player takes the camera: it stays where it is.</summary>
    public void StopFlight()
    {
        _flight = null;
        _northTurn = null;
    }

    public void TurnNorth() => _northTurn = new NorthTurn(_settings, _desired.YawDeg);

    /// <summary>See <see cref="CameraConstraints.HoldPivotHeight"/>.</summary>
    internal bool HoldPivotHeight
    {
        set => _limits.HoldPivotHeight = value;
    }

    /// <summary>A drag of the ground: only the pivot changes.</summary>
    internal void MovePivot(double x, double z)
    {
        _desired = _desired with
        {
            PivotX = Math.Clamp(x, 0, _limits.MapSizeM),
            PivotZ = Math.Clamp(z, 0, _limits.MapSizeM),
        };
        Constrain(TimeSpan.Zero);
    }

    /// <summary>The camera a gesture asks for, clipped to its ranges.</summary>
    internal void MoveTo(CameraState desired)
    {
        _desired = WithinRanges(desired);
        Constrain(TimeSpan.Zero);
    }

    /// <summary>A camera built over a new point of the ground: the pivot is on it at once.</summary>
    internal void Reframe(CameraState desired)
    {
        _limits.SnapPivot();
        MoveTo(desired);
    }

    public void Update(CameraMoves moves, double zoomSteps, TimeSpan elapsed)
    {
        if (_minimised)
        {
            return;
        }

        var seconds = elapsed.TotalSeconds;
        if (moves != CameraMoves.None || zoomSteps != 0)
        {
            StopFlight();
        }

        AdvanceByItself(seconds);
        Zoom(zoomSteps);
        Tilt(moves, seconds);

        // Panning and turning happen at once, so the turn is applied after the pan has used where it started.
        var turnDeg = Axis(moves, CameraMoves.RotateRight, CameraMoves.RotateLeft)
            * _settings.RotationSpeedDegPerS * seconds;
        Pan(moves, turnDeg, seconds);
        _desired = _desired with { YawDeg = Wrap(_desired.YawDeg + turnDeg) };
        Constrain(elapsed);
    }

    private void AdvanceByItself(double seconds)
    {
        if (_flight is not null)
        {
            _desired = _flight.Advance(_desired, seconds);
            _flight = _flight.Done ? null : _flight;
        }

        if (_northTurn is not null)
        {
            _desired = _northTurn.Advance(_desired, seconds);
            _northTurn = _northTurn.Done ? null : _northTurn;
        }
    }

    // A saved camera may be out of range: it is clipped, and the limits are worked out afterwards (rule 6).
    private CameraState WithinRanges(CameraState state) => new(
        Math.Clamp(state.PivotX, 0, _limits.MapSizeM),
        Math.Clamp(state.PivotZ, 0, _limits.MapSizeM),
        Math.Clamp(state.DistanceM, _settings.MinDistanceM, MaxDistanceM()),
        Wrap(state.YawDeg),
        Math.Clamp(state.PitchDeg, _settings.MinPitchDeg, ZenithDeg));

    // The controls change the desired values first; the effective ones come from them (rule 5).
    private void Constrain(TimeSpan elapsed) =>
        _limits.Resolve(_desired with { DistanceM = ReachableDistanceM() }, elapsed);

    // The window limits the distance before anything in the world does (rule 4, F4).
    private double ReachableDistanceM() => Math.Min(_desired.DistanceM, MaxDistanceM());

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
        if (tiltDeg == 0)
        {
            return;
        }

        // Away from the limit it starts from what is seen, so there is no dead zone; towards it, from what was asked.
        var fromDeg = tiltDeg > 0 ? Math.Max(_desired.PitchDeg, _limits.PitchDeg) : _desired.PitchDeg;
        _desired = _desired with { PitchDeg = Math.Clamp(fromDeg + tiltDeg, _settings.MinPitchDeg, ZenithDeg) };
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
            PivotX = Math.Clamp(_desired.PivotX + (((ahead * sin) + (aside * cos)) * length), 0, _limits.MapSizeM),
            PivotZ = Math.Clamp(_desired.PivotZ + (((aside * sin) - (ahead * cos)) * length), 0, _limits.MapSizeM),
        };
    }

    internal double MaxDistanceM() => CameraFormulas.MaxDistanceM(
        _limits.MapSizeM,
        _settings.FullViewMargin,
        CameraFormulas.MinFieldOfViewDeg(_settings.FieldOfViewDeg, ViewAspect),
        _settings.MaxDistanceCapM);

    // Two opposite keys cancel each other out. Masks and not HasFlag: unoptimised builds box it, on every frame.
    private static int Axis(CameraMoves moves, CameraMoves positive, CameraMoves negative) =>
        ((moves & positive) != 0 ? 1 : 0) - ((moves & negative) != 0 ? 1 : 0);

    private static double Wrap(double degrees) => ((degrees % FullTurnDeg) + FullTurnDeg) % FullTurnDeg;
}
