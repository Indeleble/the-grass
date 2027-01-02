using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// The solver of the water the host gives, such as that of the GPU (hydrology 029e); null for that of
    /// <see cref="Ports"/>. The one adapter of the engine a host hands to the root (ADR-0029 D1, D91).
    /// </summary>
    public WaterSolverFactory? WaterSolver { get; init; }

    /// <summary>
    /// False for a game whose river brings no water (D104): for tests and the console, so that long runs that
    /// are not about the water end in reasonable time. The rest of the water runs as in a game.
    /// </summary>
    public bool River { get; init; } = true;
}

/// <param name="Session">Null if no game was created.</param>
/// <param name="Rejection">Why the request cannot create a game, as <see cref="CreationValidator"/> says.</param>
public sealed record NewGameResult(GameSession? Session, ReasonCode Rejection);

/// <summary>
/// The one way to create a game (ADR-0024): the orchestrator on the world the root mounts. The game is handed over
/// stopped at step 0; showing it paused at 1x belongs to the host.
/// </summary>
public static class SessionCreation
{
    public static NewGameResult Create(NewGameRequest request) => Create(request, GameSession.Build);

    internal static NewGameResult Create(NewGameRequest request, Func<SessionRequest, GameSession> mount)
    {
        ArgumentNullException.ThrowIfNull(request);
        GameSession? mounted = null;
        var steps = Steps(request.Content, () => mounted!, request.River);
        var ports = PortsOf(request);
        var orchestrator = new CreationOrchestrator<GameSession>(
            steps,
            terrain => mounted = mount(new SessionRequest(
                request.Content, request.Seed, request.Mods, ports, terrain, request.DeferredDelaySteps)
            {
                River = request.River,
            }));
        var session = orchestrator.Create(new CreationRequest(request.Seed, request.MapSizeM));
        return new NewGameResult(session, steps.OfType<ValidationStep>().Single().Rejection);
    }

    internal static SessionPorts PortsOf(NewGameRequest request)
    {
        if (request.River && request.WaterSolver is null)
        {
            return request.Ports;
        }

        var solver = request.WaterSolver ?? request.Ports.WaterSolver;
        return request.Ports with { WaterSolver = request.River ? solver : SessionWater.WithoutRiver(solver) };
    }

    internal static ICreationStep[] Steps(ContentSet content, Func<GameSession> mounted, bool river) =>
    [
        new ValidationStep(content),
        new GenerationStep(content),
        new SettlementStep(mounted, river),
        AbsentCampsiteStep.Instance,
        AbsentFoundersStep.Instance,
    ];
}
