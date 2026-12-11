using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Time;

/// <summary>One defect of the time data; the parameter is the key of data it is about.</summary>
public sealed record TimeSettingsError(string Parameter, string Message);

/// <summary>Rejects time data out of range; nothing is ever clamped (partida/tiempo, parameters).</summary>
public static class TimeSettingsValidator
{
    public static IReadOnlyList<TimeSettingsError> Validate(TimeSettings settings, int worldStepSeconds, int maxStepsPerSecond) =>
        throw new NotImplementedException();
}
