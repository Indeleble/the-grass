using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The rock a cut takes comes off the live volume of its outcrop (terraforming rule 7; story 044).
public sealed class OutcropCutTests
{
    private const int Side = 16;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Granite = 2;
    private const long InitialVolume = 100_000_000;

    // One metre over the cell of 2 x 2 m, in cubic centimetres.
    private const long OneMetreOfCell = 4_000_000;

    private static readonly CellIndex OutcropCell = new(5);
    private static readonly CellIndex OtherCell = new(9);

    // CA-H044-1
    [Fact]
    public void Cut_OfRockOfAnOutcrop_LowersItsVolumeByExactlyWhatWasCut()
    {
        var game = new Game(Granite, baseBelow: 5 * Metre);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume - OneMetreOfCell), game.Outcrops.VolumeOf("outcrop-0"));
    }

    [Fact]
    public void Cut_OfRockThroughTheBase_TakesOnlyTheRockAboveIt()
    {
        var game = new Game(Granite, baseBelow: Metre / 2);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume - (OneMetreOfCell / 2)), game.Outcrops.VolumeOf("outcrop-0"));
    }

    // CA-H044-2
    [Fact]
    public void Cut_OfRock_IsKeptByASaveAndChangesTheHashOnlyThen()
    {
        var game = new Game(Granite, baseBelow: 5 * Metre);
        var before = Hash(game.Outcrops);

        game.Cut(Metre, OtherCell);
        Assert.Equal(before, Hash(game.Outcrops));

        game.Cut(Metre, OutcropCell);
        Assert.NotEqual(before, Hash(game.Outcrops));

        var loaded = Game.Generated(baseBelow: 5 * Metre);
        var context = new Context();
        loaded.ImportState(new CanonicalReader(Export(game.Outcrops)), game.Outcrops.StateVersion, context);
        Assert.Equal(new Volume(InitialVolume - OneMetreOfCell), loaded.VolumeOf("outcrop-0"));
        Assert.Equal(Hash(game.Outcrops), Hash(loaded));
    }

    // CA-H044-3
    [Fact]
    public void Cut_OfRockOutsideAnOutcrop_ChangesNoVolume()
    {
        var game = new Game(Granite, baseBelow: 5 * Metre);

        game.Cut(Metre, OtherCell);

        Assert.Equal(new Volume(InitialVolume), game.Outcrops.VolumeOf("outcrop-0"));
    }

    // CA-H044-3
    [Fact]
    public void Cut_OfSoilOnTheCellOfAnOutcrop_ChangesNoVolume()
    {
        var game = new Game(Silt, baseBelow: 5 * Metre);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume), game.Outcrops.VolumeOf("outcrop-0"));
    }

    // m2 of the review: the walk goes from the top layer to the bottom inside one column.
    [Fact]
    public void Cut_ThroughSoilOverRockInOneColumn_TakesOnlyTheRockPart()
    {
        var game = new Game(Silt, baseBelow: 5 * Metre, bottom: Granite, topLayer: Metre / 2);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume - (OneMetreOfCell / 2)), game.Outcrops.VolumeOf("outcrop-0"));
    }

    [Fact]
    public void Cut_ThroughASoilFillOverRockInOneColumn_TakesOnlyTheRockPart()
    {
        var game = new Game(Granite, baseBelow: 5 * Metre);
        game.Fill(Metre / 2, OutcropCell, Silt);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume - (OneMetreOfCell / 2)), game.Outcrops.VolumeOf("outcrop-0"));
    }

    // m1 of the review (rule 7): rock laid over the outcrop is not the rock of the outcrop.
    [Fact]
    public void Cut_OfRockFilledOverAnOutcrop_ChangesNoVolume()
    {
        var game = new Game(Granite, baseBelow: 5 * Metre);
        game.Fill(Metre, OutcropCell, Granite);

        game.Cut(Metre, OutcropCell);

        Assert.Equal(new Volume(InitialVolume), game.Outcrops.VolumeOf("outcrop-0"));
    }

    private static ulong Hash(IHashableState state) => new StateHasher([state]).Compute().Total;

    private static byte[] Export(LiveOutcrops outcrops)
    {
        var writer = new CanonicalWriter();
        ((ISavableState)outcrops).ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private sealed class Context : ILoadContext
    {
        public SaveHeader Header => throw new System.NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new System.NotSupportedException("These sections name no content.");
    }

    // Flat ground of one substrate; the cell 5 is an outcrop whose base is `baseBelow` under the surface.
    private sealed class Game
    {
        private static readonly string[] Ids = ["silt", "gravel", "granite"];

        private static readonly IReadOnlyList<Substrate> Substrates =
            [Make(SubstrateType.Soil), Make(SubstrateType.Soil), Make(SubstrateType.Rock)];

        private readonly WorkOrders _orders = new();
        private readonly TerrainGrid _terrain;
        private readonly CommandQueue _queue;
        private long _step;

        // A top layer of `topLayer` units over a bottom of another substrate, or one substrate all the way down.
        public Game(byte top, int baseBelow, byte? bottom = null, int topLayer = 20 * Metre)
        {
            _terrain = Flat(top, bottom ?? top, topLayer);
            Outcrops = Generated(baseBelow);
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var surplus = SurplusDoubles.Surplus(_terrain, _orders, stockpiles, Ids, Substrates, Side);
            var types = new CommandTypeRegistry();
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["works"], []));
            _queue.RegisterHandler(new ApplySegmentHandler(
                _terrain,
                new TerrainEditor(_terrain),
                _orders,
                surplus,
                new StorageSites(resources),
                TerraformingSamples.Parameters,
                clearing: null,
                Outcrops,
                Substrates));
        }

        public LiveOutcrops Outcrops { get; }

        public static LiveOutcrops Generated(int baseBelow) => new([
            new InitialOutcrop(
                "outcrop-0",
                [new InitialOutcropCell(OutcropCell, Ground - baseBelow)],
                new Volume(InitialVolume)),
        ]);

        public void Cut(int depth, CellIndex cell) => Apply(SegmentTask.Cut, -depth, cell, Silt);

        public void Fill(int height, CellIndex cell, byte substrate) =>
            Apply(SegmentTask.Fill, height, cell, substrate);

        private void Apply(SegmentTask task, int rise, CellIndex cell, byte substrate)
        {
            var order = _orders.Create(
                [new SegmentDefinition(
                    task,
                    new Duration(1),
                    [new TargetCell(cell, new Elevation(_terrain.Surface(cell).Units + rise))])],
                [cell]);
            var segment = _orders.Segments.Of(order)[0];
            var ticket = _queue.SinkForSystem("works").Emit(new ApplySegmentCommand(segment, substrate, false));
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied, $"Rejected with {outcome.Reason}.");
        }

        private static Substrate Make(SubstrateType type) => new()
        {
            Type = type,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 25,
        };

        private static TerrainGrid Flat(byte top, byte bottom, int topLayer)
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = new GridShape(Side, Side, chunkSideCells: 8),
                SubstrateIds = Ids,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(top, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(bottom, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - topLayer).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
