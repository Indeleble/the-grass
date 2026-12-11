using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Tests.Guardado;

/// <summary>
/// A world with one system that changes on every step, command it sends to itself for the next one, daily and
/// deferred steps and orders from the player: everything the loop has to carry across a save.
/// </summary>
internal sealed class FakeWorld
{
    public const int StepSeconds = 60;
    public const int Delay = 8;

    // The first day of the game closes on this step.
    public const int ClosingStep = 20;

    private const int StartSecondOfDay = (24 * 3_600) - (ClosingStep * StepSeconds);

    public FakeWorld(params IHashableState[] extraSystems)
    {
        var time = new WorldTimeParameters(StepSeconds, 2_400, DaysPerSeason: 15, StartSecondOfDay);
        var types = new CommandTypeRegistry(StepSeconds);
        types.Register<Add, FakeOwner>(
            new CommandDeclaration("test.add", 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System]),
            (in Add _) => null);
        types.Close();

        Queue = new CommandQueue(types, new EmitterTable(["stock"], []));
        var codecs = new CommandCodecs(types);
        codecs.Add(new AddCodec());

        Stock = new FakeStock(Queue.SinkForSystem("stock"), () => DuringStep?.Invoke());
        Queue.RegisterHandler(Stock);

        Deferred = new DeferredDayState(time, Delay);
        var step = new SimulationStep(time, Queue, Stock.Processes(), deferred: Deferred);
        World = new SimulationWorld(step, codecs, [Stock, .. extraSystems]);
        Runner = new InlineSimulationRunner(World);
        Coordinator = new SaveCoordinator(World);
    }

    public CommandQueue Queue { get; }

    public FakeStock Stock { get; }

    public DeferredDayState Deferred { get; }

    public SimulationWorld World { get; }

    public InlineSimulationRunner Runner { get; }

    public SaveCoordinator Coordinator { get; }

    /// <summary>Runs in the middle of every step.</summary>
    public Action? DuringStep { get; set; }

    public void RunTo(long step) => Runner.Authorize(step);

    public void Order(int amount) => Queue.PlayerInbox.Submit(new Add(amount));

    public StateSectionSet Save(SaveMode mode = SaveMode.Frozen) => Coordinator.RequestSave(mode).Sections!;

    public static FakeWorld Loaded(StateSectionSet save)
    {
        var world = new FakeWorld();
        SaveCoordinator.Restore(save, world.World, new NoContext());
        return world;
    }

    public sealed class NoContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException($"This test gives no content table '{table}'.");
    }

    internal sealed class FakeOwner;

    internal readonly record struct Add(int Amount) : ICommand<FakeOwner>;

    private sealed class AddCodec : ICommandCodec<Add>
    {
        public void Write(in Add command, ICanonicalWriter writer) => writer.Write(command.Amount);

        public Add Read(ICanonicalReader reader, int version) => new(reader.ReadInt32());
    }

    internal sealed class FakeStock(ICommandSink sink, Action duringStep) : ISavableState, ICommandHandler<Add>
    {
        // Mixes what is already there with what comes in, so that the order of both shows in the hash.
        private const long Mix = 31;

        private long _total;

        public long Ordered { get; private set; }

        public string SystemId => "stock";

        public int StateVersion => 1;

        public IStepProcess[] Processes() =>
        [
            new Process("stock.flow", StepPhase.PerStep, Cadence.EveryStep, Flow),
            new Process("stock.close", StepPhase.Daily, Cadence.DayClose, context => Receive(context.Step)),
            new Process(
                "stock.states",
                StepPhase.Daily,
                Cadence.DeferredDayClose,
                context => Receive(context.Announcement!.Value.ClosedDate.Day)),
        ];

        public CommandResult Validate(in Add command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Add command, in CommandContext context)
        {
            Receive(command.Amount);

            // The commands the system sends itself carry a 1.
            if (command.Amount > 1)
            {
                Ordered += command.Amount;
            }

            return 0;
        }

        public void WriteState(ICanonicalWriter writer)
        {
            writer.Write(_total);
            writer.Write(Ordered);
        }

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
        {
            var writer = new CanonicalWriter();
            WriteState(writer);
            return new Snapshot(arena.Copy<byte>(writer.WrittenBytes));
        }

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
            this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
            _total = reader.ReadInt64();
            Ordered = reader.ReadInt64();
        }

        public void RebuildDerived(ILoadContext context)
        {
        }

        private void Flow(StepContext context)
        {
            duringStep();
            Receive(context.Step);
            sink.Emit(new Add(1));
        }

        private void Receive(long value) => _total = unchecked((_total * Mix) + value);

        private sealed class Snapshot(ReadOnlyMemory<byte> bytes) : ISaveSnapshot
        {
            public void WriteState(ICanonicalWriter writer) => writer.Write(bytes.Span);
        }
    }

    private sealed class Process(string id, StepPhase phase, Cadence cadence, Action<StepContext> body)
        : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, [], []);

        public void Run(in StepContext context) => body(context);
    }
}
