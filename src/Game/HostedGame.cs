using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;

namespace TheGrass.Game;

/// <summary>A game as the host holds it. No engine types: tests compile this file.</summary>
public sealed class HostedGame : IDisposable
{
    public const string DevelopmentSeed = "development";

    public GameSession Session => throw new NotImplementedException();

    public ThreadedSimulationRunner Runner => throw new NotImplementedException();

    public static HostedGame Create(string dataFolder, string seed) => throw new NotImplementedException();

    public static string SeedFrom(IReadOnlyList<string> arguments) => throw new NotImplementedException();

    public static IReadOnlyList<string> Describe(Exception failure) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
