using System;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Tests.Support;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandQueueAllocationTests(ITestOutputHelper output)
{
    private const int CommandsPerStep = 1_000;
    private const int MeasuredSteps = 100;
    private const int TimedPasses = 5;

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
        var steps = 0;
        void Step(int step)
        {
            RunStep(queue, first, second, step, CommandsPerStep);
            steps++;
        }

        var allocated = AllocationProbe.SteadyStateBytes(MeasuredSteps, Step);

        Assert.Equal(steps * CommandsPerStep, owner.Applied);
        Assert.Equal(0, allocated);

        // Written down for the story; no assertion, because wall-clock time depends on the machine.
        foreach (var commands in new[] { 10, CommandsPerStep, 10 * CommandsPerStep })
        {
            var passes = Enumerable.Range(0, TimedPasses)
                .Select(_ => NanosecondsPerCommand(step => RunStep(queue, first, second, step, commands), commands))
                .ToArray();
            output.WriteLine(
                $"{commands} commands per step: {passes.Min():F0} to {passes.Max():F0} ns each (emit, sort and apply)");
        }
    }

    // Each pass sends the same commands, however many go in a step.
    private static double NanosecondsPerCommand(Action<int> runStep, int commandsPerStep)
    {
        const int commands = MeasuredSteps * CommandsPerStep;
        var clock = Stopwatch.StartNew();
        for (var step = 0; step < commands / commandsPerStep; step++)
        {
            runStep(step);
        }

        return clock.Elapsed.TotalNanoseconds / commands;
    }

    // Two emitters sending in turns, so that sorting has real work: the keys do not arrive in order.
    private static void RunStep(CommandQueue queue, ICommandSink first, ICommandSink second, int step, int commands)
    {
        for (var pair = 0; pair < commands / 2; pair++)
        {
            second.Emit(new Large(pair, pair, pair, pair));
            first.Emit(new Small(pair));
        }

        queue.ApplyPending(step);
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
