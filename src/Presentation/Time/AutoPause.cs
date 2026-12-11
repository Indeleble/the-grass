using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Time;

/// <summary>What the alerts system says of a step; deciding what is new or critical is theirs.</summary>
public interface ICriticalAlertSource
{
    /// <returns>The identity keys of the alerts that appeared, or became critical, in that step.</returns>
    IReadOnlyList<string> NewCriticalAlerts(long stepNumber);
}

/// <summary>
/// The automatic pause and its cooldown per identity key (partida/tiempo, rule 9). It is presentation: none of
/// it is saved.
/// </summary>
public sealed class AutoPause
{
    public AutoPause(ICriticalAlertSource alerts, TimeSettings settings, int worldStepSeconds) =>
        throw new NotImplementedException();

    /// <summary>The player's option.</summary>
    public bool Enabled { get; set; }

    /// <summary>The alerts of the last automatic pause, to be named by the indicator.</summary>
    public IReadOnlyList<string> Causes => throw new NotImplementedException();

    /// <summary>The alerts of the last step with alerts that did not pause because of their cooldown.</summary>
    public IReadOnlyList<string> Suppressed => throw new NotImplementedException();

    /// <returns>True if the alerts of that step would pause.</returns>
    public bool WouldPause(long step) => throw new NotImplementedException();

    /// <summary>The step is published: records what happened with its alerts.</summary>
    /// <param name="step">Number of the step.</param>
    /// <param name="paused">The game did pause automatically; only then is a cooldown opened.</param>
    public void Publish(long step, bool paused) => throw new NotImplementedException();
}
