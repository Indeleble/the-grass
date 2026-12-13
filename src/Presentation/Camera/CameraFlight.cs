using System;

namespace TheGrass.Presentation.Camera;

/// <summary>
/// A move of the camera by itself, from where it was to a target, in real time. It gives the same values at any frame
/// rate, and it starts and ends at rest so that nothing jumps.
/// </summary>
internal sealed class CameraTransition
{
    private readonly double _durationS;
    private double _elapsedS;

    public CameraTransition(double durationS) => _durationS = durationS;

    public bool Done => _elapsedS >= _durationS;

    /// <returns>The part of the way covered after this time, from 0 to 1.</returns>
    public double Advance(double seconds)
    {
        _elapsedS += seconds;
        var part = Done ? 1 : _elapsedS / _durationS;

        return part * part * (3 - (2 * part));
    }
}

/// <summary>The flight of the pivot to a point (rule 7); it moves nothing else.</summary>
internal sealed class CameraFlight
{
    private readonly CameraState _from;
    private readonly double _toX;
    private readonly double _toZ;
    private readonly CameraTransition _transition;

    public CameraFlight(CameraSettings settings, CameraState from, double toX, double toZ)
    {
        (_from, _toX, _toZ) = (from, toX, toZ);

        var travelM = double.Hypot(toX - from.PivotX, toZ - from.PivotZ);
        _transition = new CameraTransition(CameraFormulas.FlightDurationS(settings, travelM));
    }

    public bool Done => _transition.Done;

    public CameraState Advance(CameraState current, double seconds)
    {
        var part = _transition.Advance(seconds);

        return current with
        {
            PivotX = double.Lerp(_from.PivotX, _toX, part),
            PivotZ = double.Lerp(_from.PivotZ, _toZ, part),
        };
    }
}

/// <summary>The turn of the compass: north up by the shortest way, without moving the pivot.</summary>
internal sealed class NorthTurn
{
    private const double FullTurnDeg = 360;

    private readonly double _fromDeg;
    private readonly double _turnDeg;
    private readonly CameraTransition _transition;

    public NorthTurn(CameraSettings settings, double fromDeg)
    {
        _fromDeg = fromDeg;
        // With north straight behind, both ways are as long: it turns counterclockwise.
        _turnDeg = fromDeg <= FullTurnDeg / 2 ? -fromDeg : FullTurnDeg - fromDeg;
        _transition = new CameraTransition(settings.MinFlightDurationS);
    }

    public bool Done => _transition.Done;

    public CameraState Advance(CameraState current, double seconds)
    {
        var yawDeg = _fromDeg + (_turnDeg * _transition.Advance(seconds));

        return current with { YawDeg = yawDeg % FullTurnDeg };
    }
}
