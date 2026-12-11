using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Session;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// Where the game is, as the view sees it (ADR-0010 D11). It is immutable and replaced whole, so that it can be read
/// while there are no steps, as when a game is being created.
/// </summary>
public sealed class GameStatePublication
{
    private readonly Ratio _progress;

    /// <exception cref="ArgumentException">A summary was given for a game that is not finished.</exception>
    public GameStatePublication(GameStatus status, GameSummary? summary = null)
    {
        if (summary is not null && status != GameStatus.Finished)
        {
            throw new ArgumentException($"Only a finished game has a summary, not {status}.", nameof(summary));
        }

        Status = status;
        Summary = summary;
    }

    /// <summary>What is published before anything happens.</summary>
    public static GameStatePublication NoGame { get; } = new(GameStatus.NoGame);

    public GameStatus Status { get; }

    public GameSummary? Summary { get; }

    /// <summary>Text id of the phase of the creation, if a game is being created.</summary>
    public string? CreationPhase { get; init; }

    /// <summary>Progress of the creation, from 0 to 1.</summary>
    public Ratio Progress
    {
        get => _progress;
        init
        {
            if (value < new Ratio(0, 1) || value > new Ratio(1, 1))
            {
                throw new ArgumentException(
                    $"The progress {value.Numerator}/{value.Denominator} is outside 0 to 1.", nameof(value));
            }

            _progress = value;
        }
    }

    /// <summary>Text id of the error, if there is one to show.</summary>
    public string? Error { get; init; }
}
