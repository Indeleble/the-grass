using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Tests.Publicacion;

/// <summary>Rolls from a seed and a purpose, each one with the next key: the count of them is state.</summary>
internal sealed class CountedRolls(string purpose)
{
    private readonly KeyedRandom _random = new(WorldSeed.FromText("publication-hash"));
    private readonly RollPurpose _purpose = new(StableHash.OfText(purpose));

    public ulong Count { get; private set; }

    public ulong Below(ulong bound) => _random.Below(new RollKey(_purpose, Count++), bound);
}

/// <summary>
/// A system with a counter and keyed randomness, so that anything that publishing wrote, counted or drew would show in
/// the hash.
/// </summary>
internal sealed class FakePublishedState : IHashableState, IStepProcess
{
    private readonly CountedRolls _rolls = new("test.state");
    private long _steps;
    private ulong _total;

    public string SystemId => "fake.published";

    public ProcessDescriptor Descriptor { get; } =
        new("fake.advance", StepPhase.PerStep, Cadence.EveryStep, [], []);

    public long Steps => _steps;

    public ulong Total => _total;

    public void Run(in StepContext context)
    {
        _steps++;
        Draw();
    }

    public void Draw() => _total = (_total * 31) + _rolls.Below(1_000);

    public void WriteState(ICanonicalWriter writer)
    {
        writer.Write(_steps);
        writer.Write((long)_total);
        writer.Write((long)_rolls.Count);
    }
}

internal sealed class FakeStateLayer(LayerId layer, FakePublishedState state) : IDailyLayerSource
{
    public int Built { get; private set; }

    public LayerId Layer => layer;

    public LayerSnapshot Build(long originStep)
    {
        Built++;
        return new Picture(layer, originStep, state.Total);
    }

    private sealed class Picture(LayerId layer, long originStep, ulong total) : LayerSnapshot(layer, originStep)
    {
        public ulong Total { get; } = total;

        protected override void ReturnStorage()
        {
        }
    }
}

/// <summary>A world with one system, with or without a publisher of it.</summary>
internal sealed class PublishedGame
{
    public static readonly LayerId Soil = new(7);

    private const int ChunkCount = 4;
    private const int StepSeconds = 60;
    private const int SixAm = 6 * 3_600;

    public PublishedGame(bool publishes, PublishAction? publisher = null)
    {
        State = new FakePublishedState();
        Layer = new FakeStateLayer(Soil, State);
        if (publishes)
        {
            Registry = new PublisherRegistry();
            Registry.Register(Layer);
            Registry.Register(new FakePublisher("fake.owner", publisher ?? PublishState));
        }

        var types = new CommandTypeRegistry(StepSeconds);
        types.Close();
        var step = new SimulationStep(
            new WorldTimeParameters(StepSeconds, 2_400, 15, SixAm),
            new CommandQueue(types, new EmitterTable([], [])),
            [State],
            Registry);
        World = new SimulationWorld(step, new CommandCodecs(types), [State]);
    }

    public FakePublishedState State { get; }

    public FakeStateLayer Layer { get; }

    public PublisherRegistry? Registry { get; }

    public SimulationWorld World { get; }

    public void PublishState(in PublishContext context, PublicationWriter writer)
    {
        writer.Add(State.Steps);
        writer.AddEvent(State.Total);
        var chunk = new int[ChunkDeltaSet.ValuesPerChunk];
        chunk[0] = (int)State.Steps;
        for (var index = 0; index < ChunkCount; index++)
        {
            if (context.WholeLayers || index == State.Steps % ChunkCount)
            {
                writer.AddChunk<int>(Soil, index, context.StepContext.Step, chunk);
            }
        }
    }
}
