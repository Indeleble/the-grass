using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the tests of the root hand it: the content of data/ and a small flat terrain.</summary>
internal static class SessionFixture
{
    public const string Seed = "valley";
    public const string Creation = "game.creation";

    // Two chunks a side, of the 256 cells a publication chunk holds.
    private const int MapSide = 32;
    private const int ChunkSide = 16;
    private const int Ground = 100_000;
    private const int ReadDelaySteps = 8;

    public static readonly ContentSet Content = DataFolderTests.LoadBaseGame();

    public static SessionRequest Request(string seed = Seed, params LoadedMod[] mods) =>
        new(Content, seed, mods, new SessionPorts(), Terrain(), ReadDelaySteps);

    public static void Run(GameSession session, int steps)
    {
        var runner = new InlineSimulationRunner(session.World);
        for (var i = 0; i < steps; i++)
        {
            runner.Authorize(session.World.StepCount + 1);
            runner.TryTakeResult(out _);
        }
    }

    /// <summary>Settlers created by command, with the levels the founder step of ADR-0024 will give them.</summary>
    public static void CreateSettlers(GameSession session, int count)
    {
        var creation = session.Commands.SinkForSystem(Creation);
        for (var id = 1; id <= count; id++)
        {
            session.Needs.Parts.Levels.Add(new SettlerId(id));
            creation.Emit(new CreateFounderCommand(new Ratio(25, 1)));
        }
    }

    private static InitialTerrain Terrain()
    {
        var levels = Enumerable.Repeat(Ground, MapSide * MapSide).ToArray();
        return new InitialTerrain
        {
            Shape = new GridShape(MapSide, MapSide, ChunkSide),
            SubstrateIds = ["substrate.earth"],
            Surface = levels,
            ReferenceSurface = levels,
            TopLayerSubstrate = new byte[MapSide * MapSide],
            BottomSubstrate = new byte[MapSide * MapSide],
            BottomTop = levels,
            Occupancy = new byte[MapSide * MapSide],
            RiverInlets = [.. Enumerable.Range(14, 4).Select(row => new CellIndex(row * MapSide))],
            RiverOutlets = [.. Enumerable.Range(0, MapSide).Select(row => new CellIndex((row * MapSide) + MapSide - 1))],
        };
    }
}

/// <summary>A mod written for a test: it does what it is given in its Initialize.</summary>
internal sealed class ScriptedMod(Action<IModSetup> initialize) : IMod
{
    public static LoadedMod Loaded(string id, Action<IModSetup> initialize) =>
        new(id, "1.0.0", new ScriptedMod(initialize));

    public void Initialize(IModSetup setup) => initialize(setup);
}

/// <summary>The state of a mod: one byte.</summary>
internal sealed class OneByteState : IModSaveHook
{
    public int StateVersion => 1;

    public byte[] Save() => [7];

    public void Load(int stateVersion, ReadOnlySpan<byte> data)
    {
    }
}
