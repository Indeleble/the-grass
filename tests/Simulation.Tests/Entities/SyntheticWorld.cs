using System;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>
/// A synthetic load for the scale tests of story entidades 010: plants and colonists that are born and die. It is
/// not content of the game, and its figures are of the tests, not balance values.
/// </summary>
internal sealed class SyntheticWorld : IDisposable
{
    // Half an hour of world time, so that a day is short and a soak holds many.
    private const int StepSeconds = 1_800;
    private const int StepsPerDay = 86_400 / StepSeconds;

    private readonly PartitionRunner _partitions;
    private readonly SyntheticPlants _plants;
    private readonly SyntheticColonists _colonists;
    private readonly SimulationWorld _world;
    private readonly InlineSimulationRunner _runner;

    public SyntheticWorld(int plants, int colonists, int threads)
    {
        _partitions = new PartitionRunner(threads);
        _plants = new SyntheticPlants(plants, _partitions);
        _colonists = new SyntheticColonists(colonists);

        var time = new WorldTimeParameters(StepSeconds, 2_400, 15, 0);
        var types = new CommandTypeRegistry(StepSeconds);
        types.Close();
        var queue = new CommandQueue(types, new EmitterTable([], []));
        var step = new SimulationStep(time, queue, [_plants, _colonists.Living, _colonists.Generations]);
        _world = new SimulationWorld(step, new CommandCodecs(types), [_plants, _colonists]);
        _runner = new InlineSimulationRunner(_world);
    }

    public int Plants => _plants.Count;

    public int Colonists => _colonists.Count;

    /// <summary>The id the next plant will take: it tells how many have been born.</summary>
    public long NextPlantId => _plants.NextId;

    public long NextColonistId => _colonists.NextId;

    /// <summary>How long the daily process of the plants took on the last closed day.</summary>
    public TimeSpan LastCloseDuration => _plants.LastCloseDuration;

    /// <summary>The exported state of the plants, for the measures.</summary>
    public IHashableState PlantState => _plants;

    public void RunDays(int days)
    {
        _runner.Authorize(_world.StepCount + ((long)days * StepsPerDay));

        // Taken so that they do not pile up: the soak reads the memory.
        while (_runner.TryTakeResult(out _))
        {
        }
    }

    public ulong Hash() => _runner.HashState();

    public void Dispose() => _partitions.Dispose();

    /// <summary>A uniform value of an entity on a day, the same however the rows are walked.</summary>
    private static ulong Roll(long id, long day) => SplitMix64.Output(unchecked((ulong)id), unchecked((uint)day));

    private readonly record struct PlantId(long Value) : IEntityId<PlantId>
    {
        public static PlantId FromValue(long value) => new(value);

        public int CompareTo(PlantId other) => Value.CompareTo(other.Value);
    }

    private readonly record struct ColonistId(long Value) : IEntityId<ColonistId>
    {
        public static ColonistId FromValue(long value) => new(value);

        public int CompareTo(ColonistId other) => Value.CompareTo(other.Value);
    }

    /// <summary>The massive table: one column per field, grown by blocks of rows (ADR-0006, D4 and D7).</summary>
    private sealed class SyntheticPlants : IStepProcess, IHashableState
    {
        private const int BlockRows = 4_096;
        private const int DeathsPerHundred = 2;

        private static readonly ContentTable<int> _species =
            new(new[] { "ash", "oak", "pine" }.Select(id => new ContentEntry<int>(id, 0, "base")));

        private readonly EntityTable<PlantId> _table = new() { BlockRows = BlockRows };
        private readonly Column<int> _kind;
        private readonly Column<int> _age;
        private readonly Column<long> _growth;
        private readonly Column<double> _water;
        private readonly IPartitionRunner _partitions;
        private double _waterDrunk;

        public SyntheticPlants(int rows, IPartitionRunner partitions)
        {
            _partitions = partitions;
            _kind = _table.AddContentRefColumn("synthetic");
            _age = _table.AddColumn<int>("synthetic");
            _growth = _table.AddColumn<long>("synthetic");
            _water = _table.AddColumn<double>("synthetic");
            for (var row = 0; row < rows; row++)
            {
                _table.Add();
                Sprout(row, row % _species.Count);
            }
        }

        public ProcessDescriptor Descriptor { get; } =
            new("synthetic.grow", StepPhase.Daily, Cadence.DayClose, [], []);

        public string SystemId => "synthetic.plants";

        public int Count => _table.Count;

