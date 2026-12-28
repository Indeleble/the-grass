using System;
using TheGrass.Simulation.Session;

namespace TheGrass.Content.Saves;

/// <summary>The lines about the water of a game, written beside its recording (story montaje 047).</summary>
public sealed class WaterDiagnosticsLog : IDisposable
{
    private WaterDiagnosticsLog()
    {
    }

    /// <summary>Why the log stopped, or null while it goes on.</summary>
    public string? Failure { get; }

    /// <summary>Follows the water of a game from now on.</summary>
    /// <param name="intervalSteps">Steps between two lines of the balance.</param>
    /// <exception cref="System.IO.IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">As above.</exception>
    public static WaterDiagnosticsLog Start(string path, GameSession session, int intervalSteps) =>
        throw new NotImplementedException($"{path} {session} {intervalSteps}");

    public void Dispose()
    {
    }
}
