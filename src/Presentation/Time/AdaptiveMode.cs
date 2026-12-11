using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// Slows the clock while the followed settler walks (interfaz/camara-y-controles, rule 21). It only changes
/// how many steps run per real second.
/// </summary>
public sealed class AdaptiveMode
{
    private readonly StepPlanner _planner;
    private readonly Ratio _speed;

    private bool _isEnabled = true;
    private bool _isWalking;

    /// <param name="worldSecondsPerRealSecond">How many times the real pace the walk is seen at.</param>
    public AdaptiveMode(StepPlanner planner, Ratio worldSecondsPerRealSecond, Ratio dayRealSeconds)
    {
        ArgumentNullException.ThrowIfNull(planner);

        _planner = planner;
        _speed = new Ratio(
            checked(worldSecondsPerRealSecond.Numerator * dayRealSeconds.Numerator),
            checked(worldSecondsPerRealSecond.Denominator * dayRealSeconds.Denominator * DaySlots.SecondsPerDay));
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            _isEnabled = value;
            Apply();
        }
    }

    public bool IsBraking => _isEnabled && _isWalking;

    /// <param name="isWalking">Whether the followed settler walks, read from the simulation.</param>
    public void Follow(bool isWalking)
    {
        _isWalking = isWalking;
        Apply();
    }

    private void Apply() => _planner.SpeedLimit = IsBraking ? _speed : null;
}