        public long NextId => _table.NextId;

        public TimeSpan LastCloseDuration { get; private set; }

        public void Run(in StepContext context)
        {
            var start = Stopwatch.GetTimestamp();
            var day = context.Step / StepsPerDay;
            var drunk = new double[_table.PartitionCount];
            using (var changes = _table.BeginPartitionedChanges<int>())
            {
                var buffers = changes;
                _partitions.Run(drunk.Length, partition => drunk[partition] = Grow(buffers[partition], partition, day));
                changes.Apply(Sprout);
            }

            // In partition order, so that the sum of doubles does not depend on the threads.
            foreach (var part in drunk)
            {
                _waterDrunk += part;
            }

            LastCloseDuration = Stopwatch.GetElapsedTime(start);
        }

        public void WriteState(ICanonicalWriter writer)
        {
            TableExport.WriteOwnedRows(writer, _table);
            ContentRefColumn.Write(writer, _kind.Rows, _species);
            writer.WriteBlock<int>(_age.Rows);
            writer.WriteBlock<long>(_growth.Rows);
            writer.WriteBlock<double>(_water.Rows);
            writer.Write(_waterDrunk);
        }

        // Writes only the rows of its partition; the dead leave a seed of the next species behind.
        private double Grow(PartitionChanges<int> changes, int partition, long day)
        {
            var (start, end) = _table.PartitionRows(partition);
            var drunk = 0.0;
            for (var row = start; row < end; row++)
            {
                var roll = Roll(_table.IdAt(row).Value, day);
                var water = (roll >> 32) % 1_000 / 1_000.0;
                _age[row]++;
                _growth[row] += (long)(roll % 100);
                _water[row] = (_water[row] / 2) + water;
                drunk += water;
                if (roll % 100 < DeathsPerHundred)
                {
                    changes.MarkRemoved(row);
                    changes.Add((_kind[row] + 1) % _species.Count);
                }
            }

            return drunk;
        }

        private void Sprout(int row, int kind) => _kind[row] = kind;
    }

    /// <summary>The small table, looked up by id and walked on every step.</summary>
    private sealed class SyntheticColonists : IHashableState
    {
        private const int DeathsPerHundred = 1;
        private const int NeedPerStep = 7;

        private readonly EntityTable<ColonistId> _table = new();
        private readonly IdIndex<ColonistId> _rows;
        private readonly Column<long> _need;
        private readonly Column<long> _home;

        public SyntheticColonists(int rows)
        {
            _rows = _table.AddIdIndex("synthetic");
            _need = _table.AddColumn<long>("synthetic");
            _home = _table.AddColumn<long>("synthetic");
            for (var row = 0; row < rows; row++)
            {
                _table.Add();
            }

            Living = new Process("synthetic.live", StepPhase.PerStep, Cadence.EveryStep, _ => Live());
            Generations = new Process("synthetic.generations", StepPhase.Daily, Cadence.DayClose, Renew);
        }

        public IStepProcess Living { get; }

        public IStepProcess Generations { get; }

        public string SystemId => "synthetic.colonists";

        public int Count => _table.Count;

        public long NextId => _table.NextId;

        public void WriteState(ICanonicalWriter writer)
        {
            TableExport.WriteOwnedRows(writer, _table);
            writer.WriteBlock<long>(_need.Rows);
            writer.WriteBlock<long>(_home.Rows);
        }

        private void Live()
        {
            var need = _need.Rows;
            for (var row = 0; row < need.Length; row++)
            {
                need[row] += NeedPerStep;
            }
        }

        // The newborn takes the home of the one who died, found by id as another system would.
        private void Renew(long step)
        {
            var day = step / StepsPerDay;
            var dead = _table.Ids.ToArray().Where(id => Roll(id.Value, day) % 100 < DeathsPerHundred).ToArray();
            var homes = new long[dead.Length];
            for (var index = 0; index < dead.Length; index++)
            {
                if (!_rows.TryGetRow(dead[index], out var row))
                {
                    throw new InvalidOperationException($"Colonist {dead[index].Value} is not indexed.");
                }

                homes[index] = _home[row];
                _table.MarkRemoved(row);
            }

            _table.Compact();
            foreach (var home in homes)
            {
                _table.Add();
                _home[_table.Count - 1] = home + 1;
            }
        }
    }

    private sealed class Process(string id, StepPhase phase, Cadence cadence, Action<long> run) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, [], []);

        public void Run(in StepContext context) => run(context.Step);
    }
}
