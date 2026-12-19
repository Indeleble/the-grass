using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Water;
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
    private const int CellMm = GridResolve.CellSizeMm;

    public static readonly ContentSet Content = DataFolderTests.LoadBaseGame();

    /// <summary>A world whose river brings no water: the tests that are not about the water run days cheaply.</summary>
    public static SessionRequest Request(string seed = Seed, params LoadedMod[] mods) =>
        RequestWithRiver(seed, mods) with { Ports = new SessionPorts { WaterSolver = DryRiverSolver.Make } };

    /// <summary>The ports of a host: the CPU twin with the river of data/, at its real cost (about 70 ms a step).</summary>
    public static SessionRequest RequestWithRiver(string seed = Seed, params LoadedMod[] mods) =>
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

    /// <summary>The same world with a lift (in height units) at each point of the ground, given the x and z in mm of the centre of its cell.</summary>
    public static SessionRequest RequestOverRelief(Func<int, int, int> lift) =>
        Request() with { Terrain = Terrain(lift) };

    private static InitialTerrain Terrain(Func<int, int, int>? lift = null)
    {
        var levels = Enumerable.Range(0, MapSide * MapSide)
            .Select(cell => Ground + (lift?.Invoke((cell % MapSide * CellMm) + (CellMm / 2), (cell / MapSide * CellMm) + (CellMm / 2)) ?? 0))
            .ToArray();
        return new InitialTerrain
        {
            Shape = new GridShape(MapSide, MapSide, ChunkSide),
            // One of data/: terraforming reads the substrates of the map from the catalogue.
            SubstrateIds = ["silt"],
            Surface = levels,
            ReferenceSurface = levels,
            TopLayerSubstrate = new byte[MapSide * MapSide],
            BottomSubstrate = new byte[MapSide * MapSide],
            BottomTop = levels,
            Occupancy = new byte[MapSide * MapSide],
            // A river that leaves the map beside where it enters, so that the water stays in one corner and costs
            // the tests of the root little.
            RiverInlets = [new CellIndex(1)],
            RiverOutlets = [new CellIndex(0), new CellIndex(2)],
        };
    }
}

/// <summary>The CPU twin, without the water of the river: everything else of the water runs as in a game.</summary>
internal sealed class DryRiverSolver(IWaterSolver twin) : IWaterSolver
{
    public static IWaterSolver Make(GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        new DryRiverSolver(new SessionPorts().WaterSolver(shape, bed, parameters));

    public void Load(WaterState state) => twin.Load(state);

    public void BeginStep(long worldStep, WaterStepInput input, int substeps) => twin.BeginStep(
        worldStep,
        new WaterStepInput
        {
            ElevationEdits = input.ElevationEdits,
            Withdrawals = input.Withdrawals,
            Transfers = input.Transfers,
            Deposits = input.Deposits,
            Rain = input.Rain,
            Outlets = input.Outlets,
        },
        substeps);

    public int Advance(int maxSubsteps) => twin.Advance(maxSubsteps);

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        twin.TryTakeSummary(worldStep, out summary);

    public WaterChunkSummary WaitSummary(long worldStep) => twin.WaitSummary(worldStep);

    public void RequestSheet(long worldStep) => twin.RequestSheet(worldStep);

    public bool TryTakeSheet(out WaterSheet sheet) => twin.TryTakeSheet(out sheet);

    public WaterSheet WaitSheet(long worldStep) => twin.WaitSheet(worldStep);

    public WaterState ExportState() => twin.ExportState();

    public void Dispose() => twin.Dispose();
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
