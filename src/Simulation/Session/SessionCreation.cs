using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Mods;

namespace TheGrass.Simulation.Session;

/// <summary>What a host hands over to create a game.</summary>
/// <param name="Content">The content of the base game and of the data mods.</param>
/// <param name="Seed">The text the player chose, already trimmed and normalised.</param>
/// <param name="DeferredDelaySteps">R of the water, from data, as in <see cref="SessionRequest"/>.</param>
public sealed record NewGameRequest(ContentSet Content, string Seed, int MapSizeM, int DeferredDelaySteps)
{
    public IReadOnlyList<LoadedMod> Mods { get; init; } = [];

    public SessionPorts Ports { get; init; } = new();
}

/// <param name="Session">Null if no game was created.</param>
/// <param name="Rejection">Why the request cannot create a game, as <see cref="CreationValidator"/> says.</param>
public sealed record NewGameResult(GameSession? Session, ReasonCode Rejection);

public static class SessionCreation
{
    public static NewGameResult Create(NewGameRequest request) => Create(request, GameSession.Build);

    internal static NewGameResult Create(NewGameRequest request, Func<SessionRequest, GameSession> mount) =>
        throw new NotImplementedException();

    internal static ICreationStep[] Steps(ContentSet content) => throw new NotImplementedException();
}
