using System;
using System.Diagnostics;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandQueueAllocationTests(ITestOutputHelper output)
{
    private const int CommandsPerStep = 1_000;
    private const int WarmUpSteps = 4;
    private const int MeasuredSteps = 100;

    [Fact]
    public void EmitAndApply_InTheSteadyState_AllocatesNothing()
    {
        var types = new CommandTypeRegistry();
        Declare<Small>(types, "journal.small");
        Declare<Large>(types, "journal.large");
        types.Close();
        var queue = new CommandQueue(types, new EmitterTable(["first", "second"], []));
        var owner = new CountingOwner();
        queue.RegisterHandler<Small>(owner);
        queue.RegisterHandler<Large>(owner);
        var first = queue.SinkForSystem("first");
        var second = queue.SinkForSystem("second");
        Run(queue, first, second, WarmUpSteps);

        var appliedBefore = owner.Applied;
        var clock = new Stopwatch();
        var before = GC.GetAllocatedBytesForCurrentThread();
        clock.Start();
        Run(queue, first, second, MeasuredSteps);
        clock.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        var applied = owner.Applied - appliedBefore;
        Assert.Equal(MeasuredSteps * CommandsPerStep, applied);
        Assert.Equal(0, allocated);

        // Written down for the story; no assertion, because wall-clock time depends on the machine.
        output.WriteLine($"{clock.Elapsed.TotalNanoseconds / applied:F0} ns per command (emit, sort and apply)");
    }

    // Two emitters sending in turns, so that sorting has real work: the keys do not arrive in order.
    private static void Run(CommandQueue queue, ICommandSink first, ICommandSink second, int steps)
    {
        for (var step = 0; step < steps; step++)
        {
            for (var pair = 0; pair < CommandsPerStep / 2; pair++)
            {
                second.Emit(new Large(pair, pair, pair, pair));
                first.Emit(new Small(pair));
            }

            queue.ApplyPending(step);
        }
    }

    private static void Declare<TCommand>(CommandTypeRegistry types, string textId)
        where TCommand : struct, ICommand<FakeOwner> =>
        types.Register<TCommand, FakeOwner>(
            new CommandDeclaration(textId, 1, ApplyStage.General, [CommandOrigin.System]),
            (in TCommand _) => null);

    private sealed class FakeOwner;

    private readonly record struct Small(int Value) : ICommand<FakeOwner>;

    private readonly record struct Large(long A, long B, long C, long D) : ICommand<FakeOwner>;

    private sealed class CountingOwner : ICommandHandler<Small>, ICommandHandler<Large>
    {
        public int Applied { get; private set; }

        public CommandResult Validate(in Small command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Small command, in CommandContext context) => ++Applied;

        public CommandResult Validate(in Large command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Large command, in CommandContext context) => ++Applied;
    }
}
