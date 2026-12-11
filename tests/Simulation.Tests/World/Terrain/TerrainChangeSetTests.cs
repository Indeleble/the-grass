using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terrain;

// What phase 1 publishes: the cells changed and the version of every chunk (ADR-0008 D7).
public class TerrainChangeSetTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int StepSeconds = 10;
    private const long FirstStep = 41;

    private const byte Earth = 0;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static InitialTerrain Flat() => new()
    {
        Shape = Shape,
        SubstrateIds = ["substrate.earth"],
        Surface = Filled(100_000),
        ReferenceSurface = Filled(100_000),
        TopLayerSubstrate = Filled(Earth),
        BottomSubstrate = Filled(Earth),
        BottomTop = Filled(97_000),
        Occupancy = Filled((byte)0),
    };

    private static CellIndex At(int x, int z) => Shape.IndexOf(new(x, z));

    private static TerrainCommand Dig(params CellIndex[] cells) => new(false, [.. cells]);

    private static TerrainCommand Lay(params CellIndex[] cells) => new(true, [.. cells]);

    [Fact]
    public void Phase1_TwoEditsOverTheSameCells_PublishesEachCellOnceInCanonicalOrder()
    {
        var world = new World();

        world.Run(Dig(At(20, 17), At(1, 0)), Lay(At(20, 17), At(0, 1), At(1, 0)));

        Assert.Equal([At(1, 0), At(0, 1), At(20, 17)], world.Changes.ChangedCells.ToArray());
        Assert.Equal([new TerrainChunk(0), new TerrainChunk(3)], world.Changes.TouchedChunks.ToArray());
        Assert.Empty(world.Changes.ChangedFaces.ToArray());
        Assert.Equal(FirstStep, world.Changes.Step);
    }

    [Fact]
    public void Phase1_TheSameCommandsInAnyArrivalOrder_PublishesTheSameSet()
    {
        TerrainCommand[] commands = [Dig(At(31, 31), At(2, 0)), Lay(At(2, 0), At(17, 3)), Dig(At(0, 20))];
        var first = new World();
        var second = new World();

        first.Run(commands);
        second.Run([.. commands.Reverse()]);

        Assert.Equal(first.Changes.ChangedCells.ToArray(), second.Changes.ChangedCells.ToArray());
        Assert.Equal(first.Changes.TouchedChunks.ToArray(), second.Changes.TouchedChunks.ToArray());
        Assert.NotEmpty(first.Changes.ChangedCells.ToArray());
    }

    [Fact]
    public void ChunkVersion_AfterAnEditAtStepN_IsNForReliefAndColumnOnly()
    {
        var world = new World();

        world.Run(Dig(At(17, 1)));

        var versions = world.Versions();
        Assert.Equal(FirstStep, versions[(1, TerrainLayerGroup.Relief)]);
        Assert.Equal(FirstStep, versions[(1, TerrainLayerGroup.Column)]);
        Assert.All(
            versions.Where(version => version.Key.Chunk != 1 || version.Key.Group is not
                (TerrainLayerGroup.Relief or TerrainLayerGroup.Column)),
            version => Assert.Equal(0, version.Value));
    }

    [Fact]
    public void Phase1_AStepWithoutEdits_PublishesAnEmptySetAndKeepsTheVersions()
    {
        var world = new World();
        world.Run(Dig(At(0, 0)));
        var versions = world.Versions();

        world.Run();

        Assert.Empty(world.Changes.ChangedCells.ToArray());
        Assert.Empty(world.Changes.ChangedFaces.ToArray());
        Assert.Empty(world.Changes.TouchedChunks.ToArray());
        Assert.Equal(FirstStep + 1, world.Changes.Step);
        Assert.Equal(versions, world.Versions());
    }

    [Fact]
    public void Phase1_ALaterEdit_MovesOnlyTheVersionOfItsChunk()
    {
        var world = new World();
        world.Run(Dig(At(0, 0)));

        world.Run(Dig(At(0, 16)));

        Assert.Equal(FirstStep, world.Grid.ChunkVersion(new TerrainChunk(0), TerrainLayerGroup.Relief));
        Assert.Equal(FirstStep + 1, world.Grid.ChunkVersion(new TerrainChunk(2), TerrainLayerGroup.Relief));
        Assert.Equal([At(0, 16)], world.Changes.ChangedCells.ToArray());
    }

    [Fact]
    public void ChunkVersion_OfAChunkBeyondTheMap_Throws()
    {
        var grid = new TerrainGrid(Flat());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => grid.ChunkVersion(new TerrainChunk(Shape.ChunkCount), TerrainLayerGroup.Relief));
    }

    // Publishing reuses its buffers and walks only what changed, never the map.
    [Fact]
    public void Run_WithNothingChanged_AllocatesNothing()
    {
        var recorder = new TerrainGrid(Flat()).ChangeRecorder;
        var context = default(StepContext) with { Step = 1 };
        recorder.Run(in context);

        var before = GC.GetAllocatedBytesForCurrentThread();
        recorder.Run(in context);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void ChangeRecorder_ClosesPhase1()
    {
        var descriptor = new TerrainGrid(Flat()).ChangeRecorder.Descriptor;

        Assert.Equal(StepPhase.Commands, descriptor.Phase);
        Assert.Equal(Cadence.EveryStep, descriptor.Cadence);
        Assert.Equal(Anchor.Last, descriptor.Anchor);
    }

    private sealed class FakeTerrain;

    private readonly record struct TerrainCommand(bool IsFill, ImmutableArray<CellIndex> Cells)
        : ICommand<FakeTerrain>;

    private sealed class TerrainHandler(ITerrainEditor editor) : ICommandHandler<TerrainCommand>
    {
        private const int Units = 100;

        public CommandResult Validate(in TerrainCommand command, in CommandContext context)
        {
            var isValid = editor.CanApply(EditOf(command), out var reason);

            return new CommandResult(isValid, reason);
        }

        public long Apply(in TerrainCommand command, in CommandContext context) =>
            editor.Apply(EditOf(command)).Length;

        private static TerrainEdit EditOf(in TerrainCommand command)
        {
            var cells = command.Cells.Select(cell => new CellThickness(cell, Units)).ToArray();

            return command.IsFill ? TerrainEdit.Fill(cells, Earth, false) : TerrainEdit.Excavation(cells);
        }
    }

    // A whole step with the terrain as the only system, so that the set is published where the game does.
    private sealed class World
    {
        private readonly ICommandSink _sink;
        private readonly SimulationStep _step;

        public World()
        {
            var types = new CommandTypeRegistry();
            types.Register<TerrainCommand, FakeTerrain>(
                new CommandDeclaration("terrain.fake_edit", 1, ApplyStage.Terrain, [CommandOrigin.System]),
                (in TerrainCommand _) => null);
            types.Close();
            var queue = new CommandQueue(types, new EmitterTable(["roads"], []));
            queue.RegisterHandler(new TerrainHandler(new TerrainEditor(Grid)));
            _sink = queue.SinkForSystem("roads");
            var time = new WorldTimeParameters(StepSeconds, 2_400, 15, 0);
            _step = new SimulationStep(time, queue, [Grid.ChangeRecorder]) { StepCount = FirstStep - 1 };
        }

        public TerrainGrid Grid { get; } = new(Flat());

        public TerrainChangeSet Changes => Grid.ChangeRecorder.Changes;

        public void Run(params TerrainCommand[] commands)
        {
            foreach (var command in commands)
            {
                _sink.Emit(command);
            }

            _step.Run();
        }

        public Dictionary<(int Chunk, TerrainLayerGroup Group), long> Versions() =>
            Enumerable.Range(0, Shape.ChunkCount)
                .SelectMany(chunk => Enum.GetValues<TerrainLayerGroup>().Select(group => (chunk, group)))
                .ToDictionary(key => key, key => Grid.ChunkVersion(new TerrainChunk(key.chunk), key.group));
    }
}
