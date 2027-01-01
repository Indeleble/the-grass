using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Publicacion;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The green and the dry grass of each cell, as the view gets them (vegetacion 030).</summary>
public sealed class HerbaceousPublisherTests(ITestOutputHelper output)
{
    private const int Side = 16;
    private const int Full = HerbaceousLayer.FullCover;

    private static readonly GridShape FourChunks = new(2 * Side, 2 * Side, Side);

    // In chunk 0, and in the one south east of it.
    private static readonly CellIndex First = new(0);
    private static readonly CellIndex Last = new((2 * Side * 2 * Side) - 1);

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(99, 0, 0, 0)]
    [InlineData(100, 0, 17, 0)]
    [InlineData(1_500, 700, 136, 68)]
    [InlineData(Full, 0, 255, 0)]
    [InlineData(0, Full, 0, 255)]
    [InlineData(0, 2 * Full, 0, 255)]
    public void Published_IsAByteOfAFixedNumberOfSteps(int cover, int dry, byte green, byte straw)
    {
        var view = new View(FourChunks);
        view.Set(First, cover, dry);

        var sent = view.Close();

        if (green == 0 && straw == 0)
        {
            Assert.Empty(sent);
            return;
        }

        Assert.Equal((green, straw), (sent.Green(0)[0], sent.Dry(0)[0]));
    }

    [Fact]
    public void Published_IsTheValueOfEachCellInItsPlaceOfTheChunk()
    {
        var view = new View(FourChunks);
        view.Set(Last, Full, 0);

        var sent = view.Close();

        Assert.Equal([3], sent.Chunks);
        Assert.Equal(255, sent.Green(3)[^1]);
        Assert.Equal(255, sent.Green(3).Sum(value => (int)value));
    }

    [Fact]
    public void ADayClose_SendsOnlyTheChunksThatChangedOfStep()
    {
        var view = new View(FourChunks);
        view.Set(First, 1_500, 0);
        view.Set(Last, 1_500, 0);
        Assert.Equal([0, 3], view.Close().Chunks);

        // Within the same step.
        view.Set(First, 1_520, 0);
        Assert.Empty(view.Close());
        view.Set(Last, 1_700, 0);

        var sent = view.Close();

        Assert.Equal([3], sent.Chunks);
        Assert.Equal(view.Step, sent.Version(3));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheDryGrass_AloneAlsoSendsItsChunk(bool withCover)
    {
        var view = new View(FourChunks);
        view.Set(First, withCover ? 1_500 : 0, 0);
        view.Close();
        view.Set(First, withCover ? 1_500 : 0, 700);

        Assert.Equal([0], view.Close().Chunks);
    }

    [Fact]
    public void AStepThatClosesNoDay_SendsNothingOfTheGrowth()
    {
        var view = new View(FourChunks);
        view.Set(First, Full, 0);

        Assert.Empty(view.Run(closesDay: false));
    }

    [Fact]
    public void AStepWithAWork_SendsTheChunksItEmptiedAtOnce()
    {
        var view = new View(FourChunks);
        view.Set(First, Full, 0);
        view.Set(Last, Full, 0);
        view.Close();
        view.Layer.Clear(Last);

        var sent = view.Run(closesDay: false, Last);

        Assert.Equal([3], sent.Chunks);
        Assert.Equal(view.Step, sent.Version(3));
        Assert.Equal(0, sent.Green(3)[^1]);
    }

    [Fact]
    public void TheChangesOfAnEarlierStep_AreNotLookedAtAgain()
    {
        var view = new View(FourChunks);
        view.Run(closesDay: false, First);
        view.Set(First, Full, 0);

        Assert.Empty(view.Run(closesDay: false));
    }

    [Fact]
    public void AFullSnapshot_HasEveryChunkAndWhatItSentIsNotSentAgain()
    {
        var view = new View(FourChunks);
        view.Set(Last, Full, 0);

        var whole = view.Whole();

        Assert.Equal([0, 1, 2, 3], whole.Chunks);
        Assert.Equal(255, whole.Green(3)[^1]);
        Assert.Empty(view.Close());
    }

    [Fact]
    public void AFullSnapshot_KeepsTheStepOfTheLastChangeOfEachChunk()
    {
        var view = new View(FourChunks);
        view.Set(First, Full, 0);
        view.Close();
        var changed = view.Step;
        view.Close();

        var whole = view.Whole();

        Assert.Equal((changed, 0L), (whole.Version(0), whole.Version(1)));
    }

    // A game just loaded: its publisher has sent nothing, and the grass is there already.
    [Fact]
    public void AFullSnapshot_OfGrassNeverSent_GivesItTheStepItIsTakenAt()
    {
        var view = new View(FourChunks);
        view.Run(closesDay: false);
        view.Set(First, Full, 0);

        var whole = view.Whole();

        Assert.Equal((view.Step, 0L), (whole.Version(0), whole.Version(1)));
    }

    [Fact]
    public void TheGame_SendsTheGrassWhenItIsHandedOverAndAsItsDaysClose()
    {
        var session = GameSession.Build(OnDampGround());
        session.Deliver();
        Assert.Equal([0, 1, 2, 3], Sent.Of(session.View).Chunks);

        // A game starts at 06:00, so its first day closes 1,080 steps later.
        SessionFixture.Run(session, 1_079);
        Assert.Empty(Sent.Of(session.View));
        SessionFixture.Run(session, 1);
        Assert.Equal([0, 1, 2, 3], Sent.Of(session.View).Chunks);

        // Confirmed in one step and dug in the next.
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new ConfirmWorkOrderCommand(
            [new TargetCell(new CellIndex(0), new Elevation(session.Terrain.Surface(new CellIndex(0)).Units - 3_000))]));
        SessionFixture.Run(session, 1);
        Assert.Empty(Sent.Of(session.View));
        SessionFixture.Run(session, 1);

        var sent = Sent.Of(session.View);
        Assert.Equal([0], sent.Chunks);
        Assert.Equal(0, sent.Green(0)[0]);
    }

    [Fact]
    public void ALoadedGame_SendsItsGrassOnceWithTheStepOfTheSave()
    {
        var saved = GameSession.Build(OnDampGround());
        saved.Deliver();
        SessionFixture.Run(saved, 1_079);
        Sent.Of(saved.View);
        SessionFixture.Run(saved, 1);
        var before = Sent.Of(saved.View);

        var loaded = SessionLoad.Load(
            new MemoryStream(SessionContinuityTests.SaveFile(saved)), _ => OnDampGround(), new ContentAliasTable([]))
            .Session!;

        var sent = Sent.Of(loaded.View);
        Assert.Equal([0, 1, 2, 3], sent.Chunks);
        Assert.All(sent.Chunks, chunk =>
        {
            Assert.Contains(sent.Green(chunk), green => green > 0);
            Assert.Equal(before.Green(chunk), sent.Green(chunk));
            Assert.Equal(before.Dry(chunk), sent.Dry(chunk));
            Assert.Equal(loaded.World.StepCount, sent.Version(chunk));
        });
        SessionFixture.Run(loaded, 1);
        Assert.Empty(Sent.Of(loaded.View));
    }

    // The measure of the spike (H4): how many chunks leave a day. A synthetic year of 60 days on 64 chunks, whose
    // ground dries in summer and further from the river, which is the western edge.
    [Fact]
    public void AYearOfSeasons_SendsChunksOnlyOnTheDaysTheirGrassChangesOfStep()
    {
        const int Days = 60;
        const int SeasonDays = 15;
        var shape = new GridShape(8 * Side, 8 * Side, Side);
        var meadow = new HerbaceousDayStepTests.Meadow(shape);
        var view = new View(shape, meadow.Layer);
        var perDay = new List<int>();

        for (var day = 0; day < Days; day++)
        {
            var summer = day / SeasonDays == 1;
            Array.ForEach(meadow.Cells, cell => meadow.Moisture.Set(
                cell, Math.Max(0, (summer ? 20.0 : 40.0) - (shape.CellAt(cell).X / 4.0))));
            meadow.Run(days: 1);
            perDay.Add(view.Close().Chunks.Length);
        }

        var seasons = perDay.Chunk(SeasonDays).Select(season => string.Join(' ', season));
        output.WriteLine($"Chunks of {shape.ChunkCount} a day: {string.Join(" | ", seasons)}");
        output.WriteLine($"Total {perDay.Sum()}, mean {perDay.Average():F1}");

        Assert.Equal(shape.ChunkCount, perDay.Max());
        Assert.Contains(0, perDay);
    }

    private static SessionRequest OnDampGround()
    {
        var request = SessionFixture.Request();

        return request with { Ports = request.Ports with { CellMoisture = new EvenMoisture() } };
    }

    /// <summary>The publisher alone, with the grass and the changes of the terrain set by hand.</summary>
    private sealed class View
    {
        private readonly PublisherRegistry _registry = new();
        private readonly TerrainChangeSet _changes = new();

        public View(GridShape shape, HerbaceousLayer? layer = null)
        {
            Layer = layer ?? new HerbaceousLayer(shape);
            _registry.Register(new HerbaceousPublisher(Layer, _changes, new PooledPartitionRunner(4)));
        }

        public HerbaceousLayer Layer { get; }

        public long Step { get; private set; }

        public void Set(CellIndex cell, int cover, int dry)
        {
            Layer.Clear(cell);
            for (var left = dry; left > 0; left -= Full)
            {
                var units = Math.Min(left, Full);
                Layer.Grow(cell, units);
                Layer.Wither(cell, units);
            }

            Layer.Grow(cell, cover);
        }

        public Sent Close() => Run(closesDay: true);

        public Sent Run(bool closesDay, params CellIndex[] changed)
        {
            Step++;
            if (changed.Length > 0)
            {
                _changes.Step = Step;
                _changes.Cells.Clear();
                _changes.Cells.AddRange(changed);
            }

            _registry.Publish(PublicationFakes.ContextOf(Step) with { ClosesDay = closesDay });

            return Sent.Of(_registry.View);
        }

        public Sent Whole()
        {
            // As a game handed over does: it may not have run a step.
            _registry.StandAt(PublicationFakes.ContextOf(Step));
            _registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
            Assert.True(_registry.PublishBetweenSteps());
            var publication = PublicationFakes.Take(_registry.View);
            var whole = new Sent();
            whole.Add(publication.Shared<FullSnapshot>()[0].Chunks);
            _registry.View.Release(publication);

            return whole;
        }
    }

    /// <summary>The chunks of grass of some publications, or of a full snapshot.</summary>
    private sealed class Sent : IEnumerable<int>
    {
        private readonly SortedDictionary<int, (long Version, byte[] Green, byte[] Dry)> _chunks = [];

        public int[] Chunks => [.. _chunks.Keys];

        public static Sent Of(ISimulationView view)
        {
            var sent = new Sent();
            while (view.TryTakeNext(out var publication))
            {
                sent.Add(publication.Chunks);
                if (publication.Shared<FullSnapshot>() is { IsEmpty: false } whole)
                {
                    sent.Add(whole[0].Chunks);
                }

                view.Release(publication);
            }

            return sent;
        }

        public void Add(ChunkDeltaSet chunks)
        {
            foreach (var header in chunks.Headers)
            {
                var isGreen = header.Layer == VegetationViewLayers.GrassGreen;
                if (!isGreen && header.Layer != VegetationViewLayers.GrassDry)
                {
                    continue;
                }

                var chunk = _chunks.GetValueOrDefault(header.ChunkIndex);
                var values = chunks.Values<byte>(header).ToArray();
                _chunks[header.ChunkIndex] = isGreen
                    ? (header.Version, values, chunk.Dry)
                    : (header.Version, chunk.Green, values);
            }
        }

        public byte[] Green(int chunk) => _chunks[chunk].Green;

        public byte[] Dry(int chunk) => _chunks[chunk].Dry;

        public long Version(int chunk) => _chunks[chunk].Version;

        public IEnumerator<int> GetEnumerator() => _chunks.Keys.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class EvenMoisture : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => 50;
    }
}
