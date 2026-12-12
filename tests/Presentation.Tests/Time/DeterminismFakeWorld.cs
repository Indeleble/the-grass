using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>
/// A world with a fake system that uses randomness, partitioned work, system commands, a mod that emits a
/// command every day and orders of the player.
/// </summary>
internal sealed class DeterminismFakeWorld
{
    private const int Partitions = 8;

    /// <param name="feed">Gives the orders of a step to the inbox, just before that step.</param>
    /// <param name="partitions">Runs the parallel section of every step.</param>
    /// <param name="forcedDivergenceStep">A step on which the state is altered, to prove that it is seen.</param>
    public DeterminismFakeWorld(
        Action<long, IPlayerCommandInbox> feed, IPartitionRunner partitions, long? forcedDivergenceStep = null)
    {
        var types = new CommandTypeRegistry(TimeFixtures.StepSeconds);
        types.Register<Bump, FakeOwner>(
            new CommandDeclaration(
                "test.bump",
                1,
                ApplyStage.General,
                [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]),
            (in Bump _) => null);
        types.Close();

        Queue = new CommandQueue(types, new EmitterTable(["fake"], ["testmod"]));
        var system = new FakeSystem();
        Queue.RegisterHandler(system);
        var codecs = new CommandCodecs(types);
        codecs.Add(new BumpCodec());

        var random = new KeyedRandom(new WorldSeed(20_260_101));
        var purpose = RollPurposeRegistry.Validate(["test.determinism"]).Get("test.determinism");
        var fromSystem = Queue.SinkForSystem("fake");
        var fromMod = Queue.SinkForMod("testmod");
        var rolls = new ulong[Partitions];

        var time = new WorldTimeParameters(TimeFixtures.StepSeconds, 2_400, 15, 6 * 3_600);
        var step = new SimulationStep(
            time,
            Queue,
            [
                new Probe("fake.rolls", StepPhase.PerStep, Cadence.EveryStep, (in StepContext context) =>
                {
                    var current = (ulong)context.Step;
                    partitions.Run(
                        Partitions,
                        partition => rolls[partition] =
                            random.Bits(new RollKey(purpose, current, (ulong)partition)));
                    foreach (var roll in rolls)
                    {
                        system.Mix(roll);
                    }

                    if (rolls[0] % 7 == 0)
                    {
                        fromSystem.Emit(new Bump((int)(rolls[1] % 100)));
                    }

                    if (context.Step == forcedDivergenceStep)
                    {
                        system.Mix(1);
                    }
                }),
                new Probe("fake.mod", StepPhase.Daily, Cadence.DayClose, (in StepContext _) =>
                    fromMod.Emit(new Bump((int)(system.Total % 1_000)))),
                new Probe("fake.orders", StepPhase.Alerts, Cadence.EveryStep, (in StepContext context) =>
                    feed(context.Step + 1, Queue.PlayerInbox)),
            ]);

        World = new SimulationWorld(step, codecs, [system]);
    }

    public CommandQueue Queue { get; }

    public SimulationWorld World { get; }

    private sealed class FakeOwner;

    private readonly record struct Bump(int Amount) : ICommand<FakeOwner>;

    private sealed class BumpCodec : ICommandCodec<Bump>
    {
        public void Write(in Bump command, ICanonicalWriter writer) => writer.Write(command.Amount);

        public Bump Read(ICanonicalReader reader, int version) => new(reader.ReadInt32());
    }

    private sealed class FakeSystem : IHashableState, ICommandHandler<Bump>
    {
        public ulong Total { get; private set; }

        public string SystemId => "fake.system";

        public void Mix(ulong value) => Total = unchecked((Total * 31) + value);

        public void WriteState(ICanonicalWriter writer) => writer.Write(unchecked((long)Total));

        public CommandResult Validate(in Bump command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Bump command, in CommandContext context)
        {
            Mix((ulong)command.Amount);
            return command.Amount;
        }
    }

    private sealed class Probe(string id, StepPhase phase, Cadence cadence, Probe.Body body) : IStepProcess
    {
        public delegate void Body(in StepContext context);

        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, [], []);

        public void Run(in StepContext context) => body(in context);
    }

    /// <summary>The player's orders of the game, at fixed steps.</summary>
    public static void FixedOrders(long step, IPlayerCommandInbox inbox)
    {
        long[] steps = [10, 400, 401, 1_081, 1_800, 2_000, 3_333];
        foreach (var _ in steps.Where(fixedStep => fixedStep == step))
        {
            inbox.Submit(new Bump((int)(step % 97)));
        }
    }
}

/// <summary>A step cost that lets only so many steps finish per frame, as a slow machine would.</summary>
internal sealed class ThrottledRunner(ISimulationRunner inner, int stepsPerFrame) : ISimulationRunner
{
    private long _authorized;
    private long _done;

    public void Authorize(long upToStep) => _authorized = Math.Max(_authorized, upToStep);

    public void RevokeNotStarted() => _authorized = _done;

    public bool TryTakeResult(out StepResult result) => inner.TryTakeResult(out result);

    public ulong HashState() => inner.HashState();

    public T RunBetweenSteps<T>(Func<T> action) => inner.RunBetweenSteps(action);

    /// <summary>Does the work of one frame.</summary>
    public void Work()
    {
        _done = Math.Min(_authorized, _done + stepsPerFrame);
        inner.Authorize(_done);
    }
}
