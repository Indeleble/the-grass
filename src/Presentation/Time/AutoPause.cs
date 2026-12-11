using System;
using System.Collections.Generic;
using System.Linq;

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
    // Universal constant.
    private const int SecondsPerDay = 86_400;

    private readonly ICriticalAlertSource _alerts;
    private readonly long _cooldownSteps;

    // The step of the last automatic pause each key caused.
    private readonly Dictionary<string, long> _lastPause = new(StringComparer.Ordinal);

    public AutoPause(ICriticalAlertSource alerts, TimeSettings settings, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(alerts);
        ArgumentNullException.ThrowIfNull(settings);

        _alerts = alerts;
        _cooldownSteps = (long)settings.AutoPauseCooldownDays * SecondsPerDay / worldStepSeconds;
        Enabled = settings.AutoPauseByDefault;
    }

    /// <summary>The player's option.</summary>
    public bool Enabled { get; set; }

    /// <summary>The alerts of the last automatic pause, to be named by the indicator.</summary>
    public IReadOnlyList<string> Causes { get; private set; } = [];

    /// <summary>The alerts of the last step with alerts that did not pause because of their cooldown.</summary>
    public IReadOnlyList<string> Suppressed { get; private set; } = [];

    /// <returns>True if the alerts of that step would pause.</returns>
    public bool WouldPause(long step) => Enabled && _alerts.NewCriticalAlerts(step).Any(key => !IsCooling(key, step));

    /// <summary>The step is published: records what happened with its alerts.</summary>
    /// <param name="step">Number of the step.</param>
    /// <param name="paused">The game did pause automatically; only then is a cooldown opened.</param>
    public void Publish(long step, bool paused)
    {
        var keys = _alerts.NewCriticalAlerts(step);
        if (keys.Count == 0)
        {
            return;
        }

        if (!paused)
        {
            Suppressed = Enabled ? [.. keys.Where(key => IsCooling(key, step))] : [];
            return;
        }

        // A key still cooling is named with the others but caused nothing: its cooldown does not move.
        foreach (var key in keys.Where(key => !IsCooling(key, step)).ToArray())
        {
            _lastPause[key] = step;
        }

        Causes = [.. keys];
        Suppressed = [];
    }

    private bool IsCooling(string key, long step) =>
        _lastPause.TryGetValue(key, out var last) && step - last < _cooldownSteps;
}
