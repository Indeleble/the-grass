using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Session;

namespace TheGrass.Simulation.Publication;

public sealed class GameStatePublication
{
    public GameStatePublication(GameStatus status, GameSummary? summary = null) => throw new NotImplementedException();

    public GameStatus Status => throw new NotImplementedException();

    public GameSummary? Summary => throw new NotImplementedException();

    public string? CreationPhase { get; init; }

    public Ratio Progress { get; init; }

    public string? Error { get; init; }
}
