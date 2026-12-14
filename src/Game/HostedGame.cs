using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;

// One by one: these are all that Game may name of the simulation besides publications and commands.
using GameSession = TheGrass.Simulation.Session.GameSession;
using SessionCreation = TheGrass.Simulation.Session.SessionCreation;
using ThreadedSimulationRunner = TheGrass.Simulation.Loop.ThreadedSimulationRunner;
using WaterSolverFactory = TheGrass.Simulation.Session.WaterSolverFactory;

namespace TheGrass.Game;

/// <summary>
/// A game as the host holds it: created and on the runner with a thread, with no step authorised, which is how it
/// is paused (ADR-0024 D5). No engine types: tests compile this file.
/// </summary>
public sealed class HostedGame : IDisposable
{
    // Technical value: the seed of development runs, until the creation screen proposes one (ADR-0024 D7).
    public const string DevelopmentSeed = "development";

    private const string SeedOption = "--seed";

    private HostedGame(GameSession session)
    {
        Session = session;
        Runner = new ThreadedSimulationRunner(session.World);
    }

    public GameSession Session { get; }

    public ThreadedSimulationRunner Runner { get; }

    /// <summary>Takes seconds: the whole valley is generated, so it does not belong on the main thread.</summary>
    /// <param name="water">The solver of the water the host gives, such as that of the GPU (hydrology 029e); null
    /// for the CPU twin.</param>
    /// <exception cref="ContentLoadException">The data folder has errors.</exception>
    public static HostedGame Create(string dataFolder, string seed, WaterSolverFactory? water = null)
    {
        var content = BaseGameContent.Load(dataFolder);
        var created = SessionCreation.Create(BaseGameContent.NewGame(content, seed) with { WaterSolver = water });
        return new HostedGame(created.Session
            ?? throw new InvalidOperationException($"No game was created: reason {created.Rejection}."));
    }

    /// <returns>What follows '--seed' in the command line, or the seed of development.</returns>
    public static string SeedFrom(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var seed = arguments.SkipWhile(argument => argument != SeedOption).Skip(1).FirstOrDefault()?.Trim();
        return string.IsNullOrEmpty(seed) ? DevelopmentSeed : seed;
    }

    /// <returns>The lines that report why no game was created, worded as SimCli words them.</returns>
    public static IReadOnlyList<string> Describe(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return failure is ContentLoadException content
            ? [.. content.Errors.Select(error => $"error: {error}")]
            : [$"error: {failure.Message}"];
    }

    public void Dispose() => Runner.Dispose();
}
